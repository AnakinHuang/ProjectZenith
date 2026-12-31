using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

public sealed partial class ZenithGod {
    private const int StepTicks=12;
    private GodMove resumeMove;
    private int resumeTick,veilEnd,sourceTick=-1;
    private Vector2 escape;
    private bool exactSource;
    // Protection outlasts the shift. Movement and attacks use their own
    // clocks, while only the mirror variant owns a damaging wake.
    private enum VeilKind : byte { None, Periodic, Gate, Mirror, GateMirror }
    private VeilKind veil;
    internal int VeilLength=>120+10*Tier;
    internal bool MirrorVeil=>Sheltered&&veil is VeilKind.Mirror or VeilKind.GateMirror;
    internal int VeilLeft=>veilEnd-Clock;
    internal int VeilAge=>VeilLength-VeilLeft;
    internal bool Sheltered=>Clock<veilEnd;
    internal bool Retreating=>Move==GodMove.Veil&&MirrorVeil&&Time<=StepTicks;
    internal bool Wake=>Retreating&&Time is >=2 and <=StepTicks;
    private static bool ValidVector(Vector2 v)=>float.IsFinite(v.LengthSquared())&&v.LengthSquared()>.001f;
    private Vector2 Away(Player p)=>ValidVector(NPC.Center-p.Center)?
        Vector2.Normalize(NPC.Center-p.Center):new Vector2(-Face,0);
    private Vector2 AwayFromShot(Projectile q,Player p){
        // A channelled weapon's sprite velocity is often an aim marker.
        if(q.type!=ProjectileID.FinalFractal&&!BladeContact.Controller(q)&&ValidVector(q.velocity))return Vector2.Normalize(q.velocity);
        return Away(p);
    }

    // Remote StrikeNPC packets identify the attacker, not the projectile.
    // Restrict inference to that player's intersecting incoming shots.
    private void MarkSource(int direction){
        sourceTick=Clock;exactSource=false;
        escape=new Vector2(Math.Sign(direction),0);
        int owner=NPC.lastInteraction;
        if((uint)owner>=Main.maxPlayers||!DuelField.Member(owner)||!Main.player[owner].active)return;
        var p=Main.player[owner];escape=Away(p);
        if(Main.netMode!=NetmodeID.Server)return;
        float closest=float.PositiveInfinity;
        foreach(var q in Main.ActiveProjectiles){
            if(q.owner!=owner||q.type==ProjectileID.FinalFractal||!BladeContact.Candidate(q)||BladeContact.Controller(q)||!ValidVector(q.velocity))continue;
            var v=q.velocity*(1+q.extraUpdates);
            var offset=NPC.Center-q.Center;
            var diff=offset-v*Math.Clamp(Vector2.Dot(offset,v)/v.LengthSquared(),-2f,2f);
            float d=diff.LengthSquared(),radius=74+Math.Min(54,Math.Max(q.width,q.height)*.5f);
            if(d>radius*radius||d>=closest||direction!=0&&Math.Sign(v.X)==-direction)continue;
            escape=Vector2.Normalize(v);closest=d;
        }
    }
    public override void OnHitByProjectile(Projectile q,NPC.HitInfo info,int damageDone){
        if(!SoulWorld.Host||!burstQueued||sourceTick!=Clock||exactSource||damageDone<=0||
           (uint)q.owner>=Main.maxPlayers||!DuelField.Member(q.owner))return;
        exactSource=true;escape=AwayFromShot(q,Main.player[q.owner]);
    }
    public override void OnHitByItem(Player p,Item item,NPC.HitInfo info,int damageDone){
        if(!SoulWorld.Host||!burstQueued||sourceTick!=Clock||exactSource||damageDone<=0||!DuelField.Member(p.whoAmI))return;
        exactSource=true;escape=Away(p);
    }

