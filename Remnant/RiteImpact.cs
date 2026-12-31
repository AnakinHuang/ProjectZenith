using System;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
namespace ProjectZenith.Common;

public sealed class RiteImpact : ModSystem {
    // A ModPlayer may register its own final multiplier after ModifyHitPlayer.
    // Resolve only our named attacks at the end of conversion, before vanilla
    // consumes a dodge, an immunity frame, a death prevention or a network hit.
    public override void Load(){
        On_Player.HurtModifiers.ToHurtInfo+=Resolve;
        On_Player.Hurt_PlayerDeathReason_int_int_refHurtInfo_bool_bool_int_bool_float_float_float+=WithTarget;
    }
    public override void Unload(){
        On_Player.Hurt_PlayerDeathReason_int_int_refHurtInfo_bool_bool_int_bool_float_float_float-=WithTarget;
        On_Player.HurtModifiers.ToHurtInfo-=Resolve;
    }
    // The conversion struct does not identify the victim. Scope the actual
    // recipient and source to this hurt call, including nested hits and bots.
    [ThreadStatic] private static Player victim;
    [ThreadStatic] private static PlayerDeathReason source;
    private static double WithTarget(On_Player.orig_Hurt_PlayerDeathReason_int_int_refHurtInfo_bool_bool_int_bool_float_float_float orig,
        Player p,PlayerDeathReason reason,int damage,int direction,out Player.HurtInfo info,bool pvp,bool quiet,
        int cooldown,bool dodgeable,float penetration,float scaling,float knockback){
        var was=victim;var why=source;
        const int channel=ImmunityCooldownID.Bosses;
        int index=reason?.SourceProjectileLocalIndex??-1;
        bool pierce=!pvp&&damage>0&&cooldown==channel&&(uint)index<Main.maxProjectiles&&
            Main.projectile[index] is {active:true,hostile:true,ModProjectile:GodStrike edge} q&&
            q.type==reason.SourceProjectileType&&(reason.SourcePlayerIndex==-1||q.owner==reason.SourcePlayerIndex)&&
            edge.CommitFuryCounter(p);
        bool accepted=false,priorImmune=false;
        int general=0,boss=0;
        try{
            victim=pvp?null:p;source=reason;
            if(pierce){
                // Clear only the two incoming protection timers. The game
                // still decides dodges, death protection, and the new timer.
                priorImmune=p.immune;general=p.immuneTime;boss=p.hurtCooldowns[channel];
                p.immune=false;p.immuneTime=p.hurtCooldowns[channel]=0;
            }
            double result=orig(p,reason,damage,direction,out info,pvp,quiet,cooldown,dodgeable,penetration,scaling,knockback);
            accepted=result>0&&!info.Cancelled;
            return result;
        }finally{
            victim=was;source=why;
            if(pierce&&!accepted){
                p.immune|=priorImmune;
                p.immuneTime=Math.Max(p.immuneTime,general);
                p.hurtCooldowns[channel]=Math.Max(p.hurtCooldowns[channel],boss);
            }
        }
    }

    internal static bool Special(Projectile q)=>q.ModProjectile switch{
        TrialBlade=>TrialShot.Kind(q) is TrialShot.Spell or TrialShot.Prism or TrialShot.Well,
        GodStrike shot=>shot.Style is GodShot.Rays or GodShot.Well,
        _=>false
    };
    // Ceiling in integer space. The current maximum includes equipped life
    // bonuses and never shrinks with missing health. Avoid overflow at int.MaxValue.
    internal static int Heavy(int fixedDamage,int life,bool collapse,bool enabled){
        if(!enabled||life<=0)return fixedDamage;
        int floor=(int)(((long)life*(collapse?80:75)+99)/100);
        return Math.Max(fixedDamage,floor);
    }
    private static Player.HurtInfo Resolve(On_Player.HurtModifiers.orig_ToHurtInfo orig,
        ref Player.HurtModifiers state,int damage,int defense,float effectiveness,float kb,bool immune){
        var reason=state.DamageSource;
        int index=reason?.SourceProjectileLocalIndex??-1;
        int points=0;
        bool local=victim!=null&&reason!=null&&ReferenceEquals(reason,source);
        var god=local?ZenithGod.Active:null;
        bool exposed=god!=null&&victim.GetModPlayer<GodMotion>().Vulnerable(god);
        if(exposed&&index<0&&reason.SourceNPCIndex==god.NPC.whoAmI)
            points=god.ContactDamage(victim);
        if((uint)index<Main.maxProjectiles&&Main.projectile[index] is {active:true,hostile:true} q&&
            // Projectile.Damage uses -1 for hostile PvE hits, whereas
            // the ownership path stores the projectile owner itself.
            q.type==reason.SourceProjectileType&&(reason.SourcePlayerIndex==-1||q.owner==reason.SourcePlayerIndex)
            &&(Special(q)||exposed&&q.ModProjectile is GodStrike attack&&attack.Belongs(god))){
            points=(int)Math.Min(int.MaxValue,q.damage*2L);
            if(local&&points>0&&Special(q)){
                bool collapse=q.ModProjectile is GodStrike shot?shot.Style==GodShot.Well:TrialShot.Kind(q)==TrialShot.Well;
                points=Heavy(points,victim.statLifeMax2,collapse,ModContent.GetInstance<ZenithBalance>().TrialLifeFloor);
            }
        }
        var info=orig(ref state,damage,defense,effectiveness,kb,immune);
        if(points>0&&!info.Cancelled)info.Damage=points;
        return info;
    }
    // Hostile projectile damage is stored at half the encounter budget. Fix the
    // final number inside ToHurtInfo, without subtracting life, re-hitting the
    // player, clearing immunity or interrupting the normal dodge / PreKill path.
    internal static void Fixed(ref Player.HurtModifiers modifiers,int stored){
        if(stored<=0)return;
        int points=checked(2*stored);
        modifiers.ScalingArmorPenetration+=1f;
        modifiers.ModifyHurtInfo+=(ref Player.HurtInfo info)=>info.Damage=points;
    }
}
