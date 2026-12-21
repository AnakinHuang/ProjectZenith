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
    public override void PostSetupContent()
    {
        if (Main.dedServ) return;
        foreach (string name in new[] { "AutoReroll", "AutoReforge" })
            if (ModLoader.TryGetMod(name, out var other)) Link(other);
    }

    private void Link(Mod other)
    {
        if (!new Menu().Attach(other))
            Mod.Logger.Warn($"Unrecognized {other.Name} {other.Version} reforge menu. Leaving it unchanged.");
    }

    private readonly record struct Rules(bool Unlocked, bool Armor, int ClassChance, int FullChance,
        int WeaponChance, int AccessoryChance, int ArmorCost, int WeaponCost, int AccessoryCost)
    {
        internal static Rules Read()
        {
            var s = ZenithPrefix.Settings;
            return new(UnboundCollection.CanRoll(Main.LocalPlayer), s.ArmorEnabled, s.ClassChance,
                s.FullChance, s.WeaponChance, s.AccessoryChance, s.ArmorCost, s.WeaponCost, s.AccessoryCost);
        }
    }

    private sealed class Menu
    {
        private delegate bool Quote(Item item, ref int price, ref bool discount);
        private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        private FieldInfo slot, contents, selected, running;
        private MethodInfo refresh;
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
            MethodInfo Method(string name, params Type[] args) => ui.GetMethod(name, Fields, null, args, null);
            refresh = Method("OnItemChanged");
            var list = Method("UpdateReforgeList");
            var update = Method("Update", typeof(GameTime));
            var buy = Method("ReforgeItem", typeof(bool));
            var price = helper.GetMethod("ReforgePrice", BindingFlags.Public | BindingFlags.Static,
                null, new[] { typeof(Item), typeof(Player) }, null);
            if (contents?.FieldType != typeof(Item) || selected?.FieldType != typeof(List<int>) ||
                running?.FieldType != typeof(bool) || ui.GetField("allowedPrefixes", Fields)?.FieldType != typeof(HashSet<int>) ||
                refresh?.ReturnType != typeof(void) || list?.ReturnType != typeof(void) ||
                update?.ReturnType != typeof(void) || buy?.ReturnType != typeof(void) ||
                price?.ReturnType != typeof(int)) return false;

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
            MonoModHooks.Modify(buy, il => {
                var c = new ILCursor(il);
                var start = c.Next;
                c.Emit(OpCodes.Ldarg_0);
                c.EmitDelegate<Func<object, bool>>(BeforePayment);
                c.Emit(OpCodes.Brtrue, start);
                c.Emit(OpCodes.Ret);
            });
            MonoModHooks.Modify(price, il => {
                var c = new ILCursor(il);
                if (!c.TryGotoNext(i => i.MatchCall(typeof(ItemLoader), nameof(ItemLoader.ReforgePrice)))) {
                    other.Logger.Warn("Project Zenith could not locate the reforge price hook.");
                    return;
                }
                c.Remove();
                c.EmitDelegate<Quote>(ReforgePool.AutoPrice);
            });
            return true;
        }

        private Item Current(object ui) => slot.GetValue(ui) is { } s ? (Item)contents.GetValue(s) : null;
        private static ZenithPrefix Own(int id) => id >= PrefixID.Count ? PrefixLoader.GetPrefix(id) as ZenithPrefix : null;

        // Preserve the original per-type cache so a newly unlocked prefix can
        // reappear immediately. The menu rebuilds its selection from this view.
        private HashSet<int> Filter(HashSet<int> allowed, object ui)
        {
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
            if (panel != ui || listed == Rules.Read()) return;
            if (Current(ui) is not { IsAir: false }) { panel = null; return; }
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
                if (Own(id) is not { } prefix) continue;
                var copy = item.Clone();
                copy.ResetPrefix();
                if (copy.CanApplyPrefix(id) &&
                    ReforgePool.AutoTarget(copy, prefix, UnboundCollection.CanRoll(Main.LocalPlayer))) continue;
                running.SetValue(ui, false);
                refresh.Invoke(ui, null);
                return false;
            }
            return true;
        }
    }
}
