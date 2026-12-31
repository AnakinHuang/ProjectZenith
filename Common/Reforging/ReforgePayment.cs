using System;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using ProjectZenith.Items;
using static ProjectZenith.Common.ZenithPrefix;

namespace ProjectZenith.Common;

// Match the original equipment by type. The displayed rarity can change
// after a prefix, and the vanilla Zenith can change color while held.
// Only finished Zenith gear and its seals participate in this standard tML pricing hook.
public sealed class ZenithBasePrice : GlobalItem
{
    public override bool AppliesToEntity(Item item, bool lateInstantiation) =>
        item.ModItem is ZenithGear or ZenithWings or ZenithSigil or ZenithRelic;

    public override bool ReforgePrice(Item item, ref int reforgePrice, ref bool canApplyDiscount)
    {
        if (reforgePrice > 0)
            reforgePrice = (int)Math.Min(int.MaxValue, (long)reforgePrice * Settings.ZenithBaseCost / 100);
        return true;
    }
}

// The price visible in the slot is the ordinary, final, discounted cost.
// Both menus pay that cost before rolling. Only settle a difference on the
// finished item, after PostReforge (which can replace the rolled prefix).
public sealed class ReforgePayment : ModSystem
{
    [ThreadStatic] private static int ordinaryType;
    internal static bool BaseOnly(Item item) => ordinaryType != 0 && ordinaryType == item.type;
    internal static bool Unbound(int id) => id >= PrefixID.Count &&
        PrefixLoader.GetPrefix(id) is UnboundArmor or UnboundAccessory or WeaponPrefix;

    internal static int Rate(Item item) => ReforgePool.Armor(item) ? Settings.ArmorCost :
        ReforgePool.Accessory(item) ? Settings.AccessoryCost : Settings.WeaponCost;

    internal static long Extra(long basis, int percent) =>
        basis <= 0 || percent <= 100 ? 0 : Math.Min(int.MaxValue, basis) * (percent - 100) / 100;

    internal static long Premium(Item item, Player player, long basis)
    {
        if (basis <= 0 || item == null || item.IsAir || !UnboundCollection.CanRoll(player)) return 0;
        long extra = Extra(basis, Rate(item));
        if (extra == 0) return 0;
        if (item.prefix != 0) {
            item = item.Clone();
            item.ResetPrefix();
        }
        return ReforgePool.OffersUnbound(item) ? extra : 0;
    }

    // Keep the actual price visible before the click. Inspect the current
    // eligibility only. Quotes must not roll a prefix or advance the RNG.
    internal static string Hint(string label, Item item, int basis)
    {
        long fee = Premium(item, Main.LocalPlayer, basis);
        if (fee == 0) return label;
        return label + "\n" + Language.GetTextValue("Mods.ProjectZenith.Reforging.WinPrice",
            Main.ValueToCoins(basis + fee));
    }

    // Insufficient funds must never turn a paid automatic search into a
    // search for an unreachable target. Ordinary rolls stay affordable.
    internal static bool Purchase(Item item, Player player, long basis, int currency, bool chasingUnbound,
        out long extra, int reserve = 0, bool automatic = false)
    {
        extra = 0;
        if (basis < 0) return false;
        if (currency != -1) return player.BuyItem(basis, currency);
        if (basis == 0) return true;
        if (reserve < 0 || reserve > 0 && !player.CanAfford(basis + reserve)) return false;
        long fee = Premium(item, player, basis);
        if (fee > 0 && !player.CanAfford(basis + fee + reserve)) {
            int chance = ReforgePool.Armor(item) ? Settings.FullChance :
                ReforgePool.Accessory(item) ? Settings.AccessoryChance : Settings.WeaponChance;
            bool stop = chasingUnbound || chance == 100;
            if ((stop || !automatic) && !Main.dedServ && player == Main.LocalPlayer)
                Main.NewText(Language.GetTextValue("Mods.ProjectZenith.Reforging." +
                    (stop ? "ShortStop" : "ShortNormal")), 238, 191, 112);
            if (stop) return false;
            fee = -1; // Only an ordinary roll fits the budget.
        }
        if (!player.BuyItem(basis, currency)) return false;
        extra = fee;
        return true;
    }

    // A narrow scope around the real -2 call also works with the copy
    // made by Auto Reforge. Never carry a quote into the next frame.
    internal readonly struct RollScope : IDisposable
    {
        private readonly int previous;
        internal RollScope(Item item, long extra)
        {
            previous = ordinaryType;
            ordinaryType = extra < 0 ? item.type : 0;
        }
        public void Dispose() => ordinaryType = previous;
    }

