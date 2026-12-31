using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using static ProjectZenith.Common.Chapters;
namespace ProjectZenith.Common;

// -1 is the regular "no keeper" sentinel. Only this distinct source requests
// a portable invitation. The server never takes an item type or cost on trust.
public abstract class TrialSeal : ModItem {
    internal const int Portable=-2,Sunrise=9;
    public sealed override string Texture=>"ProjectZenith/Remnant/"+Name;
    internal abstract int Stage {get;}
    internal static int TypeFor(int stage)=>stage switch{
        1=>ModContent.ItemType<DawnSeal>(), 2=>ModContent.ItemType<BlightSeal>(),
        3=>ModContent.ItemType<NightfallSeal>(),4=>ModContent.ItemType<HallowedSeal>(),
        5=>ModContent.ItemType<HeroSeal>(),6=>ModContent.ItemType<TerraSeal>(),
        7=>ModContent.ItemType<CrownSeal>(),8=>ModContent.ItemType<UnionSeal>(),
        Sunrise=>ModContent.ItemType<DaybreakSeal>(),_=>0
    };
    // Full, pre-discount Mutant prices in gold. The Remnant charges half
    // in copper to preserve half-gold prices, plus one matching gel.
    internal static int Full(int stage)=>Item.buyPrice(gold:stage switch{
        1=>8,2=>10,3=>20,4=>40,5=>50,6=>60,7=>100,8 or Sunrise=>300,_=>0
    });
    internal static bool Unlocked(int stage)=>stage==Sunrise?SoulWorld.RadiantVictory:
        stage is >=1 and <=8&&(SoulWorld.Beaten&(1<<stage))!=0;
    internal static int Slot(Player p,int stage)=>Find(p,TypeFor(stage));
    internal static int Find(Player p,int type){
        if(type<=0)return -1;
        for(int k=0;k<58;k++)if(p.inventory[k] is {stack:>0} it&&it.type==type)return k;
        return -1;
    }
    internal static bool Has(Player p,int stage)=>Unlocked(stage)&&Slot(p,stage)>=0;
    internal static bool Source(Player p,int npc,int stage)=>npc==Portable?Has(p,stage):SoulWire.Available(p,npc);
    internal static void Spend(Player p,int stage)=>SpendAt(p,Slot(p,stage));
    internal static void SpendAt(Player p,int slot){
        if(slot<0)return;
        var it=p.inventory[slot];
        int type=it.type,count=it.stack;
        if(--it.stack<=0)it.TurnToAir();
        SoulWire.Payment(p,slot,type,count);
    }
    public sealed override void SetStaticDefaults(){
        ItemID.Sets.SortingPriorityBossSpawns[Type]=Stage==Sunrise?20:5+Stage*2;
        Item.ResearchUnlockCount=3;
    }
    public sealed override void SetDefaults(){
        Item.width=Item.height=34;Item.maxStack=Item.CommonMaxStack;
        Item.useTime=Item.useAnimation=30;Item.useStyle=ItemUseStyleID.HoldUp;
        Item.consumable=true;Item.rare=Stage switch {1 or 2=>ItemRarityID.Blue,3=>ItemRarityID.Orange,
            4 or 5=>ItemRarityID.Pink,6=>ItemRarityID.Lime,7=>ItemRarityID.Red,_=>ItemRarityID.Purple};
        Item.value=Full(Stage)/2;Item.UseSound=SoundID.Item4;
    }
    public sealed override bool ConsumeItem(Player p)=>false;
    public sealed override bool CanUseItem(Player p){
        bool ready=!p.dead&&!p.ghost&&Unlocked(Stage)&&!DuelField.Running&&SoulWorld.Awakening<=0&&!TrialFight.Busy();
        if(ready&&Stage==Sunrise)ready=EmpressDay.ValidSite(p);
        if(!ready&&p.whoAmI==Main.myPlayer&&p.itemAnimation==0)
            SoulWire.Tell(p,!Unlocked(Stage)?T("本世界尚未击败对应首领。","Defeat this boss in this world first."):
                Stage==Sunrise&&!EmpressDay.ValidSite(p)?T("请在白天的神圣之地使用。","Use this in the Hallow during the day."):
                T("已有首领或试炼在场。","A boss or trial is already active."));
        return ready;
    }
    public sealed override bool? UseItem(Player p){
        if(p.whoAmI!=Main.myPlayer)return true;
        if(Stage==Sunrise)SoulWire.Request(Portable,SoulAction.Challenge,Stage,0);
        else{
            Main.playerInventory=false;RemnantDesk.Close();DuelHud.Prepare(Portable,Stage);
        }
        return true;
    }
}
public sealed class DawnSeal:TrialSeal{internal override int Stage=>1;}
public sealed class BlightSeal:TrialSeal{internal override int Stage=>2;}
public sealed class NightfallSeal:TrialSeal{internal override int Stage=>3;}
public sealed class HallowedSeal:TrialSeal{internal override int Stage=>4;}
public sealed class HeroSeal:TrialSeal{internal override int Stage=>5;}
public sealed class TerraSeal:TrialSeal{internal override int Stage=>6;}
public sealed class CrownSeal:TrialSeal{internal override int Stage=>7;}
public sealed class UnionSeal:TrialSeal{internal override int Stage=>8;}
public sealed class DaybreakSeal:TrialSeal{internal override int Stage=>Sunrise;}

public sealed class SealVendors:ModSystem {
    public override void PostSetupContent(){
        if(!ModLoader.TryGetMod("Fargowiltas",out var mutant))return;
        try{
            mutant.Call("AddSummon",11.1f,ItemID.MechdusaSummon,(Func<bool>)(()=>SummonStock.Mech),SummonStock.MechPrice);
        }catch(Exception ex){Mod.Logger.Warn($"Mutant Mechdusa: {ex.Message}");}
        for(int i=1;i<=9;i++){
            int stage=i;
            float order=stage==9?23.9f:RemnantLog.Progression(stage,Cal);
            try{
                mutant.Call("AddSummon",order,TrialSeal.TypeFor(stage),
                    (Func<bool>)(()=>TrialSeal.Unlocked(stage)),TrialSeal.Full(stage));
            }catch(Exception ex){Mod.Logger.Warn($"Mutant summon {stage}: {ex.Message}");}
        }
    }
}

