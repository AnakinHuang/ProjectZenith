using System;
using System.Collections.Generic;
using System.Reflection;
using Microsoft.Xna.Framework;
using Mono.Cecil;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

// Auto Reforge and Auto Reforge Plus share the GadgetBox menu. Their list
// enumerates explicit IDs, while payment triggers an ordinary Prefix(-2).
public sealed class AutoReforging : ModSystem
{
    private static Func<(bool Enabled, bool Modded, int Cost, bool Classic)> externalRules;
    public override void Unload() => externalRules = null;

    public override void PostSetupContent()
    {
        if (ModLoader.TryGetMod("EquipmentReforge", out var er)) {
            // Its menu sets the price every frame. Only the prefix permission
            // affects the cached list. Older builds can omit the property.
            var cfg = er.GetConfig("EquipmentReforgeConfig");
            var getter = cfg?.GetType().GetProperty("AllowModdedPrefixes")?.GetMethod;
            if (getter?.ReturnType == typeof(bool) && !getter.IsStatic && getter.GetParameters().Length == 0) {
                var modded = getter.CreateDelegate<Func<bool>>(cfg);
                externalRules = () => (true, modded(), 100, false);
            } else externalRules = () => (true, true, 100, false);
        } else if (ModLoader.TryGetMod("EquipmentVanitySwitch", out var evs) &&
            evs.Call("ProvidesMiscReforgingV1") is true)
            externalRules = evs.Call("GetMiscReforgeRulesV1") as Func<(bool, bool, int, bool)>;
        if (Main.dedServ) return;
        foreach (string name in new[] { "AutoReroll", "AutoReforge" })
            if (ModLoader.TryGetMod(name, out var other)) Link(other);
    }

    private void Link(Mod other)
    {
        if (!new Menu().Attach(other))
            Mod.Logger.Warn($"Unrecognized {other.Name} {other.Version} reforge menu. Keeping ordinary prices.");
    }

    private readonly record struct Rules(bool Unlocked, bool Armor, bool Misc,
        (bool Enabled, bool Modded, int Cost, bool Classic) Provider,
        (bool Enabled, bool Modded, int Cost, bool Classic) ArmorProvider, int ClassChance, int FullChance,
        int WeaponChance, int AccessoryChance, int ArmorCost, int WeaponCost, int AccessoryCost, int ZenithBaseCost)
    {
        internal static Rules Read()
        {
            var s = ZenithPrefix.Settings;
            var provider = externalRules?.Invoke() ??
                (s.MiscEnabled, s.MiscModdedPrefixes, s.MiscCost, s.MiscLegacyPricing);
            return new(UnboundCollection.CanRoll(Main.LocalPlayer), s.ArmorEnabled, s.MiscEnabled, provider, ArmorSlots.Rules, s.ClassChance,
                s.FullChance, s.WeaponChance, s.AccessoryChance, s.ArmorCost, s.WeaponCost, s.AccessoryCost, s.ZenithBaseCost);
        }
    }

    private sealed class Menu
    {
        private delegate void PrefixItem(ref Item item, bool silent, bool reset);
        private delegate void PaidPrefix(ref Item item, bool silent, bool reset, long extra);
        private delegate bool Buy(Player player, long price, int currency, object ui, out long extra);
        private PrefixItem prefixItem;
        private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        private FieldInfo slot, contents, selected, running, money, button, price;
        private MethodInfo refresh, rebuild, reserved;
        private bool ready;
        private Rules listed;
        private object panel;