    internal static void Settle(Item result, Player player, long extra)
    {
        if (extra <= 0 || result == null || result.IsAir || !Unbound(result.prefix)) return;
        // A third-party PostReforge may already have changed the wallet.
        // Do not retry a failed debit or remove the resulting item.
        if (!player.BuyItem(extra))
            ModContent.GetInstance<ReforgePayment>().Mod.Logger.Warn("Unbound surcharge could not be paid after reforging.");
    }

    public override void Load()
    {
        if (!Main.dedServ) IL_Main.DrawInventory += Goblin;
    }

    public override void Unload()
    {
        if (!Main.dedServ) IL_Main.DrawInventory -= Goblin;
        ordinaryType = 0;
    }

    // Match the complete paid sequence first. A changed UI keeps its own
    // price and roll. Probes, editor actions and remote rolls never pay here.
    internal void Goblin(ILContext il)
    {
        var c = new ILCursor(il);
        int price = -1;
        ILLabel cancel = null;
        if (!c.TryGotoNext(i => i.MatchStsfld<Main>(nameof(Main.hoverItemName)),
                i => i.MatchLdsfld<Main>(nameof(Main.mouseReforge)))) {
            Mod.Logger.Warn("Goblin price tooltip not recognized. Keeping ordinary prices.");
            return;
        }
        var hover = c.Next;
        if (!c.TryGotoNext(i => i.MatchCall(typeof(ItemLoader), nameof(ItemLoader.CanReforge)),
                i => i.MatchBrfalse(out cancel)) ||
            !c.TryGotoNext(MoveType.After, i => i.MatchLdloc(out price), i => i.OpCode == OpCodes.Conv_I8,
                i => i.MatchLdcI4(-1), i => i.MatchCallOrCallvirt<Player>(nameof(Player.BuyItem))) ||
            c.Next?.OpCode != OpCodes.Pop ||
            il.Body.Variables[price].VariableType.FullName != typeof(int).FullName) {
            Mod.Logger.Warn("Goblin payment not recognized. Keeping ordinary prices.");
            return;
        }
        var buy = c.Prev;
        if (!c.TryGotoNext(i => i.MatchCall(typeof(ItemLoader), nameof(ItemLoader.PreReforge))) ||
            !c.TryGotoNext(MoveType.After, i => i.MatchLdsfld<Main>(nameof(Main.reforgeItem)),
                i => i.MatchLdcI4(-2), i => i.MatchCallOrCallvirt<Item>(nameof(Item.Prefix)))) {
            Mod.Logger.Warn("Goblin roll not recognized. Keeping ordinary prices.");
            return;
        }
        var roll = c.Prev;
        if (!c.TryGotoNext(i => i.MatchCall(typeof(ItemLoader), nameof(ItemLoader.PostReforge)))) {
            Mod.Logger.Warn("Goblin result not recognized. Keeping ordinary prices.");
            return;
        }
        var post = c.Next;
        var receipt = new VariableDefinition(il.Method.Module.TypeSystem.Int64);
        il.Body.Variables.Add(receipt);
        c.Goto(hover);
        c.Emit(OpCodes.Ldloc, il.Body.Variables[price]);
        c.EmitDelegate<Func<string, int, string>>((label, value) => Hint(label, Main.reforgeItem, value));
        c.Goto(buy);
        c.RemoveRange(2);
        c.Emit(OpCodes.Ldloca, receipt);
        c.EmitDelegate<Buy>(BuyBase);
        c.Emit(OpCodes.Brfalse, cancel);
        c.Goto(roll);
        c.Remove();
        c.Emit(OpCodes.Ldloc, receipt);
        c.EmitDelegate<Func<Item, int, long, bool>>(GoblinRoll);
        c.Goto(post, MoveType.After);
        c.Emit(OpCodes.Ldloc, receipt);
        c.EmitDelegate<Action<long>>(extra => Settle(Main.reforgeItem, Main.LocalPlayer, extra));
    }

    private delegate bool Buy(Player player, long basis, int currency, out long extra);
    private static bool BuyBase(Player player, long basis, int currency, out long extra)
        => Purchase(Main.reforgeItem, player, basis, currency, false, out extra);

    private static bool GoblinRoll(Item item, int request, long extra)
    {
        using var scope = new RollScope(item, extra);
        return item.Prefix(request);
    }
}
