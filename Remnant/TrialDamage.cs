using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

internal readonly record struct DamageSource(int Type,int Contact) {
    // Ceiling is applied once. In particular 110 vs 100 becomes 125,
    // whereas an existing 140 stays 140, even after a second initialization.
    internal int Floor(int prior)=>(int)Math.Max(prior,Math.Min(int.MaxValue,(5L*Contact+3)/4));
}

// Same mandatory roster as armour. Read a detached NPC in the current
// difficulty, never one mid-attack or a cached projectile's raw half-damage.
// This only runs at the briefing / encounter boundary, outside SetDefaults.
public sealed class TrialDamage:ModSystem {
    private static readonly Dictionary<(int,int,int,bool,float),DamageSource> cache=new();
    public override void ClearWorld()=>cache.Clear();
    public override void Unload()=>cache.Clear();

    internal static DamageSource For(int stage,int mode,int bracket){
        int page=stage==7&&mode>0&&Forge.Extended?7+TrialScale.Column(bracket):stage;
        var key=(page,mode,TrialFight.Difficulty,WorldGen.crimson,Main.GameModeInfo.EnemyDamageMultiplier);
        if(cache.TryGetValue(key,out var stored))return stored;
        DamageSource best=default;
        HashSet<int> seen=new();
        void Include(int id){
            if(id<=0||id==NPCID.WallofFlesh||!seen.Add(id)||!ContentSamples.NpcsByNetId.TryGetValue(id,out var sample)||
                !TrialScale.Regular(id,sample)||TrialArmour.BaseDR(sample)>=.80f)return;
            int contact=sample.defDamage;
            try{
                var unit=new NPC();
                unit.SetDefaults(id);
                contact=unit.defDamage;
            }catch(Exception e){
                ModContent.GetInstance<TrialDamage>().Mod.Logger.Warn($"Trial contact sample {id} uses base damage: {e.Message}");
            }
            if(contact>best.Contact)best=new(id,contact);
        }
        foreach(var entry in Chapters.All){
            if(!entry.Required||entry.Page!=page)continue;
            foreach(int id in entry.Types){
                if(mode==0&&id>=NPCID.Count)continue;
                // Full-wall collision and worm heads are never ordinary dash references.
                Include(id);
            }
        }
        // VII: no optional crossover or endgame boss can lift a lower tier.
        // Its independently measured four brackets already include contact calibration.
        if(stage==7&&mode>0)best=best with { Contact=Math.Min(best.Contact,
            TrialScale.Budget(TrialFight.Difficulty,mode,bracket,1).hit*4/5) };
        if(best.Contact>0)cache[key]=best;
        return best;
    }
}
public partial class TrialAvatar {
    // Apply the floor once, then preserve each attack's share of a dash.
    internal int ShotDamage(float ratio,bool reflect=false)=>
        Math.Max(1,reflect?(int)(Touch*ratio):(int)MathF.Round(Touch*ratio));
}

