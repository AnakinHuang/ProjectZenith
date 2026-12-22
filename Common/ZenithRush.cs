using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;


namespace ProjectZenith.Common;

public enum RushKind : byte { None, Solar, Rift }

// Immutable for both the player layer and the offline pose recorder.
public readonly record struct RushPose(RushKind Kind,int Side,int Tick,int End,bool Gilded,
    int Transit=0,float Span=0f,int Bonus=0,float StartHeat=0f,
    int Gate=-1,float Rise=0,float Travel=-1,float Beyond=-1,float Drop=0)
{
    public const int SolarTime=24, RiftTime=22, Crossing=7;
    public const int HeatUp=ZenithMotion.BladeTicks, HeatHold=6, CoolDown=36;
    public const int Merge=RiftTime/2, Reform=14;
    public bool Moving => Kind!=RushKind.None && Tick<End;
    public bool Visible => Kind!=RushKind.None && Tick<End+(Kind==RushKind.Solar?HeatHold+CoolDown:Reform);
    // Kinematics, the silhouette and the inlay are independent clocks.
    // On a blocked dash, the pose recovers from the fraction actually reached.
    public float Out => !Visible ? 0 : 1-ZenithMotion.Ease((Tick-End)/(Kind==RushKind.Solar?10f:Reform));
    public float Flame {
        get {
            if(Kind!=RushKind.Solar||!Visible)return 0;
            float heat=ZenithMotion.Ease((Math.Min(Tick+1,Math.Max(End,7))-1f)/HeatUp);
            return MathHelper.Lerp(StartHeat,1,heat)*(1-ZenithMotion.Ease((Tick-End-HeatHold)/(float)CoolDown));
        }
    }
    public float Blaze => Kind==RushKind.Solar ? ZenithMotion.Ease((Tick+2f)/6f)*Out : 0;
    // The guard settles before the heat wake, then the armor gradually cools.
    public float Wake => Kind==RushKind.Solar && Visible ?
        ZenithMotion.Ease((Tick+2f)/6f)*(1-ZenithMotion.Ease((Tick-End)/16f)) : 0;
    internal const int HalfSunBank=27;
    internal static int SunStep(float power) => (int)MathF.Round(18*power);
    public float Lean => Kind==RushKind.Solar ?
        ZenithMotion.Ease((Math.Min(Tick+1,End+1))/6f)*(1-ZenithMotion.Ease((Tick-End)/10f)) : 0;
    public float Fusion => Kind==RushKind.Rift ? ZenithMotion.Ease(Math.Min(Tick+1,End+1)/(float)Merge)*Out : 0;
    // Transit is the short flash at the portal. Only a committed crossing
    // starts the separate opacity clock. It cannot lengthen Moving or Fusion.
    public const int VeilHold=3, VeilTail=8, VeilMinimum=16;
    public int VeilEnd { get; private init; }
    public float Veil => Tick>=VeilEnd ? 1f : .10f+.90f*ZenithMotion.Ease(
        (Tick-Gate-VeilHold)/(float)Math.Max(1,VeilEnd-Gate-VeilHold));
    public float Silhouette => (1-Fusion)*Veil;
    public RushPose Cross(float distance,float rise=0) => Cross(distance,rise,RiftTime);
    public RushPose Cross(float distance,float rise,int protection) =>
        this with { Transit=Crossing,Span=distance,Gate=Tick,Rise=rise,
            VeilEnd=Math.Max(Tick+VeilMinimum,Math.Max(End,protection)+VeilTail) };
    // Observers use the replicated dash clock and span until they have
    // their own local sample. No world coordinates travel in this packet.
    public float TraceLength(int since=0) {
        float length=0;
        for(int i=since;i<=Math.Min(Tick,End-1);i++)length+=i==Gate?Span:SpeedAt(i);
        return length;
    }
    public RushPose Next() => Visible || Tick<VeilEnd ? this with { Tick=Tick+1, Transit=Math.Max(0,Transit-1) } : default;
    // Fixed durations, including the push-off and the braking steps. A
    // single multiplier affects both peak speed and integrated distance.
    public int WallTiles => RiftPath.Allowance(Bonus);
    public float Factor => 1f+Bonus*.01f;
    public float SpeedAt(int t) => t<0||t>=End ? 0 : Factor*(Kind==RushKind.Rift ? t switch {
        0=>4,1=>7,2=>11,3=>16,4=>21,5=>26,17=>28,18=>24,19=>18,20=>12,21=>7,_=>30
    } : t switch {0=>6,1=>10,2=>14,3=>18,4=>21,5=>23,19=>22,20=>19,21=>16,22=>12,23=>7,_=>24});
    public float Speed=>SpeedAt(Tick);
}

