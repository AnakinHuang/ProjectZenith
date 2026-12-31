using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using static System.MathF;

namespace ProjectZenith.Common;

// Speeds are pixels per game tick. Reaction times are not scaled by Calamity
// life, projectile damage, global difficulty packs or the number of players.
internal readonly record struct TrialRead(int Interval,int Look,int Ways,int Step,int Pause,int Dash,
    int Reload,int CutLimit,int Bounces,int Intent){
    // Minimum start-to-start delay in ticks for BOTH signature cuts and counters.
    // Early mobility is limited. III and V retain their three-move windows,
    // and the long Zenith wave gets more recovery outside Legendary.
    //                     Classic / Expert / Master / Legendary
    private static readonly int[,] CutTicks={
        {495,450,420,375}, // I
        {480,435,405,360}, // II, either evil
        {450,420,390,360}, // III
        {465,435,405,360}, // IV
        {450,420,390,360}, // V, either hour
        {480,435,405,360}, // VI
        {510,450,405,360}  // VII
    };
    internal static TrialRead For(int tier,int calamity,int stage){
        int rank=Math.Clamp(calamity-1,0,2);
        int reload=CutTicks[stage-1,tier]-15*rank;
        TrialRead baseRead=World(tier,reload);
        if(rank==0)return baseRead;
        return baseRead with {
            Interval=Math.Max(1,baseRead.Interval-rank),Look=baseRead.Look+2*rank,
            Ways=baseRead.Ways+2*rank,Pause=Math.Max(0,baseRead.Pause-(tier<2?6:3)*rank),
            Dash=Math.Max(0,baseRead.Dash-(tier==2?8:4)*rank),
            Intent=Math.Max(0,baseRead.Intent-(tier==2?6:3)*rank)
        };
    }
    private static TrialRead World(int tier,int reload)=>tier switch {
        0=>new(12,12,6,8,102,0,reload,3,0,0),
        1=>new(6,17,10,9,48,0,reload,6,0,0),
        2=>new(5,20,16,10,24,86,reload,10,1,64),
        _=>new(1,26,24,11,0,38,reload,16,3,28)
    };
}

public partial class TrialAvatar {
    private readonly record struct Incoming(Vector2 Offset,Vector2 Speed,Vector2 Size,float Life) {
        // Relative swept rectangles, including extraUpdates on fast ammunition.
        internal float Time(Vector2 step){
            float enter=0,exit=Life;
            Vector2 relative=Speed-step;
            return TrialImpact.Slab(Offset.X,relative.X,Size.X,ref enter,ref exit)&&
                TrialImpact.Slab(Offset.Y,relative.Y,Size.Y,ref enter,ref exit)?enter:float.PositiveInfinity;
        }
    }
    private Incoming[] incoming;
    private int scan,delayStep,delayBurst,delayIntent;
    private byte combatMode;
    internal TrialRead Tactics{
        get{
            var cfg=TrialRead.For(Tier,combatMode,Stage);
            if(!Graded)return cfg;
            int ease=3-refinement;
            return cfg with { Reload=Math.Max(360,cfg.Reload+ease*24),Interval=cfg.Interval+ease,
                Look=Math.Max(8,cfg.Look-ease*2),Pause=cfg.Pause+ease*8 };
        }
    }
    // Budgets, damage mitigation and equipment remain fixed at spawn.
    // Sample changes only on the first tick of a new move, never during a tell.
    private void RefreshStance(){
        if(!SoulWorld.Host)return;
        byte next=(byte)Mode();
        if(combatMode==next)return;
        combatMode=next;
        NPC.ai[1]=78+Cycle*Span;
        extraSpin=Death&&Tier==3;
        scan=0;
        NPC.netUpdate=true;
    }
    internal int DrawSide {get;private set;}
    internal bool SideCut=>Signature&&(Skill is 2 or 4);
    private void FaceSlash(int playerSide){
        int age=Tick-Warn;
        if(Clock<78||!SideCut||age< -22||age>35)DrawSide=0;
        else if(age<=5&&CutDelay<=13-age&&DrawSide==0){
            DrawSide=playerSide;
            NPC.netUpdate=true;
        }
        NPC.spriteDirection=NPC.direction=DrawSide==0?playerSide:DrawSide;
    }
    internal int CutDelay{get;private set;}
    internal int CounterLeft{get;private set;}
    internal int StepLeft{get;private set;}
    internal bool Breaking{get;private set;}
    internal Vector2 Route{get;private set;}
    internal bool Sidestep=>StepLeft>0;
    internal bool Countering=>CounterLeft>0;
    internal const int Answer=19;
    private bool chargingSafe;
    internal bool Reposition=>Sidestep||Countering||chargingSafe;

