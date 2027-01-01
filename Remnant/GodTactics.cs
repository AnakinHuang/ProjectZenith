using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using static System.MathF;
namespace ProjectZenith.Common;

public sealed partial class ZenithGod {
    internal static int Interval(int tier,int mode)=>360+24*(3-tier)+12*Math.Max(0,3-mode);
    internal static int EchoCount(int phase)=>phase<2?2:3;
    private Vector2 wellHub;
    private void Enter(GodMove next,Player p,bool periodic=false){
        NPC.ai[0]=(float)next;NPC.ai[1]=0;NPC.netUpdate=true;
        NPC.damage=0;NPC.velocity=Vector2.Zero;
        NPC.direction=NPC.spriteDirection=p.Center.X<NPC.Center.X?-1:1;
        NPC.dontTakeDamage=Sheltered||next is GodMove.Veil or GodMove.Prism;
        BeginSeries(next);
        if(next!=GodMove.Approach)counterSeen=0;
        if(next==GodMove.Collapse){
            wellHub=DuelField.Bounded?Hub:DuelField.Clamp(p.Center,Limits,1392,960);
            fastWells=Tier==3&&Phase==2&&firstWells;
            firstWells=false;
        }
        if(next==GodMove.Veil){
            veil=periodic?VeilKind.Periodic:VeilKind.Gate;
            veilEnd=Clock+VeilLength;
            if(!burstQueued)ResetBurst();
            Mod.Logger.Debug($"[PZ veil] {veil} battle={Battle} tick={Clock} phase={Phase} mirror={burstQueued} duration={VeilLength} cooldown={burstLock}");
            cooldownVeil=1320-Tier*100-Math.Max(0,Mode-1)*60;
            // Bind after cleanup, on the new phase. Do not stack durations.
            if(burstQueued)Split(p);
        }
        if(Blade){
            slotsSinceBlade=0;answered=next==GodMove.Counter;
            bladeWait=Math.Max(Interval(Tier,Mode),WaveAt+66+14+48);
            if(next!=GodMove.Counter){repeat=next==previous?repeat+1:1;previous=next;}
            Spawn(GodShot.Edge,NPC.Center,Vector2.Zero,p.whoAmI);
        }else if(Rift){
            LockRift(p);
        }else if(next==GodMove.Pursuit){
            // Never warp on a whip follow-up. The telegraph commits to one point and stays fixed.
            Direction=(p.Center-NPC.Center).SafeNormalize(Vector2.UnitX*Face);
            NPC.direction=NPC.spriteDirection=Direction.X<0?-1:1;
        }else if(next==GodMove.Blink){
            BlinkFrom=NPC.Center;
            int behind=p.direction==0?Face:p.direction;
            var place=Trim(p.Center-new Vector2(behind*414,70),92);
            // A corner cannot shorten the line into an immediate contact hit.
            if(place.Distance(p.Center)<270)place=Trim(p.Center+new Vector2(behind*385,-120),92);
            NPC.Center=place;Direction=(Intercept(p,11,144)-place).SafeNormalize(Vector2.UnitX);
            NPC.direction=NPC.spriteDirection=Direction.X<0?-1:1;
        }else if(next==GodMove.Serpent){
            Spawn(GodShot.Dragon,NPC.Center-Vector2.UnitY*60,(p.Center-NPC.Center).SafeNormalize(Vector2.UnitX)*6,p.whoAmI);
        }else if(next==GodMove.Prism){
            AxisOrigin=DuelField.Bounded?Hub:NPC.Center;
            if(p.Distance(AxisOrigin)<210)AxisOrigin=Trim(AxisOrigin+new Vector2(p.Center.X<AxisOrigin.X?260:-260,-86),120);
            Direction=Vector2.UnitX;Dodge=false;Plates=Flash=Evade=0;protection=default;
        }
    }
    private void Transition(Player p){
        NPC.life=Threshold;NPC.ai[2]++;Evade=Flash=cycle=0;veilEnd=resumeTick=0;
        queuedTarget=-1;veil=VeilKind.None;slotsSinceBlade=1;actions=0;ClearShots(Phase<3);
        firstWells=Phase==2;followVeil=false;pattern=-1;fastWells=false;
        ResetSample();
        if(Phase==3)ResetBurst();
        Enter(Phase==3?GodMove.Prism:GodMove.Veil,p);
    }
    private void Float(Vector2 dest,float speed){
        Vector2 delta=dest-NPC.Center;
        NPC.velocity=Vector2.Lerp(NPC.velocity,delta.SafeNormalize(Vector2.Zero)*Math.Min(speed,delta.Length()*.145f),.16f);
    }
    private void Circle(Player p){
        Vector2 delta=NPC.Center-p.Center;float dist=delta.Length();
        int side=delta.X<0?-1:1;
        Vector2 goal=Trim(p.Center+new Vector2(side*372,-104+Sin(Clock*.035f)*90),95);
        if(goal.Distance(p.Center)<250)goal=Trim(p.Center+new Vector2(-side*360,-120),95);
        if(dist<224){
            var escape=Trim(NPC.Center+delta.SafeNormalize(new Vector2(side,-1))*280,84);
            if(escape.Distance(p.Center)<dist+72)escape=Trim(NPC.Center+new Vector2(0,delta.Y<0?-340:340),84);
            goal=escape;
        }
        float speed=(dist<224?23+Tier:13+Tier)*Anger;
        // Ease the real body back into its orbit without crossing the
        // off-hand blade on the release frame. Never suppress close evasion.
        if(MirrorVeil&&dist>=224)speed=MathHelper.SmoothStep(2.5f,speed,Math.Clamp((VeilAge-31)/28f,0,1));
        Float(goal,speed);
        NPC.direction=NPC.spriteDirection=-side;
    }
    // Only the mirror itself spends the cooldown. Count actual life lost,
    // including a capped hit, and reconcile packets that bypass HitEffect.
    private int sampledLife=-1,reported;
    private void ResetSample(){sampledLife=NPC.life;reported=0;}
    private void MeasureHit(int damage,int direction){
        if(damage<=0||burstLock!=0||burstQueued)return;
        int actual=damage-Math.Min(damage,Math.Max(0,Threshold-NPC.life));
        reported+=Math.Min(NPC.lifeMax-reported,actual);
        RecordBurst(actual);
        if(burstQueued)MarkSource(direction);
    }
    private void ReconcileHits(){
        if(sampledLife>0&&!Phased&&!Terminal&&!NPC.immortal&&NPC.life>0&&NPC.life>=Threshold){
            int missed=sampledLife-NPC.life-reported;
            if(missed>0)MeasureHit(missed,0);
        }
        ResetSample();
    }
    private const int BurstWindow=120;
    private int[] pressureHits;
    private int lastTick,burstSum,burstLock,counterSeen;
    private bool burstQueued;
    internal int BurstThreshold=>(int)Math.Max(1,((long)SupportHP*(80-5*Tier)+999)/1000);
    private void ResetBurst(){
        pressureHits=null;burstSum=0;lastTick=Clock;burstQueued=false;
        ResetSample();sourceTick=-1;escape=Vector2.Zero;
    }
    private void RecordBurst(int actual){
        if(actual<=0||burstLock>0||burstQueued||Phased||Terminal)return;
        pressureHits??=new int[BurstWindow];
        int gap=Clock-lastTick;
        if(gap>=BurstWindow||gap<0){Array.Clear(pressureHits);burstSum=0;}
        else for(int t=lastTick+1;t<=Clock;t++){
            int k=t%BurstWindow;
            burstSum-=pressureHits[k];pressureHits[k]=0;
        }
        lastTick=Clock;
        actual=Math.Min(BurstThreshold,actual);
        burstSum+=actual;
        pressureHits[Clock%BurstWindow]+=actual;
        if(burstSum>=BurstThreshold){
            burstQueued=true;
            Mod.Logger.Debug($"[PZ veil] charged battle={Battle} tick={Clock} phase={Phase} move={Move} damage={burstSum}/{BurstThreshold}");
        }
    }
    private int ApproachTicks=>Furious ? 34-4*Tier : (Phase==0?64:55)-Tier*5;
    private void ReadApproach(Player p){
        if(burstQueued&&!Terminal&&!Phased&&!BlinkNext){
            Split(p);
            if(Retreating)return;
        }
        int left=ApproachTicks-Time;
        if(Phase>=2&&!answered&&left<18&&bladeWait<=Math.Max(0,left)){
            if(counterSeen>0)counterSeen--;
            if(Incoming())counterSeen=10;
        }
        if(left<=0)Choose(p);
    }
    private bool firstWells=true,fastWells,followVeil;
    private int pattern=-1;
    private bool BlinkNext=>Phase==2&&pattern>=0&&cycle%5==(pattern==0?4:3);
    internal bool ShortWell=>Move==GodMove.Collapse&&fastWells;