// Use Terraria's own second-tap event (including its 15 tick window).
// Only capture intent here. Gear and phase are resolved later in the tick.
public sealed class RushInput : ModSystem
{
    public override void Load()=>On_Player.KeyDoubleTap+=Tap;
    public override void Unload()=>On_Player.KeyDoubleTap-=Tap;
    private static void Tap(On_Player.orig_KeyDoubleTap orig,Player p,int direction)
    {
        orig(p,direction);
        if(direction is not (2 or 3) || Main.netMode==NetmodeID.Server || Main.myPlayer!=p.whoAmI ||
            Main.gameMenu || !p.active || p.dead || p.controlLeft==p.controlRight ||
            !p.TryGetModPlayer<ZenithRush>(out var dash))return;
        dash.Request(direction==2?1:-1);
    }
}

public sealed class ZenithRush : ModPlayer
{
    public static int Recovery=>Tuning.Gear.DashWait;
    public static int RiftDelay=>Tuning.Gear.RiftSeconds*60;
    public static int SolarFrames=>Tuning.Gear.SunIFrames;
    public static int RiftFrames=>Tuning.Gear.RiftIFrames;
    public static int ImpactDamage=>Tuning.Gear.Impact;
    public RushPose Pose {get;private set;}
    public int Wait {get;private set;}
    public int WallWait {get;private set;}
    private int accessory;
    public int GearBonus => Math.Max(accessory,Player.dashType>0?8:0);
    public override void ResetEffects()=>accessory=0;
    internal void Offer(int amount)=>accessory=Math.Max(accessory,amount);
    public int WallSeconds => (Player.GetModPlayer<ZenithPlayer>().RealTicks(WallWait)+59)/60;
    private byte serial;
    private int intent;
    private bool reserved,stepped,brake;
    private Vector2 before, startPoint, exitPoint;
    // Project world positions into the current camera-independent player
    // frame. Movement during reformation must not drag the entrance along.
    internal RushPose DrawPose {
        get {
            if(Pose.Kind!=RushKind.Rift||!Owner)return Pose;
            var from=Player.position-startPoint;
            var after=Player.position-(Pose.Gate<0?startPoint:exitPoint);
            if(!float.IsFinite(from.LengthSquared())||from.LengthSquared()>1280*1280)return Pose with { Travel=0,Beyond=0 };
            return Pose with { Travel=Math.Max(0,from.X*Pose.Side),Beyond=after.X*Pose.Side,Drop=after.Y };
        }
    }
    private readonly HashSet<int> struck=new();
    internal readonly MotionPrints Prints=new();
    private bool Owner=>Main.netMode!=NetmodeID.Server && Player.whoAmI==Main.myPlayer;
    private bool Equipped=>Player.active&&!Player.dead&&Player.GetModPlayer<ZenithPlayer>().Full;
    private bool Free=>!Player.CCed&&!Player.frozen&&!Player.webbed&&!Player.tongued&&!Player.stoned&&
        !Player.mount.Active&&!Player.pulley&&Player.grapCount==0&&Player.grappling[0]<0&&
        !Player.shimmering&&!Player.sleeping.isSleeping&&!Player.sitting.isSitting;
    internal void Request(int side)=>intent=side;
    private void Reset()
    {
        Unreserve();
        Wait=WallWait=intent=0;
        Pose=default;serial=0;
        stepped=brake=false;
        struck.Clear();
        Prints.Clear();
    }
    public override void PlayerDisconnect()=>Reset();
    public override void OnEnterWorld()=>Reset();
    public override void UpdateDead()=>Reset();

