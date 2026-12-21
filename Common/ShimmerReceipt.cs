using System.Collections.Generic;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using Terraria;
using Terraria.ModLoader;
using ProjectZenith.Items;

namespace ProjectZenith.Common;

// Vanilla chooses the first recipe for every item of a type. Substitute
// the ingredient sequence only for this craft, without modifying a shared
// recipe or reimplementing Terraria's shimmer, spawning or network code.
public sealed class ShimmerReceipt : ModSystem
{
    bool installed;
    public override void Load()
    {
        IL_Item.GetShimmered+=Match;
        On_Item.CanShimmer+=Available;
    }
    public override void Unload()
    {
        On_Item.CanShimmer-=Available;
        IL_Item.GetShimmered-=Match;
        installed=false;
    }
    private bool Available(On_Item.orig_CanShimmer orig,Item item) =>
        (item.ModItem is not ForgedPiece gear || installed && !gear.MissingMaterials && !gear.NoSource) && orig(item);
    private void Match(ILContext il)
    {
        var c=new ILCursor(il);
        if(!c.TryGotoNext(MoveType.After,x=>x.MatchLdfld<Recipe>("customShimmerResults")) ||
           !c.TryGotoNext(MoveType.Before,x=>x.OpCode==OpCodes.Callvirt &&
               x.Operand is Mono.Cecil.MethodReference m && m.Name=="GetEnumerator" &&
               m.DeclaringType.FullName=="System.Collections.Generic.IEnumerable`1<Terraria.Item>")) {
            Mod.Logger.Warn("Unrecognized shimmer loop. Project Zenith recycling disabled to protect materials.");
            return;
        }
        c.Emit(OpCodes.Ldarg_0);
        c.EmitDelegate((IEnumerable<Item> original,Item item) =>
            item.ModItem is ForgedPiece gear ? gear.Recover() : original);
        installed=true;
    }
}