        internal bool Attach(Mod other)
        {
            var ui = other.Code.GetType("GadgetBox.GadgetUI.ReforgeMachineUI");
            var helper = other.Code.GetType("GadgetBox.GadgetMethods");
            if (ui == null || helper == null) return false;
            slot = ui.GetField("reforgeSlot", Fields);
            contents = slot?.FieldType.GetField("item", Fields);
            selected = ui.GetField("selectedPrefixes", Fields);
            running = ui.GetField("autoReforge", Fields);
            money = ui.GetField("moneyPanel", Fields);
            reserved = money?.FieldType.GetMethod("GetMoneyValue", Fields, null, Type.EmptyTypes, null);
            button = ui.GetField("reforgeButton", Fields);
            price = ui.GetField("reforgePrice", Fields);
            var hover = button?.FieldType.BaseType?.GetMethod("DrawSelf", Fields, null,
                new[] { typeof(Microsoft.Xna.Framework.Graphics.SpriteBatch) }, null);
            MethodInfo Method(string name, params Type[] args) => ui.GetMethod(name, Fields, null, args, null);
            refresh = Method("OnItemChanged");
            rebuild = Method("UpdateAllowedPrefixes");
            if (rebuild?.ReturnType != typeof(void)) rebuild = null;
            var list = Method("UpdateReforgeList");
            var update = Method("Update", typeof(GameTime));
            var buy = Method("ReforgeItem", typeof(bool));
            var prefix = helper.GetMethod("PrefixItem", BindingFlags.Public | BindingFlags.Static,
                null, new[] { typeof(Item).MakeByRefType(), typeof(bool), typeof(bool) }, null);
            if (contents?.FieldType != typeof(Item) || selected?.FieldType != typeof(List<int>) ||
                running?.FieldType != typeof(bool) || ui.GetField("allowedPrefixes", Fields)?.FieldType != typeof(HashSet<int>) ||
                refresh?.ReturnType != typeof(void) || list?.ReturnType != typeof(void) ||
                update?.ReturnType != typeof(void) || buy?.ReturnType != typeof(void) ||
                prefix?.ReturnType != typeof(void) || price?.FieldType != typeof(int) ||
                reserved?.ReturnType != typeof(int) || hover?.ReturnType != typeof(void)) return false;
            prefixItem = prefix.CreateDelegate<PrefixItem>();

            bool linked = false;
            MonoModHooks.Modify(list, il => {
                var c = new ILCursor(il);
                if (!c.TryGotoNext(MoveType.After, i => i.OpCode == OpCodes.Ldfld &&
                    i.Operand is FieldReference { Name: "allowedPrefixes" })) return;
                c.Emit(OpCodes.Ldarg_0);
                c.EmitDelegate<Func<HashSet<int>, object, HashSet<int>>>(Filter);
                linked = true;
            });
            if (!linked) return false;
            MonoModHooks.Modify(update, il => {
                var c = new ILCursor(il);
                c.Emit(OpCodes.Ldarg_0);
                c.EmitDelegate<Action<object>>(Watch);
            });
            bool showPrice = false;
            MonoModHooks.Modify(hover, il => {
                var c = new ILCursor(il);
                if (!c.TryGotoNext(i => i.MatchStsfld<Main>(nameof(Main.hoverItemName)))) return;
                c.Emit(OpCodes.Ldarg_0);
                c.EmitDelegate<Func<string, object, string>>(Hint);
                showPrice = true;
            });
            if (!showPrice) return false;
            bool attached = false;
            MonoModHooks.Modify(buy, il => {
                var c = new ILCursor(il);
                if (!c.TryGotoNext(i => i.MatchCallOrCallvirt<Player>(nameof(Player.BuyItem)),
                        i => i.OpCode == OpCodes.Pop)) return;
                var charge = c.Next;
                if (!c.TryGotoNext(i => i.MatchCall(prefix))) return;
                var roll = c.Next;
                var receipt = new VariableDefinition(il.Method.Module.TypeSystem.Int64);
                il.Body.Variables.Add(receipt);
                c.Goto(charge);
                c.RemoveRange(2);
                var start = c.Next;
                c.Emit(OpCodes.Ldarg_0);
                c.Emit(OpCodes.Ldloca, receipt);
                c.EmitDelegate<Buy>(Purchase);
                c.Emit(OpCodes.Brtrue, start);
                c.Emit(OpCodes.Ret);
                c.Goto(roll);
                c.Remove();
                c.Emit(OpCodes.Ldloc, receipt);
                c.EmitDelegate<PaidPrefix>(Roll);
                attached = true;
            });
            ready = attached;
            return attached;
        }