    private void Unreserve() {
        if(!reserved)return;
        reserved=false;
        // A longer delay or an in-flight dash belongs to someone else.
        if(Player.dashDelay is 1 or 2)Player.dashDelay=0;
    }
    private void Protect(int time) {
        if(time<=0)return;
        if(!Player.immune||Player.immuneTime<=time)Player.immuneNoBlink=true;
        Player.immune=true;
        Player.immuneTime=Math.Max(Player.immuneTime,time);
        for(int i=0;i<Player.hurtCooldowns.Length;i++)
            Player.hurtCooldowns[i]=Math.Max(Player.hurtCooldowns[i],time);
    }
    private void Begin(int side,bool rift,bool gold)
    {
        var state=Player.GetModPlayer<ZenithPlayer>();
        float heat=rift ? 0 : Math.Max(Pose.Flame,state.Sun.Heat);
        state.Sun.Interrupt();
        Pose=new(rift?RushKind.Rift:RushKind.Solar,side,0,rift?RushPose.RiftTime:RushPose.SolarTime,rift&&gold,Bonus:GearBonus,StartHeat:heat);
        startPoint=exitPoint=Player.position;
        Wait=Recovery;
        struck.Clear();
        Prints.Clear();
    }
    private void Finish()
    {
        if(!Pose.Moving)return;
        Pose=Pose with { End=Pose.Tick };
        if(Owner)Notify(2);
    }
    public override void PostUpdateMiscEffects()
    {
        Unreserve();
        stepped=brake=false;
        Pose=Pose.Next();
        int step=1+(Equipped?Player.GetModPlayer<ZenithPlayer>().BonusTick:0);
        Wait=Math.Max(0,Wait-step);
        WallWait=Math.Max(0,WallWait-step);
        int side=intent;
        intent=0;
        if(!Equipped){
            Pose=default;
            Prints.Clear();
            return;
        }
        if(!Owner)return;
        var vortex=Player.GetModPlayer<VortexPlayer>();
        if(!Free||Player.dashDelay<0) {Finish();return;}
        if(Pose.Moving && (Pose.Kind==RushKind.Rift)!=vortex.Active)Finish();
        if(side!=0 && Wait==0 && Player.dashDelay==0 && !Main.gameMenu && !Player.noItems) {
            Begin(side,vortex.Active,Player.HeldItem.type==ItemID.Zenith);
            Player.timeSinceLastDashStarted=0;
            Player.GetModPlayer<ZenithPlayer>().obstacleJump.Reset();
            Protect(vortex.Active?RiftFrames:SolarFrames);
            serial++;
            Notify(0);
        }
        // Do not prime a separate accessory's tap timer on the first
        // edge. Calamity freezes that timer while dashDelay is positive,
        // so otherwise even a single later press could launch a second dash.
        bool tap=Player.controlLeft!=Player.controlRight &&
            (Player.controlRight?Player.releaseRight:Player.releaseLeft);
        if((Wait>0 || tap&&!Player.noItems) && Player.dashDelay==0) {
            // Both vanilla and Calamity inspect this field before horizontal
            // movement. Reserve the shared tap only until that pass finishes.
            Player.dashTime=0;
            Player.dashDelay=2;
            reserved=true;
        }
    }