    // Each block includes a well, a real reaction opportunity, the dragon and
    // a paired volley/blink. Shuffle the last three moves without losing a pair.
    private GodMove FallingStar(int slot,Player p){
        if(slot==0){
            pattern=pattern<0?Main.rand.Next(2):1-pattern;
            return GodMove.Collapse;
        }
        if(slot==1){
            if(bladeWait<=0&&slotsSinceBlade>0){
                if(!answered&&(counterSeen>0||Incoming()))return GodMove.Counter;
                return HeavyCut(p);
            }
            return GodMove.Vortex;
        }
        if(slot==(pattern==0?2:4))return GodMove.Serpent;
        return slot==(pattern==0?3:2)?GodMove.Vortex:GodMove.Blink;
    }
    // Prefer the two arcs that cover a steady escape route. Keep a
    // quarter chance of the other cut and never repeat the same cut thrice.
    internal static int AxisBias(Vector2 route){
        float r=route.LengthSquared();
        if(r<128*128)return 0;
        float aligned=MathF.Abs(route.X*route.X-route.Y*route.Y)/r;
        return aligned>.82f?1:aligned<.52f?-1:0;
    }
    private GodMove HeavyCut(Player p){
        var route=Intercept(p,18,200)-NPC.Center;
        int bias=hunt==null?0:AxisBias(route);
        bool plus=repeat>=2?previous!=GodMove.Plus:Main.rand.Next(4)<2+bias;
        return plus?GodMove.Plus:GodMove.Fork;
    }
    private void Choose(Player p){
        // A closed window never replaces a star, dragon or well. Repeats are gated by actions, not only by the timer.
        if(Phase is 1 or 2&&cooldownVeil<=0&&actions>=3&&!BlinkNext&&!burstQueued&&
           !Sheltered&&burstLock<=900-VeilLength-120){
            actions=0;Enter(GodMove.Veil,p,periodic:true);return;
        }
        // A periodic veil may lead into a heavy cut, never the phase
        // transition veil. Preserve the pending well and every committed pair.
        bool fromVeil=followVeil;followVeil=false;
        if(Phase==2&&cycle%5>=2&&!BlinkNext&&bladeWait<=0&&slotsSinceBlade>0){
            bool counter=!answered&&(counterSeen>0||Incoming());
            // On alternating rotations the dragon precedes the pair.
            // Keep a proactive cut here even against a non-projectile build.
            if(counter||fromVeil||pattern==0&&cycle%5==3){
                // Insert one response and resume the pending attack. A cut
                // resets slotsSinceBlade, so the same slot cannot loop.
                actions++;Enter(counter?GodMove.Counter:HeavyCut(p),p);return;
            }
        }
        int step=cycle++;actions++;
        int slot=step%5;
        if(Phase==3)slot=step%4;
        GodMove pick;
        if(Phase==2)pick=FallingStar(slot,p);
        else if(Phase==1&&slot==0)pick=GodMove.Vortex;
        else if(Phase>=1&&slot==2)pick=GodMove.Serpent;
        else if(Phase==1&&slot==4)pick=GodMove.Blink;
        // Keep a second window after the dragon, especially before the long well sequence.
        // Reserve one rotation in three in phase II for repositioning.
        else if(bladeWait<=0&&slotsSinceBlade>=(Phase==0||Furious||slot==3&&step/5%3!=2?1:2)){
            if(Phase>=2&&!answered&&(counterSeen>0||Incoming()))pick=GodMove.Counter;
            else pick=HeavyCut(p);
        }else pick=Phase>0&&slot==1?GodMove.Vortex:GodMove.Blink;
        if(pick is not (GodMove.Plus or GodMove.Fork or GodMove.Counter))slotsSinceBlade++;
        Enter(pick,p);
    }
    private bool Incoming(){
        foreach(var q in Main.ActiveProjectiles){
            if(!BladeContact.Candidate(q)||!DuelField.InReach(q.owner,NPC.Center)||BladeContact.Controller(q))continue;
            Vector2 d=q.Center-NPC.Center,v=q.velocity*(1+q.extraUpdates);
            if(d.LengthSquared()>900*900||Vector2.Dot(d,v)>=0)continue;
            if((d+v*Math.Clamp(-Vector2.Dot(d,v)/Math.Max(1,v.LengthSquared()),0,28)).LengthSquared()<124*124)return true;
        }
        return false;
    }
    private void Spread(Player p,int n){
        var aim=(Intercept(p,12,160)-NPC.Center).SafeNormalize(Vector2.UnitX*Face);
        for(int k=-n;k<=n;k++)Spawn(GodShot.Star,NPC.Center+aim*52,aim.RotatedBy(k*.245f)*(10+Tier+.6f*Phase)*Anger,p.whoAmI);
    }
    // Two pairs frame the rain at tick 70. Even rows leave the centre
    // open. No steering once fired, so a visible lane stays a lane.
    internal static (int count,float step) VortexRow(int time,int phase){
        if(time is not (28 or 52 or 88 or 112))return (0,0);
        int count=(phase>=2?11:9)-(time is 52 or 112?1:0);
        return(count,MathHelper.ToRadians(phase>=2?150:120)/(count-1));
    }
    private void Volley(Player p){
        var (count,step)=VortexRow(Time,Phase);
        if(count==0)return;
        var aim=(Intercept(p,12,160)-NPC.Center).SafeNormalize(Vector2.UnitX*Face);
        float speed=(10+Tier+.6f*Phase)*Anger;
        for(int j=0;j<count;j++){
            var ray=aim.RotatedBy((j-(count-1)*.5f)*step);
            Spawn(GodShot.Star,NPC.Center+ray*72,ray*speed,p.whoAmI);
        }
    }
    private OrbitDeck orbit;
    private bool[] fractalLead;
    private int rainNumber,blinkNumber;