        private string Hint(string text, object element) =>
            ready && panel != null && button.GetValue(panel) == element
                ? ReforgePayment.Hint(text, Current(panel), (int)price.GetValue(panel)) : text;

        private bool Purchase(Player player, long price, int currency, object ui, out long extra)
        {
            extra = 0;
            if (!BeforePayment(ui)) return false;
            var targets = (List<int>)selected.GetValue(ui);
            int reserve = money.GetValue(ui) is { } wallet ? (int)reserved.Invoke(wallet, null) : 0;
            if (ReforgePayment.Purchase(Current(ui), player, price, currency,
                    targets.Exists(ReforgePayment.Unbound), out extra, reserve, targets.Count > 0)) return true;
            running.SetValue(ui, false);
            return false;
        }

        private void Roll(ref Item item, bool silent, bool reset, long extra)
        {
            using (new ReforgePayment.RollScope(item, extra))
                prefixItem(ref item, silent, reset);
            ReforgePayment.Settle(item, Main.LocalPlayer, extra);
        }

        private Item Current(object ui) => slot.GetValue(ui) is { } s ? (Item)contents.GetValue(s) : null;
        private static ZenithPrefix Own(int id) => id >= PrefixID.Count ? PrefixLoader.GetPrefix(id) as ZenithPrefix : null;

        // Preserve the original per-type cache so a newly unlocked prefix can
        // reappear immediately. The menu rebuilds its selection from this view.
        private HashSet<int> Filter(HashSet<int> allowed, object ui)
        {
            if (!ready) return allowed;
            panel = ui;
            listed = Rules.Read();
            var item = Current(ui)?.Clone();
            if (item == null || item.IsAir) return allowed;
            item.ResetPrefix();
            HashSet<int> visible = null;
            foreach (int id in allowed) {
                if (Own(id) is not { } prefix) continue;
                if (item.CanApplyPrefix(id) && ReforgePool.AutoTarget(item, prefix, listed.Unlocked)) continue;
                (visible ??= new HashSet<int>(allowed)).Remove(id);
            }
            return visible ?? allowed;
        }

        // No repeated menu rebuild or per-frame reflection while rules are stable.
        private void Watch(object ui)
        {
            if (!ready || panel != ui) return;
            var next = Rules.Read();
            if (listed == next) return;
            if (Current(ui) is not { IsAir: false } item) { panel = null; return; }
            // OnItemChanged skips rebuilding the allowed IDs when the type is
            // unchanged. A slot inserted with modded rolls off would stay
            // vanilla-only even after the host enabled them again.
            bool armor = ReforgePool.Armor(item);
            var prior = armor ? listed.ArmorProvider : listed.Provider;
            var current = armor ? next.ArmorProvider : next.Provider;
            if (current.Enabled && (armor || ReforgePool.MiscEquipment(item)) &&
                (!prior.Enabled || prior.Modded != current.Modded))
                rebuild?.Invoke(ui, null);
            refresh.Invoke(ui, null);
            if (((List<int>)selected.GetValue(ui)).Count == 0) running.SetValue(ui, false);
        }

        private bool BeforePayment(object ui)
        {
            if (panel == ui && listed != Rules.Read()) {
                Watch(ui);
                return false; // Wait for the menu's new quote.
            }
            var item = Current(ui);
            if (item == null || item.IsAir || !ItemLoader.CanReforge(item)) {
                running.SetValue(ui, false);
                return false;
            }
            var targets = (List<int>)selected.GetValue(ui);
            if (targets.Count == 0) return !(bool)running.GetValue(ui);
            foreach (int id in targets) {
                var prefix = Own(id);
                if (prefix == null && (id < PrefixID.Count ||
                    !ReforgePool.MiscEquipment(item) && !ReforgePool.Armor(item))) continue;
                var copy = item.Clone();
                copy.ResetPrefix();
                if (copy.CanApplyPrefix(id) && (prefix == null ||
                    ReforgePool.AutoTarget(copy, prefix, UnboundCollection.CanRoll(Main.LocalPlayer)))) continue;
                running.SetValue(ui, false);
                refresh.Invoke(ui, null);
                return false;
            }
            return true;
        }
    }
}
