using System;
using System.Linq;
using System.Reflection;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

// Both editors build their lists by repeatedly reforging disposable copies.
// Restrict the integration to those two sample sites. The actual reforge and
// select buttons, other modifiers, display order and permissions stay native.
public sealed class PrefixEditors : ModSystem
{
    private ZenithPrefix[] prefixes;
    private delegate bool HeroSample(Item copy, ref int next);

    public override void PostSetupContent()
    {
        prefixes = Mod.GetContent<ZenithPrefix>().ToArray();
        if (Main.dedServ) return;
        Link("HEROsMod", "HEROsMod.HEROsModServices.PrefixWindow", "GetValidPrefixesForItem", Hero);
        Link("DragonLens", "DragonLens.Content.Tools.Editors.ItemEditorState", "BuildPrefixEditor", Lens);
    }

    internal int[] Ids(Item item) =>
        (prefixes ?? Mod.GetContent<ZenithPrefix>().ToArray())
            .Where(p => item == null || Offer(item, p)).Select(p => p.Type).ToArray();

    private void Link(string name, string type, string method, ILContext.Manipulator edit)
    {
        if (!ModLoader.TryGetMod(name, out var mod)) return;
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var target = mod.Code.GetType(type)?.GetMethod(method, flags, null, Type.EmptyTypes, null);
        if (target?.ReturnType != typeof(void)) {
            Mod.Logger.Warn($"Could not locate {name} {mod.Version} modifier list. Leaving it unchanged.");
            return;
        }
        MonoModHooks.Modify(target, edit);
    }

    // HERO stops after 100 consecutive misses. Offer every eligible PZ entry
    // once on this invocation, then let the editor sample the other pools.
    private void Hero(ILContext il)
    {
        var c = new ILCursor(il);
        if (!c.TryGotoNext(i => i.MatchCallOrCallvirt<Item>(nameof(Item.SetDefaults)),
                i => i.MatchLdloc(out _), i => i.MatchLdcI4(-2),
                i => i.MatchCallOrCallvirt<Item>(nameof(Item.Prefix)), i => i.MatchPop())) {
            Mod.Logger.Warn("Unrecognized HERO prefix sampler. Leaving it unchanged.");
            return;
        }
        var next = new VariableDefinition(il.Method.Module.TypeSystem.Int32);
        il.Body.Variables.Add(next);
        il.Body.InitLocals = true;
        c.Index += 2;
        c.RemoveRange(2);
        c.Emit(OpCodes.Ldloca, next);
        c.EmitDelegate<HeroSample>(SampleHero);
    }

    private bool SampleHero(Item copy, ref int next)
    {
        while (next < prefixes.Length) {
            var prefix = prefixes[next++];
            if (Offer(copy, prefix)) return copy.Prefix(prefix.Type);
        }
        return ReforgePool.SampleOther(copy);
    }

    // DragonLens already has the ID in its outer loop. Read the exact local
    // used in its comparison, rather than assuming a specific slot number.
    private void Lens(ILContext il)
    {
        var c = new ILCursor(il);
        int id = -1;
        if (!c.TryGotoNext(i => i.MatchDup(), i => i.MatchLdcI4(-2),
                i => i.MatchCallOrCallvirt<Item>(nameof(Item.Prefix)), i => i.MatchPop(),
                i => i.MatchLdfld<Item>(nameof(Item.prefix)), i => i.MatchLdloc(out id),
                i => i.OpCode == OpCodes.Bne_Un || i.OpCode == OpCodes.Bne_Un_S)
            || il.Body.Variables[id].VariableType.FullName != typeof(int).FullName) {
            Mod.Logger.Warn("Unrecognized DragonLens prefix sampler. Leaving it unchanged.");
            return;
        }
        c.Index++;
        c.RemoveRange(2);
        c.Emit(OpCodes.Ldloc, il.Body.Variables[id]);
        c.EmitDelegate<Func<Item, int, bool>>(SampleLens);
    }

    private static bool SampleLens(Item copy, int id) =>
        id >= PrefixID.Count && PrefixLoader.GetPrefix(id) is ZenithPrefix prefix
            ? Offer(copy, prefix) && copy.Prefix(id)
            : ReforgePool.SampleOther(copy);

    private static bool Offer(Item copy, ZenithPrefix prefix) =>
        (prefix is not EmpyreanPrefix || Empyrean.Available) &&
        copy.CanApplyPrefix(prefix.Type);
}