    // VII's outer lanes fall first. Shift the entire comb at side walls,
    // rather than piling several swords on top of the boundary lane.
    private void Rain(Player p){
        int n=Tier>=2||Phase>=2?8:6;
        int pivot=n/2-(rainNumber++&1);
        float x=Math.Clamp(Intercept(p,18,192).X-104*pivot,Limits.Left+24,Limits.Right-24-104*(n-1));
        float speed=(12+Tier*.9f+Phase*.65f)*Anger;
        for(int i=0;i<n;i++){
            var at=new Vector2(x+i*104,Math.Max(Limits.Top+24,p.Center.Y-320-(i%2)*24));
            int delay=26+Math.Min(i,n-i-1)*10;
            Spawn(GodShot.Sword,at,Vector2.UnitY*speed,p.whoAmI,delay);
        }
    }
    private void Fan(Player p){
        int n=Phase==0?(Tier==0?1:2):(Tier>=2?3:2);
        var u=(Intercept(p,14,176)-NPC.Center).SafeNormalize(Vector2.UnitX*Face);
        for(int i=-n;i<=n;i++){
            var d=u.RotatedBy(i*(n==3?.26:.31));
            Spawn(GodShot.Sword,Trim(NPC.Center+d*66,18),d*((10+Tier+.55f*Phase)*Anger),p.whoAmI,20-Tier,fan:true);
        }
    }
    internal static Vector2 Site(Vector2 hub,int n)=>hub+(n switch{
        0=>new Vector2(-52,-13),1=>new Vector2(52,-13),_=>new Vector2(0,20)})*16;
    internal static bool SafeSite(Rectangle field,Vector2 center)=>
        center.X-field.Left>=560&&field.Right-center.X>=560&&center.Y-field.Top>=560&&field.Bottom-center.Y>=640;
    private void PlaceWell(int index){
        var center=Site(DuelField.Bounded?Hub:wellHub,index);
        if(!SafeSite(Limits,center))return;
        int count=0;
        foreach(var q in Main.ActiveProjectiles)
            if(q.ModProjectile is GodStrike g&&g.Belongs(this)&&g.Style==GodShot.Well&&++count>=3)return;
        Spawn(GodShot.Well,center,Vector2.Zero,NPC.target);
    }
    public override void AI(){
        protection.BeforeAI(NPC);
        if(Rush&&Curtain){
            NPC.life=1;NPC.velocity=Vector2.Zero;NPC.damage=0;NPC.dontTakeDamage=true;NPC.timeLeft=600;
            return;
        }
        if(!Live){
            if(SoulWorld.Host){NPC.active=false;NPC.netUpdate=true;}
            return;
        }
        bool host=SoulWorld.Host;
        int id=host?SelectOpponent():NPC.target;
        if((uint)id>=Main.maxPlayers||!DuelField.Member(id)){if(host)Conclude(false);return;}
        Player p=Main.player[id];
        if(host){
            fallen=null;
            if(entrants==null||!entrants.TryGetValue(id,out string key)||key!=p.name){Conclude(false,true);return;}
        }
        if(!DuelField.Bounded&&!DuelField.InReach(id,NPC.Center)){
            if(host&&++leash>300){Conclude(false,true);return;}
            NPC.velocity=Vector2.Zero;NPC.damage=0;
            // Continue a committed attack on both peers. Leash
            // controls withdrawal, never the speed of a visible attack.
            if(!Blade&&Move!=GodMove.Prism&&!Retreating&&!Rushing)return;
        }else if(host)leash=0;
        if(Move==GodMove.Arrival){
            NPC.velocity=Vector2.Zero;NPC.damage=0;NPC.dontTakeDamage=true;
            if(host&&SoulWorld.Awakening<=0){ResetSample();Enter(GodMove.Approach,p);}
            return;
        }
        NPC.ai[3]++;NPC.damage=0;
        if(veilEnd!=0&&!Sheltered){
            veilEnd=0;veil=VeilKind.None;
            if(Move!=GodMove.Veil&&!Terminal&&Evade==0)NPC.dontTakeDamage=false;
            if(host)NPC.netUpdate=true;
        }
        if(host)ReconcileHits();
        if(host&&Phase<3&&NPC.life<=Threshold&&Move!=GodMove.Veil){Transition(p);return;}
        if(cooldownVeil>0)cooldownVeil--;
        if(burstLock>0)burstLock--;
        if(Flash>0)Flash--;if(bladeWait>0)bladeWait--;
        if(host&&Clock%20==0)NPC.netUpdate=true;
        if(Evade>0){
            NPC.velocity*=.92f;
            NPC.dontTakeDamage=--Evade>0;
            if(host&&Evade==0)NPC.netUpdate=true;
            return;
        }
        // Freeze just the local attack clock for mobile casts. The world,
        // hazards and other cooldowns keep ticking. Never skip a locked tell,
        // a whip pull or a volley/blink pair by taking a new scheduler slot.
        if(host&&burstQueued&&!Terminal&&!Phased&&
            (Move is GodMove.Vortex or GodMove.Collapse||
             Move==GodMove.Serpent&&queuedTarget<0&&(Time<80||Time>=136))){
            Split(p);
            if(Retreating)return;
        }
        NPC.ai[1]++;
        if(host&&!Phased&&!Terminal&&Phase<3){
            if(dodgeWait>0&&--dodgeWait==0){Dodge=true;NPC.netUpdate=true;}
            if(Plates<4&&++recharge>=GuardDelay(false)){Plates++;recharge=0;NPC.netUpdate=true;}
        }
        switch(Move){
            case GodMove.Approach:
                Circle(p);
                if(host)ReadApproach(p);
                break;
            case GodMove.Pursuit:
            case GodMove.Blink:
                AdvanceCharge(p,host);
                break;
            case GodMove.Plus:case GodMove.Fork:case GodMove.Counter:
                if(host&&Time>=WaveAt+80)Enter(GodMove.Approach,p);
                break;
            case GodMove.Veil:
                if(host&&burstQueued&&veil==VeilKind.Gate&&Time<=StepTicks)Split(p);
                if(MirrorVeil){Retreat();break;}
                // A phase gate gets one short shift. A periodic veil hands
                // back to the scheduler immediately. Both stay invulnerable.
                Circle(p);
                if(host&&(veil==VeilKind.Periodic||Time>=StepTicks)){
                    followVeil=Phase==2&&veil==VeilKind.Periodic;
                    Enter(GodMove.Approach,p);
                }
                break;
            case GodMove.Vortex:
                Circle(p);
                if(host)Volley(p);
                if(host&&Time==70)Rain(p);
                if(host&&Time>=(Furious?142:185))Enter(GodMove.Approach,p);
                break;
            case GodMove.Serpent:
                Circle(p);
                if(host&&Time==85)Spawn(GodShot.Lash,NPC.Center,(Intercept(p,9,112)-NPC.Center).SafeNormalize(Vector2.UnitX),id);
                if(host&&Time>=165&&queuedTarget>=0){
                    var mark=Main.player[queuedTarget];queuedTarget=-1;
                    if(mark.active&&!mark.dead&&!mark.ghost&&DuelField.Member(mark.whoAmI)&&
                       mark.Distance(NPC.Center)<785){
                        NPC.target=mark.whoAmI;Enter(GodMove.Pursuit,mark);break;
                    }
                }
                if(host&&Time>=206){queuedTarget=-1;Enter(GodMove.Approach,p);}
                break;
            case GodMove.Collapse:
                Circle(p);
                if(host&&Time is 1 or 31 or 61)PlaceWell((Time-1)/30);
                if(host&&Time==78){if(Phase==2)Rain(p);else Spread(p,2);}
                if(host&&Time==139)Fan(p);
                // Three wells staggered by 30 ticks. Keep the previous recovery after the final burst.
                if(host&&Time>=GodStrike.Fuse(fastWells)+105)Enter(GodMove.Approach,p);
                break;
            case GodMove.Prism:
                NPC.dontTakeDamage=true;
                if(Time<46){
                    NPC.velocity=Vector2.Zero;
                    NPC.Center=Vector2.Lerp(NPC.Center,AxisOrigin,1f/(46-Time));
                    if(Time==45){
                        Direction=(p.Center-AxisOrigin).SafeNormalize(Vector2.UnitX).RotatedBy(-Pi8);
                        if(host){Spawn(GodShot.Rays,AxisOrigin,Vector2.Zero,id);NPC.netUpdate=true;}
                    }
                }
                if(Time<Gather+Lap)PrismGuard.Update(this);
                if(host&&Time>=Gather+Lap){
                    // One server-side transition, including in Boss Rush. No
                    // per-tick clamp: the player owns all 60 recovery ticks.
                    int amount=FinalRecovery(NPC.lifeMax)-NPC.life;
                    if(amount>0){
                        NPC.life+=amount;
                        // Local combat text on clients, broadcast on an active server.
                        if(!Main.dedServ||Main.netMode==NetmodeID.Server)NPC.HealEffect(amount,true);
                    }
                    Enter(GodMove.Spent,p);
                    ResetBurst();
                }
                break;
            case GodMove.Spent:
                NPC.dontTakeDamage=false;NPC.velocity=Vector2.Zero;
                if(host&&Time>=60){
                    // Recovery hits must never seed a retaliation on the first free tick.
                    ResetBurst();cycle=0;slotsSinceBlade=1;Enter(GodMove.Approach,p);
                }
                break;
        }
        if(DuelField.Bounded)DuelField.ConfineBoss(NPC);
        else NPC.Center=Trim(NPC.Center,60);
    }
    internal static int FinalRecovery(int max)=>Math.Max(1,(int)((max*35L+50)/100));
    internal const float Pi8=MathHelper.Pi/8;
    internal Vector2 Axis(int k)=>Direction.RotatedBy(MathHelper.PiOver4*k+
        MathHelper.TwoPi*Math.Clamp((Time-Gather)/(float)Lap,0,1));
    private void ClearShots(bool preserveEcho=false){
        foreach(var q in Main.ActiveProjectiles)if(q.ModProjectile is GodStrike g&&g.Belongs(this)&&
            (!preserveEcho||g.Style!=GodShot.Echo))q.Kill();
    }
    private bool Spawn(GodShot style,Vector2 at,Vector2 v,int target,int windup=0,bool fan=false,int mirror=0){
        if(!SoulWorld.Host||!Live)return false;
        int hit=Power(style,mirror!=0);
        int id=Projectile.NewProjectile(NPC.GetSource_FromAI(),at,v,ModContent.ProjectileType<GodStrike>(),
            (hit+1)/2,0,Main.myPlayer,NPC.whoAmI,(int)style,target);
        if(id>=Main.maxProjectiles||Main.projectile[id].ModProjectile is not GodStrike g)return false;
        g.MirrorFace=(sbyte)mirror;
        g.Bind(this);
        if(style==GodShot.Dragon)CrownWyrm.Attach(this,g);
        if(style==GodShot.Sword){
            g.Weapon=(orbit??=new()).Peek();
            orbit.Advance();
            g.Age=-windup;g.FanBlade=fan;
        }
        if(style==GodShot.Echo){
            // Each target keeps their own sequence across pairs and triples.
            fractalLead??=new bool[Main.maxPlayers];
            g.Weapon=(byte)(fractalLead[target]?OrbitDeck.Fractal:OrbitDeck.Zenith);
            if((g.Count&1)!=0)fractalLead[target]=!fractalLead[target];
        }
        return true;
    }
    internal int Power(GodShot shot,bool mirror=false)=>shot==GodShot.Rays?TrialScale.Lethal(8,Tier,Mode,0,Touch):
        shot==GodShot.Well?TrialScale.CollapseDamage(8,Tier,Mode,0):
        shot==GodShot.Dragon?Impact:
        shot==GodShot.Trace?Math.Max(1,(int)Round(Impact*.20f)):
        (int)Round(Anger*Touch*(shot switch{
            GodShot.Edge=>mirror||Move==GodMove.Counter?.52f:.80f,GodShot.Star=>.64f,
            GodShot.Sword=>FullSword?.64f:.60f,
            GodShot.Lash=>.78f,GodShot.Echo=>.30f,
            _=>1f}));
}