    public override void PreUpdateMovement()
    {
        if(!Owner)return;
        Unreserve();
        var a=Pose;
        // Surrender control to walking/flight on release without leaving
        // a long tail of forced horizontal speed. Preserve external impulses.
        if(a.Visible && a.Tick==a.End && !Player.controlLeft&&!Player.controlRight &&
            Player.velocity.X*a.Side>0 && Math.Abs(Player.velocity.X)<=11.01f &&
            !Player.mount.Active && !Player.CCed && Player.grapCount==0)
            Player.velocity.X=0;
        if(!a.Moving||!Equipped)return;
        if(!Free||Player.dashDelay<0){Finish();return;}
        bool rift=a.Kind==RushKind.Rift;
        if(rift!=Player.GetModPlayer<VortexPlayer>().Active){Finish();return;}
        if(Player.itemAnimation==0&&!Player.channel)Player.ChangeDir(a.Side);
        bool pass=rift && WallWait==0;
        // Levelling starts on the first active frame, even before the
        // hilt forms. Waiting at a wall must not drift down into its base.
        if(rift)Player.velocity.Y=0;
        var plan=RiftPath.Scan(Player,a.Side,a.Speed,pass,a.WallTiles);
        before=Player.position;
        stepped=true;
        Player.velocity.X=plan.Travel*a.Side;
        if(!plan.Blocked)return;
        // Keep a point-blank dash at the entrance while the spirit folds
        // in. Recheck the actual wall every tick, including the commit tick.
        if(rift && a.Tick<RushPose.Merge-2 && pass)return;
        if(!plan.Crosses) {brake=true;return;}
        float distance=Math.Abs(plan.Exit.X-before.X);
        Player.position=plan.Exit;
        Player.velocity=Vector2.Zero;
        Player.gfxOffY=0;
        WallWait=RiftDelay;
        exitPoint=plan.Exit;
        Pose=a.Cross(distance,before.Y-plan.Exit.Y,RiftFrames);
        Prints.Clear();
        Notify(1);
        if(Main.netMode==NetmodeID.MultiplayerClient)
            NetMessage.SendData(MessageID.PlayerControls,number:Player.whoAmI);
    }

    // Native dash hit pipeline. One contact per health pool and no impact
    // projectiles to feed mirror fire, echoes, whip tags or wing charge.
    // Sample the movement segment, including a committed wall crossing. The
    // shape lives in the same sole-anchored model space as the player layer.
    public static bool Touches(RushPose pose,Vector2 from,Vector2 to,int gravity,Rectangle target,
        float high=67f)
    {
        Vector2 delta=to-from;
        if (!pose.Moving || !float.IsFinite(delta.LengthSquared()) || delta.LengthSquared()>1024*1024) return false;
        bool blade=pose.Kind==RushKind.Rift;
        float size=CelestialRig.SwordExtent(pose.Fusion);
        float hilt=-CelestialRig.Pommel*(1-size);
        float low=CelestialRig.LeadingBottom;
        float nose=CelestialRig.LeadingNose(pose.Tick);
        Vector2 half=target.Size()*(.5f/Regalia.Size);
        int steps=Math.Max(1,(int)Math.Ceiling(delta.Length()/5));
        for(int i=0;i<=steps;i++) {
            var p=Regalia.Local(target.TopLeft()+target.Size()*.5f-Vector2.Lerp(from,to,i/(float)steps),gravity);
            float x=p.X*pose.Side,y=p.Y*gravity;
            float left=x-half.X,right=x+half.X;
            if(blade) {
                // Diagonal 56px cell projected onto the blade axis. The four
                // spans cover the point, edge, flared guard and thin handle.
                float scale=size*CelestialRig.RiftSize;
                float near=(left-hilt)/scale,far=(right-hilt)/scale;
                float side=(MathF.Abs(y)-half.Y)/scale;
                if (near<=38.8f && far>=36 && side<=3.5f ||
                    near<=36 && far>=0 && side<=6.2f ||
                    near<=0 && far>=-23 && side<=10.8f ||
                    near<=-23 && far>=-36 && side<=3.7f) return true;
                continue;
            }
            float u=Math.Max(0,MathF.Abs(y-(low-high)*.5f)-half.Y)/((low+high)*.5f);
            if (u>1 || right < -14) continue;
            float edge=nose*MathF.Sqrt(1-u*u)-22*u*u*u;
            if (left<=Math.Max(0,edge)+1.5f) return true;
        }
        return false;
    }
    public static int ImpactAmount(int solar,bool blade) => blade ? Math.Max(1,solar/4) : solar;
    private void Impact()
    {
        Vector2 distance=Player.position-before;
        bool blade=Pose.Kind==RushKind.Rift;
        if (blade && distance.X*Pose.Side<=.01f) return;
        if ((MathF.Abs(distance.X)>48 || MathF.Abs(distance.Y)>64) && !(blade && Pose.Tick==Pose.Gate)) return;
        var z=Player.GetModPlayer<ZenithPlayer>();
        float high=CelestialRig.LeadingHeight(z.Motion.Follow.Y+1.25f*MathF.Sin(Main.GlobalTimeWrappedHourly*3),z.Carrier);
        var from=before+Player.Size*.5f;
        foreach(var npc in Main.ActiveNPCs){
            if(npc.friendly || npc.townNPC || npc.dontTakeDamage || npc.immortal || npc.CountsAsACritter ||
                !npc.CanBeChasedBy(Player) || !Touches(Pose,from,Player.Center,(int)Player.gravDir,npc.Hitbox,high) ||
                !Player.CanNPCBeHitByPlayerOrPlayerProjectile(npc,null) || !(blade && Pose.Gate==Pose.Tick) && !Player.CanHit(npc))continue;
            if(!struck.Add(npc.realLife>=0?npc.realLife:npc.whoAmI))continue;
            var melee=DamageClass.Melee;
            int damage=ImpactAmount((int)Player.GetTotalDamage(melee).ApplyTo(ImpactDamage),blade);
            float kb=Player.GetTotalKnockback(melee).ApplyTo(blade ? 3 : 12);
            Player.ApplyDamageToNPC(npc,damage,kb,Pose.Side,Main.rand.Next(100)<Player.GetTotalCritChance(melee),melee);
        }
    }

