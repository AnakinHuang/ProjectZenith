using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;
namespace ProjectZenith.Common;

// Marked-as-downed in Boss Checklist is cosmetic. Only the actual saved trial
// wins decide the next chapter, claims and final awakening.
public sealed class RemnantLog : ModSystem
{
    internal static readonly string[] Keys=["","RemnantDawn","RemnantBlight","RemnantNight","RemnantHoly","RemnantHero","RemnantTerra","RemnantZenith","ZenithGod"];
    private static readonly float[] Order=[0,2.1f,3.8f,7.1f,11.2f,12.2f,13.2f,18.1f,18.2f];
    // A recommendation, never a progression gate. Checklist registers once
    // at load, before a world, difficulty or initiator outfit is selected.
    internal static float Progression(int stage,bool calamity)=>calamity&&stage==7?18.8f:calamity&&stage==8?24f:Order[stage];
    public override void PostSetupContent(){
        if(!ModLoader.TryGetMod("BossChecklist",out var book))return;
        if(book.Version<new Version(1,6)){
            Mod.Logger.Warn("Boss Checklist needs the LogBoss API to list the eight trials.");
            return;
        }
        for(int i=1;i<=8;i++){
            int stage=i, id=i==8?ModContent.NPCType<ZenithGod>():TrialFight.TypeFor(stage);
            var (trophy,lore)=global::ProjectZenith.Keepsakes.TrialMementos.Pair(stage-1);
            var extra=new Dictionary<string,object>{
                ["collectibles"]=new List<int>{trophy,lore,global::ProjectZenith.Relics.TrialRelic.ItemAt(stage-1)},
                ["spawnItems"]=new List<int>{TrialSeal.TypeFor(stage)},
                ["displayName"]=NPCLoader.GetNPC(id).DisplayName,
                ["spawnInfo"]=Mod.GetLocalization("Remnant.Trial"+stage),
                ["customPortrait"]=(Action<SpriteBatch,Rectangle,Color>)((b,r,c)=>{if(stage==8)GodArt.Portrait(b,r,c);else RiteArt.Portrait(b,r,c,stage);})
            };
            try{
                object result=book.Call("LogBoss",Mod,Keys[stage],Progression(stage,ModLoader.HasMod("CalamityMod")),
                    (Func<bool>)(()=>(SoulWorld.Beaten&(1<<stage))!=0),id,extra);
                if(result is string status && status!="Success")Mod.Logger.Warn("Boss Checklist rejected "+Keys[stage]+": "+status);
            }catch(Exception e){
                Mod.Logger.Warn("Could not register "+Keys[stage]+" with Boss Checklist: "+e.Message);
            }
        }
    }
}