    internal void ResetStep(){
        StopSeries();DrawSide=0;StepLeft=CounterLeft=0;Route=default;Breaking=chargingSafe=false;
    }
    internal void ResetTactics(){
        scan=delayStep=delayBurst=delayIntent=CutDelay=0;
        ResetStep();
    }
    private void WriteTactics(BinaryWriter w){
        w.Write((byte)extraPasses);w.Write((byte)returnAge);w.Write(returnVelocity.X);w.Write(returnVelocity.Y);
        w.Write(combatMode);w.Write((sbyte)DrawSide);
        w.Write((short)CutDelay);w.Write((byte)CounterLeft);w.Write((byte)StepLeft);
        w.Write(Breaking);w.Write(chargingSafe);w.Write(Route.X);w.Write(Route.Y);
    }
    private void ReadTactics(BinaryReader r){
        extraPasses=r.ReadByte();returnAge=r.ReadByte();returnVelocity=new(r.ReadSingle(),r.ReadSingle());
        combatMode=r.ReadByte();DrawSide=r.ReadSByte();
        CutDelay=r.ReadInt16();CounterLeft=r.ReadByte();StepLeft=r.ReadByte();
        Breaking=r.ReadBoolean();chargingSafe=r.ReadBoolean();Route=new(r.ReadSingle(),r.ReadSingle());
        if(Reposition||Turning)NPC.damage=0;
    }
    private void TickTactics(){
        if(CutDelay>0)CutDelay--;
        if(CounterLeft>0)CounterLeft--;
        if(StepLeft>0&&--StepLeft==0){Breaking=false;Route=Vector2.Zero;}
        if(delayStep>0)delayStep--;
        if(delayBurst>0)delayBurst--;
        if(delayIntent>0)delayIntent--;
        if(scan>0)scan--;
    }
    internal bool Cut(Vector2 direction,bool counter){
        if(!SoulWorld.Host||CutDelay>0||Clock<78||InRite||Recovering||Evading||Countering)return false;
        int side=Abs(direction.X)<.01f?NPC.direction:Math.Sign(direction.X);
        if(side==0)side=1;
        if(!Fire(NPC.Center,side*Vector2.UnitX,TrialShot.DrawCut,0,1,counter))return false;
        CutDelay=Tactics.Reload;
        DrawSide=counter?0:side;
        if(counter){
            StepLeft=0;Route=default;Breaking=false;
            CounterLeft=Answer;NPC.damage=0;NPC.velocity*=.26f;
            NPC.direction=NPC.spriteDirection=side;
            chargingSafe=true;
        }
        NPC.netUpdate=true;
        return true;
    }
    // Never borrow third-party AI, ownership or damage. Only short-lived
    // projectiles belonging to real contestants can join this exchange.
    internal bool Readable(Projectile shot){
        if(!Transient(shot)||shot.hide||shot.minionSlots>0||shot.timeLeft<=0||
            !float.IsFinite(shot.Center.X)||!float.IsFinite(shot.Center.Y)||
            shot.velocity.LengthSquared()<.3f||!float.IsFinite(shot.velocity.LengthSquared())||
            shot.width>256||shot.height>256||ProjectileID.Sets.IsAWhip[shot.type]||
            shot.aiStyle is ProjAIStyleID.Yoyo or ProjAIStyleID.Boomerang)return false;
        var player=Main.player[shot.owner];
        if(!player.active||player.dead||player.ghost||player.heldProj==shot.whoAmI)return false;
        return DuelField.Fighting?DuelField.InReach(shot.owner,NPC.Center):shot.owner==NPC.target||NPC.playerInteraction[shot.owner];
    }
    internal bool Breakable(Projectile shot){
        if(!Readable(shot)||shot.penetrate<0||shot.netImportant||shot.width>96||shot.height>96||
            shot.aiStyle is 19 or 99 or 161||ProjectileID.Sets.Explosive[shot.type]||
            ProjectileID.Sets.MinionShot[shot.type]||ProjectileID.Sets.SentryShot[shot.type]||
            shot.DamageType.CountsAsClass(DamageClass.Summon)||shot.DamageType.CountsAsClass(DamageClass.SummonMeleeSpeed))return false;
        return !Main.player[shot.owner].channel||shot.aiStyle==1||shot.arrow||shot.CountsAsClass(DamageClass.Ranged);
    }
    private int ScanShots(in TrialRead read,Vector2 baseline,out int first,out bool canAnswer){
        first=-1;canAnswer=false;int n=0;
        incoming??=new Incoming[Main.maxProjectiles];
        float earliest=float.PositiveInfinity;
        foreach(var q in Main.ActiveProjectiles){
            if(!Readable(q))continue;
            int mult=Math.Max(1,q.extraUpdates+1);
            float life=Min(read.Look,q.timeLeft/(float)mult);
            Vector2 p=q.Center-NPC.Center,v=q.velocity*mult;
            var size=(q.Size+NPC.Size)*.5f+new Vector2(3);
            // Retain the whole reachable fan, not just shots aimed at the old
            // position. A sidestep across a parallel lane must also be tested.
            if(Abs(p.X)>size.X+(Abs(v.X)+32)*life||Abs(p.Y)>size.Y+(Abs(v.Y)+32)*life)continue;
            var line=new Incoming(p,v,size,life);
            incoming[n]=line;
            float time=line.Time(baseline);
            if(time<earliest){earliest=time;first=n;}
            if(!canAnswer&&time<read.Look&&Breakable(q))canAnswer=true;
            n++;
        }
        return n;
    }

