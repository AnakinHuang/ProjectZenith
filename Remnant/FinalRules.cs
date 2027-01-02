using System;
using System.Reflection;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

// Only the final encounter reads these switches. No external types in signatures,
// no dependencies on mod installation order or on the chosen player loadout.
internal enum FinalRoute : byte { Standard, Eternity, Masochist, MasoDeath }

internal readonly record struct FinalRules(int Tier,int Mode,FinalRoute Route,bool FullSword) {
    private static bool Flag(string mod,string type,string name){
        if(!ModLoader.TryGetMod(mod,out var loaded))return false;
        var t=loaded.Code.GetType(type);
        const BindingFlags flags=BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
        try{
            return (t?.GetProperty(name,flags)?.GetValue(null)??t?.GetField(name,flags)?.GetValue(null)) is true;
        }catch(TargetInvocationException){return false;}
    }
    internal static FinalRules Current(){
        int d=TrialFight.Difficulty,m=TrialAvatar.Mode();
        var config=ModContent.GetInstance<ZenithBalance>();
        const string souls="FargowiltasSouls",handler="FargowiltasSouls.Core.ModeHandler";
        bool fargo=config?.FargoFinal!=false&&ModLoader.HasMod(souls);
        bool eternity=fargo&&Flag(souls,handler,"EternityMode");
        bool maso=fargo&&Flag(souls,handler,"MasochistMode");
        bool combined=maso&&m>0&&Flag("FargowiltasCrossmod",
            "FargowiltasCrossmod.Core.Calamity.Systems.CalDLCWorldSavingSystem","MasoDeath");
        bool malice=d==3&&m>0&&Flag("CalamityMod","CalamityMod.World.CalamityWorld","MaliceMode");
        return Resolve(d,m,eternity,maso,combined,malice);
    }
    internal static FinalRules Resolve(int tier,int mode,bool eternity,bool maso,bool combined,bool malice){
        var route=mode==0?(maso?FinalRoute.Masochist:eternity?FinalRoute.Eternity:FinalRoute.Standard):
            tier==3&&maso&&combined?FinalRoute.MasoDeath:FinalRoute.Standard;
        if(route==FinalRoute.MasoDeath)mode=3;
        // A plain FTW world alone is not a Death or Malice world.
        return new(tier,mode,route,tier==3&&mode>0&&(mode==3||malice));
    }
    // Resolve once from the same encounter fields sent by SendExtraAI.
    // Use the strongest active rule. A master world and Revengeance never stack.
    internal static int PrismQuarters(int tier,int mode,FinalRoute route){
        if(route is FinalRoute.Masochist or FinalRoute.MasoDeath||tier==3&&mode==3)return 7;
        if(route==FinalRoute.Eternity||mode==3)return 6;
        return tier>=2||mode==2?5:4;
    }
    internal (int hp,int hit,int armor,float dr) Budget(int people){
        var original=TrialScale.Budget(Tier,Mode,0,people,true);
        if(Route==FinalRoute.Standard)return original;
        if(Route==FinalRoute.MasoDeath)return (TrialScale.Team(8640000,people),original.hit,original.armor,original.dr);
        // Dedicated post-Moon Lord calibration. These profiles never alter VII.
        (int life,int hit,int def) row=Route==FinalRoute.Masochist?Tier switch{
            0=>(1350000,540,118),1=>(2100000,790,131),2=>(3400000,1160,143),_=>(4500000,1400,155)
        }:Tier switch{
            0=>(970000,410,112),1=>(1500000,590,122),2=>(2600000,870,136),_=>(3600000,1110,145)
        };
        return (TrialScale.Team(row.life,people),row.hit,row.def,original.dr);
    }
    internal string Label=>Route switch{
        FinalRoute.Eternity=>Chapters.T("法狗·永恒","Eternity"),
        FinalRoute.Masochist=>Chapters.T("法狗·受虐","Masochist"),
        FinalRoute.MasoDeath=>Chapters.T("受虐死亡","Maso-Death"),
        _=>""
    };
}

public sealed partial class ZenithGod {
    internal FinalRoute Route;
    internal bool FullSword;
    internal const int SuitLifeRate=40;
    private int pendingBudget;
    // Resolve after external modifiers, before the separate Boss Rush multiplier.
    // The suit increases the health bar, not the burst check or the dragon.
    private void LockLife(bool rush=false){
        int budget=pendingBudget;
        if(budget<=0)return;
        pendingBudget=0;
        int ordinary=NPC.lifeMax;
        TrialAvatar.ApplySuitLife(NPC,budget,SuitLifeRate);
        if(rush){
            ordinary=RushFinale.Life(ordinary);
            StartRush();
        }
        LockSupportScale();
        summonBudget=ordinary;
    }
    // Store the encounter base after external/team scaling and Rush, before
    // suit scaling. Only the burst check uses square-root adaptation.
    private double supportFactor=1;
    internal static double SupportScale(float percent,bool adapt)=>
        !adapt||percent<=0||!float.IsFinite(percent)?1:1/Math.Sqrt(1+percent*.01d);
    private int summonBudget;
    private int SummonHP=>summonBudget>0?summonBudget:NPC.lifeMax;
    internal int SupportHP=>Math.Max(1,(int)Math.Round(SummonHP*supportFactor));
    internal int WyrmLife=>TrialScale.DragonLife(8,SummonHP,false,Mode,Tier);
    private void LockSupportScale(){
        supportFactor=Mode==0?1:SupportScale(TrialAvatar.BoostPercent(),
            ModContent.GetInstance<ZenithBalance>()?.ScaleFinalMechanics!=false);
    }
}