    // Project onto the free part of the arena. At a rail prefer a tangent
    // away from the player over a short step or a dash back through them.
    internal Vector2 Backstep(Vector2 incoming,Player p){
        var away=ValidVector(incoming)?Vector2.Normalize(incoming):Away(p);
        const float reach=336;
        var origin=NPC.Center;
        var best=Trim(origin+away*reach,68)-origin;
        if(best.LengthSquared()>=280*280)return best;
        float Score(Vector2 v)=>v.Length()+.65f*Vector2.Dot(v,away)+.35f*Vector2.Dot(v,Away(p));
        float score=Score(best);
        for(int i=1;i<=4;i++)for(int sign=-1;sign<=1;sign+=2){
            var test=Trim(origin+away.RotatedBy(i*sign*MathHelper.PiOver4)*reach,68)-origin;
            float value=Score(test);
            if(value<=score)continue;
            score=value;best=test;
        }
        return best;
    }

    private int mirrorCasts;
    internal string VeilReport(){
        string T(string cn,string en)=>Chapters.T(cn,en);
        string mode=Rift?T("星璇穿梭","Rift"):Evade>0?T("圣神闪避","Dodge"):Terminal?T("终式","Final rite"):
            !Sheltered?T("实体","Solid"):veil switch {
                VeilKind.Gate=>T("转阶段","Phase change"),
                VeilKind.Periodic=>T("周期虚化","Periodic veil"),
                VeilKind.GateMirror=>T("转阶段 · 分身","Gate + mirror"),
                _=>T("过量伤害 · 分身","Burst + mirror")
            };
        int recent=0;
        if(pressureHits!=null){
            int since=Math.Clamp(Clock-lastTick,0,BurstWindow);
            for(int i=since;i<BurstWindow&&i<=Clock;i++)recent+=pressureHits[(Clock-i)%BurstWindow];
        }
        string next=Terminal?T("终式与收招期间暂停","Paused during rite and recovery"):burstQueued?T("已蓄满","Queued"):
            burstLock>0?T("冷却 ","Cooldown ")+(burstLock/60f).ToString("0.0")+"s":
            T("近 2 秒 ","Last 2s ")+recent.ToString("N0")+" / "+BurstThreshold.ToString("N0");
        return mode+(Sheltered?" "+(VeilLeft/60f).ToString("0.0")+"s":"")+"  ·  "+
            T("分身反击 ","Mirror counters ")+mirrorCasts+"  ·  "+next;
    }
    private void Split(Player p){
        Vector2 incoming=ValidVector(escape)?escape:Away(p);
        int face=MathF.Abs(incoming.X)>.08f?(incoming.X>0?-1:1):p.Center.X<NPC.Center.X?-1:1;
        // Reserve a real edge before committing the veil. No NPC, health,
        // target, loot or separate AI is created for the image.
        if(!Spawn(GodShot.Edge,NPC.Center,Vector2.Zero,p.whoAmI,mirror:face))return;
        bool gate=Move==GodMove.Veil&&veil==VeilKind.Gate;
        resumeMove=gate?GodMove.Approach:Move;
        resumeTick=gate?0:Time;
        veil=gate?VeilKind.GateMirror:VeilKind.Mirror;
        Mod.Logger.Debug($"[PZ veil] mirror battle={Battle} tick={Clock} phase={Phase} move={Move} frame={Time}");
        veilEnd=Clock+VeilLength;
        ResetBurst();burstLock=900;mirrorCasts++;
        NPC.ai[0]=(float)GodMove.Veil;NPC.ai[1]=0;
        NPC.direction=NPC.spriteDirection=face;
        NPC.dontTakeDamage=NPC.netUpdate=true;NPC.damage=0;
        NPC.velocity=Vector2.Zero;
        Direction=Backstep(incoming,p)/StepTicks;
    }
    private void Retreat(){
        if(Retreating){
            NPC.velocity=Direction;
            if(Wake)NPC.damage=Impact;
            return;
        }
        // Resume the interrupted move, without Enter/Choose or consuming
        // an attack slot. The remaining immunity follows the original clock.
        NPC.ai[0]=(float)resumeMove;NPC.ai[1]=resumeTick;
        NPC.velocity=Direction*.20f;
        if(SoulWorld.Host)NPC.netUpdate=true;
    }
}