    private bool Within(Vector2 end){
        if(DuelField.Bounded){
            var bounds=DuelField.Bounds;
            if(end!=DuelField.Clamp(end,bounds,NPC.width/2+16,NPC.height/2+16))return false;
        }
        return end.X>40&&end.Y>60&&end.X<Main.maxTilesX*16-40&&end.Y<Main.maxTilesY*16-60;
    }
    private bool Risk(Vector2 delta,int n,out float penalty){
        penalty=0;
        for(int k=0;k<n;k++){
            var t=incoming[k].Time(delta);
            if(!float.IsPositiveInfinity(t))penalty+=1+5/(t+1);
        }
        return penalty>0;
    }
    private void StepInto(Vector2 delta,int duration,bool dash,in TrialRead cfg){
        if(Sidestep&&Vector2.DistanceSquared(Route,delta)<.4f)return;
        Route=delta;Breaking=dash;StepLeft=duration;
        delayStep=cfg.Pause;
        if(dash)delayBurst=cfg.Dash;
        if(Dash)chargingSafe=true;
        NPC.netUpdate=true;
    }
    // Use the visible swing and aim from the synchronised player, never the
    // local cursor. This is a bluffable early step. A real trajectory wins.
    private void ReadWindup(Player p,in TrialRead cfg){
        if(cfg.Intent==0||delayIntent>0||Sidestep||Dash||Tick>=Warn-14&&Tick<=Warn+24)return;
        var held=p.HeldItem;
        if(p.itemAnimation<=0||held==null||held.shoot<=0||held.damage<=0||
            !(held.CountsAsClass(DamageClass.Ranged)||held.CountsAsClass(DamageClass.Magic)))return;
        Vector2 dir=p.itemRotation.ToRotationVector2()*p.direction,offset=NPC.Center-p.Center;
        if(offset.LengthSquared()>820*820||Vector2.Dot(offset,dir)<60||
            Abs(offset.X*dir.Y-offset.Y*dir.X)>NPC.width+12)return;
        Vector2 slip=new Vector2(-dir.Y,dir.X)*(Tier==3?8.25f:5.25f);
        if((Cycle&1)!=0)slip=-slip;
        for(int i=0;i<2;i++,slip=-slip){
            if(!Within(NPC.Center+slip*8))continue;
            StepInto(slip,8,false,cfg);delayIntent=cfg.Intent;return;
        }
    }
    internal void Think(Player p){
        if(!SoulWorld.Host||Clock<78||Evading||InRite||Recovering||Countering)return;
        int tier=Tier;
        if(Committed||scan>0||delayStep>0)return;
        var cfg=Tactics;
        bool committed=Tick>=Warn-14&&Tick<Warn+21;
        if((tier<2&&committed)||(tier==2&&Dash))return;
        scan=cfg.Interval;
        var baseline=Sidestep?Route:NPC.velocity;
        int n=ScanShots(cfg,baseline,out int first,out bool canAnswer);
        if(first<0){
            if(n==0)ReadWindup(p,cfg);
            return;
        }
        // First test a brake and short steps. Escalate to a burst only
        // if the entire slow fan is covered. Evaluate every simultaneous lane.
        var danger=incoming[first];
        Vector2 across=new Vector2(-danger.Speed.Y,danger.Speed.X).SafeNormalize(Vector2.UnitY);
        if((Cycle&1)!=0)across=-across;
        float best=float.PositiveInfinity;
        Vector2 choice=baseline;
        bool safe=false,burst=false,has=false;
        for(int band=0;band<=2&&!safe;band++){
            if(band==2&&(cfg.Dash==0||delayBurst>0&&!Breaking))break;
            // A master needs to see the approach before committing to a
            // powered dodge. Legendary can commit on the very last tick.
            if(band==2&&tier==2&&danger.Time(baseline)<2.25f)break;
            float speed=band==0?4.6f+tier:band==1?6+tier*2f:tier==2?17f:22f;
            for(int i=band==0?-1:0;i<cfg.Ways;i++){
                var v=i<0?Vector2.Zero:across.RotatedBy(i*(MathHelper.TwoPi/cfg.Ways))*speed;
                Vector2 end=NPC.Center+v*cfg.Step;
                if(!Within(end))continue;
                bool risk=Risk(v,n,out float penalty);
                float score=Vector2.DistanceSquared(v,baseline)*.016f+speed*.14f+
                    (Vector2.DistanceSquared(end,p.Center)<80*80?28:0)+penalty*1000;
                if(score>=best)continue;
                best=score;has=true;safe=!risk;choice=v;burst=band==2;
            }
        }
        // Counters can answer during repositioning, never replace a committed cast or a prepared draw.
        bool opportunity=!committed&&!Dash&&(!SideCut||Tick>Warn+21)&&
            (Tick<Warn-14||Tick>=Warn+21&&Tick<Span-6);
        if(opportunity&&(!Graded||refinement>=2)&&!safe&&tier>0&&canAnswer&&Cut(danger.Offset,true))return;
        // A sealed corner is still a hit. Repositioning never sets
        // dontTakeDamage, consumes the fourth plate or teleports the NPC.
        if(has)StepInto(choice,cfg.Step,burst,cfg);
    }
    private void EvasiveMotion(Player p){
        if(Committed)return;
        if(!Dash)chargingSafe=false;
        Think(p);
        if(Sidestep){NPC.velocity=Route;if(Dash)chargingSafe=true;}
        if(Reposition)NPC.damage=0;
    }
}

