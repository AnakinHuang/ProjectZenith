using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using ProjectZenith.Common;

namespace ProjectZenith.Items;

public abstract class AscentGel : ModItem
{
    internal abstract int Step { get; }
    public override void SetDefaults() {
        Item.width=22; Item.height=22;
        Item.maxStack=Item.CommonMaxStack;
        Item.rare=Step+1;
        Item.value=Item.buyPrice(silver:JourneyForge.Prices[Step]);
    }
}
public abstract class ScalePiece : ForgedPiece
{
    internal abstract int Step { get; }
    public override void SetDefaults() {
        Item.width=24; Item.height=24;
        Item.maxStack=1;
        Item.rare=Step+1;
        Item.value=Item.sellPrice(silver:Step*10);
    }
    public override void ModifyTooltips(System.Collections.Generic.List<TooltipLine> lines) {}
}

public sealed class DawnGel : AscentGel { internal override int Step => 1; }
public sealed class BlightGel : AscentGel { internal override int Step => 2; }
public sealed class NightfallGel : AscentGel { internal override int Step => 3; }
public sealed class SanctumGel : AscentGel { internal override int Step => 4; }
public sealed class HeroGel : AscentGel { internal override int Step => 5; }
public sealed class TerraGel : AscentGel { internal override int Step => 6; }
public sealed class CrownGel : AscentGel { internal override int Step => 7; }
public sealed class Scale1Crown : ScalePiece { internal override int Step => 1; }
public sealed class Scale1Coat : ScalePiece { internal override int Step => 1; }
public sealed class Scale1Leg : ScalePiece { internal override int Step => 1; }
public sealed class RedCrown : ScalePiece { internal override int Step => 2; }
public sealed class RedCoat : ScalePiece { internal override int Step => 2; }
public sealed class RedLeg : ScalePiece { internal override int Step => 2; }
public sealed class Scale2Crown : ScalePiece { internal override int Step => 2; }
public sealed class Scale2Coat : ScalePiece { internal override int Step => 2; }
public sealed class Scale2Leg : ScalePiece { internal override int Step => 2; }
public sealed class Scale2Pinion : ScalePiece { internal override int Step => 2; }
public sealed class Scale3Crown : ScalePiece { internal override int Step => 3; }
public sealed class Scale3Coat : ScalePiece { internal override int Step => 3; }
public sealed class Scale3Leg : ScalePiece { internal override int Step => 3; }
public sealed class Scale3Pinion : ScalePiece { internal override int Step => 3; }
public sealed class Scale4Crown : ScalePiece { internal override int Step => 4; }
public sealed class Scale4Coat : ScalePiece { internal override int Step => 4; }
public sealed class Scale4Leg : ScalePiece { internal override int Step => 4; }
public sealed class Scale4Pinion : ScalePiece { internal override int Step => 4; }
// These plates are issued together but can still be used separately.
public sealed class HeroPlateSet : ScalePiece
{
    internal override int Step => 5;
    public override bool CanRightClick() => JourneyForge.SplitHero(History,out _) || History is null;
    internal Item[] Unpack(){
        if(!JourneyForge.SplitHero(History,out var keys) && History!=null)return null;
        var plates=new Item[3];
        for(int j=0;j<3;j++){
            var item=new Item(JourneyForge.Metal[5][j]);
            // Journey duplicates have no payment. Never invent shimmer credit.
            if(keys!=null)((ScalePiece)item.ModItem).AssignPlate(keys[j]);
            plates[j]=item;
        }
        return plates;
    }
    public override void RightClick(Player player){
        var plates=Unpack();
        if(plates==null)return;
        var source=player.GetSource_OpenItem(Type);
        foreach(var plate in plates)player.QuickSpawnItem(source,plate,1);
    }
}

public sealed class Scale5Crown : ScalePiece { internal override int Step => 5; }
public sealed class Scale5Coat : ScalePiece { internal override int Step => 5; }
public sealed class Scale5Leg : ScalePiece { internal override int Step => 5; }
public sealed class Scale5Pinion : ScalePiece { internal override int Step => 5; }
public sealed class Scale6Crown : ScalePiece { internal override int Step => 6; }
public sealed class Scale6Coat : ScalePiece { internal override int Step => 6; }
public sealed class Scale6Leg : ScalePiece { internal override int Step => 6; }
public sealed class Scale6Pinion : ScalePiece { internal override int Step => 6; }
public sealed class Scale7Crown : ScalePiece { internal override int Step => 7; }
public sealed class Scale7Coat : ScalePiece { internal override int Step => 7; }
public sealed class Scale7Leg : ScalePiece { internal override int Step => 7; }
public sealed class Scale7Pinion : ScalePiece { internal override int Step => 7; }