    public override void PostUpdate()
    {
        if(!Owner)return;
        if(stepped && Pose.Moving && Equipped) {
            Impact();
            if(brake){Player.velocity.X=0;Finish();}
        }
        // The equipment icon is refreshed with the other three-piece
        // statuses. Its lifetime never starts, ends or extends WallWait.
    }

    // Span is encoded in pairs of pixels so a boosted jump fits one byte.
    // 10 transmits a visual cue, never coordinates, velocity, invulnerability,
    // damage or world edits. PlayerControls remains the movement authority.
    private void Notify(byte action,int except=-1)
    {
        if(Main.netMode==NetmodeID.SinglePlayer)return;
        var m=Mod.GetPacket();
        m.Write((byte)10);m.Write((byte)Player.whoAmI);m.Write(serial);m.Write(action);
        m.Write((sbyte)Pose.Side);m.Write((byte)(Pose.Kind==RushKind.Solar?0:Pose.Gilded?2:1));
        m.Write((byte)(action==1?Math.Clamp((int)MathF.Round(Pose.Span*.5f),1,255):0));
        m.Send(-1,except);
    }
    internal static void Receive(BinaryReader reader,int sender)
    {
        int owner=reader.ReadByte();byte id=reader.ReadByte(),action=reader.ReadByte();
        int side=reader.ReadSByte(),mode=reader.ReadByte(),span=reader.ReadByte();
        bool host=Main.netMode==NetmodeID.Server;
        if(Main.netMode==NetmodeID.SinglePlayer || owner>=Main.maxPlayers || owner==Main.myPlayer ||
            (host?sender!=owner:sender<Main.maxPlayers) || side is not (1 or -1)||mode>2||action>2||
            (action==1 ? span<8||span>248||mode==0 : span!=0))return;
        var actor=Main.player[owner].GetModPlayer<ZenithRush>();
        if(!actor.Equipped)return;
        if(action==0) {
            if(actor.Wait>8 || host && (Main.player[owner].GetModPlayer<VortexPlayer>().Active!=(mode>0)))return;
            actor.Begin(side,mode>0,mode==2);
            actor.serial=id;
        } else {
            if(id!=actor.serial||!actor.Pose.Moving||actor.Pose.Side!=side||
                mode!=(actor.Pose.Kind==RushKind.Solar?0:actor.Pose.Gilded?2:1))return;
            if(action==1){
                if(actor.Pose.Kind!=RushKind.Rift||actor.WallWait>0)return;
                actor.Pose=actor.Pose.Cross(span*2f,0,RiftFrames);
                actor.WallWait=RiftDelay;
                actor.Prints.Clear();
            }else actor.Finish();
        }
        if(host)actor.Notify(action,owner);
    }
}
