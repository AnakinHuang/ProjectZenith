using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using static System.MathF;
namespace ProjectZenith.Common;

internal readonly record struct LitEdge(Vector2 A,Vector2 B,float Width,int Tint=0){
    internal bool Hit(Rectangle box){
        float d=0;
        return Collision.CheckAABBvLineCollision(box.TopLeft(),box.Size(),A,B,Width,ref d);
    }
    internal bool Intercepts(Projectile q){
        Vector2 v=q.velocity*(q.extraUpdates+1),a=q.Center,b=a+v;
        var bounds=new Vector2(q.width,q.height)*.5f+new Vector2(Width*.5f);
        if(Vector2.Max(a,b).X+bounds.X<Min(A.X,B.X)||Vector2.Min(a,b).X-bounds.X>Max(A.X,B.X)||
           Max(a.Y,b.Y)+bounds.Y<Min(A.Y,B.Y)||Min(a.Y,b.Y)-bounds.Y>Max(A.Y,B.Y))return false;
        if(Hit(q.Hitbox))return true;
        // Swept rectangle against a finite segment, including outbound high-update shots.
        Vector2 dir=B-A;
        float lo=0,hi=1;
        if(!TrialImpact.Slab(A.X-a.X,dir.X,bounds.X+Abs(v.X),ref lo,ref hi)||
           !TrialImpact.Slab(A.Y-a.Y,dir.Y,bounds.Y+Abs(v.Y),ref lo,ref hi))return false;
        bool Separates(Vector2 normal,Vector2 u,Vector2 w){
            float c=Vector2.Dot(u-w,normal);
            return Abs(c)>Abs(normal.X)*bounds.X+Abs(normal.Y)*bounds.Y+
                .5f*(Abs(Vector2.Dot(dir,normal))+Abs(Vector2.Dot(v,normal)));
        }
        var center=(A+B)*.5f;var other=(a+b)*.5f;
        if(Abs(center.X-other.X)>bounds.X+(Abs(dir.X)+Abs(v.X))*.5f||
           Abs(center.Y-other.Y)>bounds.Y+(Abs(dir.Y)+Abs(v.Y))*.5f)return false;
        return !Separates(new(-dir.Y,dir.X),center,other)&&!Separates(new(-v.Y,v.X),center,other);
    }
}

// Each slash has its own clock and facing. The same atlas coordinates
// drive the weapon collision, the FNA pass and the fallback sprite batch.
internal readonly record struct BladePose(GodMove Move,int Time,int Face) {
    internal int Release=>Move switch{GodMove.Plus=>219,GodMove.Fork=>110,_=>32};
    internal int End=>Move switch{GodMove.Plus=>240,GodMove.Fork=>150,_=>72};
    internal int Frame=>Move==GodMove.Counter?Math.Min(47,Time*2/3):
        Math.Min(Move==GodMove.Plus?179:111,Time*3/4);
    internal int Atlas=>(Move==GodMove.Plus?914:Move==GodMove.Fork?1094:1206)+Frame;
    internal bool Contact=>Move switch{
        GodMove.Plus=>Frame is >=46 and <=60 or >=142 and <=155,
        GodMove.Fork=>Frame is >=60 and <=76,
        GodMove.Counter=>Frame is >=13 and <=24,_=>false};
    internal int Wave=>Time-Release;
    internal bool Bright=>Contact||Wave is >=0 and <66;
}

public sealed partial class GodStrike:ModProjectile {
    public override string Texture=>"ProjectZenith/Remnant/TrialBlade";
    internal GodShot Style=>(GodShot)(int)Projectile.ai[1];
    internal int Victim=>(int)Projectile.ai[2];
    internal int Age,Count,Phase;
    // Zero follows the boss. A signed facing binds a stationary double.
    internal sbyte MirrorFace;
    internal bool Double=>Style==GodShot.Edge&&MirrorFace!=0;
    // An unbounded wave owns its release pose. Advancing the boss AI or
    // changing direction must not recall, rotate or teleport a travelling arc.
    private GodMove cast;
    private int clock;
    private sbyte facing;
    internal bool IndependentEdge=>Style==GodShot.Edge&&(Double||facing!=0);
    internal int WaveEnd=>DuelField.Bounded?80:144;
    internal BladePose Steel(ZenithGod a)=>facing!=0?new(cast,Age-clock,facing):Double?new(GodMove.Counter,Age,MirrorFace):a.Steel;
    internal bool HasWave(ZenithGod a)=>Style==GodShot.Edge&&(Double||facing!=0||a.Blade)&&Steel(a).Wave>=0&&Steel(a).Wave<WaveEnd;
    private bool heardWell;
    internal byte Weapon;
    // The synced fan bit distinguishes a committed fan from an ordinary
    // sword or a pursuing Collapse star, even after the caster changes moves.
    internal bool FanBlade;
    internal bool VortexStar=>Style==GodShot.Star&&FanBlade;
    internal const int StarCore=28;
    internal int EchoIndex=>Math.Clamp((Age-18)/24,0,Count-1);
    internal int EchoWeapon=>EchoIndex%2==0?Weapon:Weapon==OrbitDeck.Fractal?OrbitDeck.Zenith:OrbitDeck.Fractal;
    internal Vector2 EchoAxis=>Vector2.UnitX.RotatedBy(EchoIndex==2?0:EchoIndex==0?MathHelper.PiOver4:-MathHelper.PiOver4);
    private uint battle;
    private bool tracking;
    private Vector2[] links;
    private List<LitEdge> shape;
    private EdgeGroups groups;
    private int arcStart;
    private bool[] marked;
    private Vector2 flight;
    internal ZenithGod Owner=>ZenithGod.Active is ZenithGod a&&Belongs(a)?a:null;
    internal bool Belongs(ZenithGod a)=>a!=null&&a.Battle==battle&&a.NPC.whoAmI==(int)Projectile.ai[0];
    internal const int Grow=180,Hold=144,Blast=Grow+Hold,Radius=560;
    internal static int Fuse(bool quick)=>Blast-(quick?30:0);
    private bool shortFuse;
    internal int Detonation=>Fuse(shortFuse);
    internal const int DragonBody=51;
    internal static float WellRadius(int age)=>Radius*Math.Clamp(age/(float)Grow,0,1);
    internal static int EchoAt(int index)=>30+24*index;
    internal int After=>Age-EchoAt(EchoIndex);
    internal float Size=>WellRadius(Age);
    internal bool Pull=>Style==GodShot.Well&&Age>=10&&Age<Grow;
    internal void Bind(ZenithGod a){
        battle=a.Battle;Phase=a.Phase;Count=ZenithGod.EchoCount(Phase);Age=0;
        FanBlade=Style==GodShot.Star&&a.Move==GodMove.Vortex;
        facing=0;clock=0;tracking=!VortexStar;flight=Projectile.velocity;shortFuse=Style==GodShot.Well&&a.ShortWell;
        if(VortexStar)Projectile.velocity=Vector2.Zero;
        if(Style==GodShot.Trace)StartTrace(a);
        if(Style==GodShot.Echo)Projectile.knockBack=0;
        if(Style==GodShot.Dragon)Projectile.netImportant=true;
        ApplyFracture();Projectile.netUpdate=true;
    }
    private void ApplyFracture(){
        // These attacks share the vanilla boss immunity channel. Minor hits
        // elsewhere no longer spend a player's chance to take the big hit.
        CooldownSlot=Style is GodShot.Edge or GodShot.Lash or GodShot.Dragon or GodShot.Trace or GodShot.Rays or GodShot.Well
            ?ImmunityCooldownID.Bosses:ImmunityCooldownID.General;
        if(Double||Style==GodShot.Trace){
            // This single projectile carries an entire attack animation.
            // Use the same deletion rank as Mutant's spear, never a global
            // projectile immunity. Encounter cancellation still calls Kill.
            Projectile.netImportant=true;
            if(ModLoader.TryGetMod("FargowiltasSouls",out var souls))
                souls.Call("SetProjectileDeletionImmuneRank",Projectile,2);
        }
        if(Style is GodShot.Edge or GodShot.Well or GodShot.Rays)
            TrialFracture.ProjectileHit(Projectile,8,Style==GodShot.Edge?TrialShot.DrawCut:Style==GodShot.Well?TrialShot.Well:TrialShot.Prism);
    }
    public override void SetStaticDefaults(){
        ProjectileID.Sets.PlayerHurtDamageIgnoresDifficultyScaling[Type]=true;
        ProjectileID.Sets.DrawScreenCheckFluff[Type]=(int)TrialShot.Reach+128;
    }
    public override void SetDefaults(){
        Projectile.width=Projectile.height=20;Projectile.hostile=true;Projectile.penetrate=-1;
        Projectile.tileCollide=false;Projectile.ignoreWater=true;Projectile.timeLeft=1200;
        Age=0;Count=2;passNumber=order=0;flank=0;regroup=warm=0;WyrmHead=null;shape=new();groups=null;marked=null;links=null;
    }
    public override bool ShouldUpdatePosition()=>false;
    public override void SendExtraAI(BinaryWriter w){
        w.Write(battle);w.Write(MirrorFace);w.Write((short)Age);w.Write((byte)Phase);w.Write(tracking);w.Write(shortFuse);
        w.Write((byte)(Weapon|(FanBlade?128:0)));w.Write(flight.X);w.Write(flight.Y);
        if(Style==GodShot.Trace)WriteTrace(w);
        if(Style==GodShot.Dragon){w.Write(passNumber);w.Write(flank);w.Write(order);w.Write(regroup);w.Write(warm);}
        if(Style==GodShot.Dragon&&links!=null){
            w.Write(true);
            foreach(var v in links){var u=v-Projectile.Center;w.Write((short)Round(u.X));w.Write((short)Round(u.Y));}
        }else w.Write(false);
        if(Style==GodShot.Edge){w.Write(facing);if(facing!=0){w.Write((byte)cast);w.Write((short)clock);}}
    }
    public override void ReceiveExtraAI(BinaryReader r){
        battle=r.ReadUInt32();MirrorFace=r.ReadSByte();Age=r.ReadInt16();Phase=r.ReadByte();Count=ZenithGod.EchoCount(Phase);tracking=r.ReadBoolean();shortFuse=r.ReadBoolean();
        int graphic=r.ReadByte();Weapon=(byte)(graphic&127);FanBlade=(graphic&128)!=0;flight=new(r.ReadSingle(),r.ReadSingle());
        if(Style==GodShot.Trace)ReadTrace(r);
        if(Style==GodShot.Dragon){
            ushort pass=r.ReadUInt16();flank=r.ReadSByte();order=r.ReadUInt16();regroup=r.ReadByte();warm=r.ReadByte();
            if(passNumber!=pass){passNumber=pass;marked=null;}
        }
        if(r.ReadBoolean()){
            links??=new Vector2[DragonBody+1];
            for(int i=0;i<links.Length;i++)links[i]=Projectile.Center+new Vector2(r.ReadInt16(),r.ReadInt16());
        }
        if(Style==GodShot.Edge){facing=r.ReadSByte();if(facing!=0){cast=(GodMove)r.ReadByte();clock=r.ReadInt16();}}
        ApplyFracture();
    }
    internal bool Bright(ZenithGod a)=>Style switch{
        GodShot.Edge=>(Double||facing!=0||a.Blade)&&(Steel(a).Contact||HasWave(a)&&Steel(a).Wave<WaveEnd-14),
        GodShot.Sword=>Age>0,GodShot.Star=>Age>=12,GodShot.Dragon=>!a.WyrmRest&&Age>=TrialDragon.Launch&&Age<TrialDragon.Brake,
        GodShot.Lash=>Age>=28&&Age<48,GodShot.Well=>Age>=Detonation&&Age<Detonation+8,
        GodShot.Rays=>a.Move==GodMove.Prism&&a.Time>=ZenithGod.Gather&&a.Time<ZenithGod.Gather+a.PrismDuration,
        GodShot.Trace=>shape.Count>0,
        GodShot.Echo=>After>=0&&After<4,_=>false};
    public override bool? CanDamage()=>Owner is ZenithGod a&&Bright(a)?null:false;
    public override bool CanHitPlayer(Player p){
        if(!DuelField.Member(p.whoAmI)||DuelField.Bounded&&!DuelField.Bounds.Intersects(p.Hitbox))return false;
        if(Style==GodShot.Echo&&p.whoAmI!=Victim)return false;
        return marked==null||!marked[p.whoAmI];
    }
    // Called inside the real hurt dispatch, never from a preview, AI or a
    // collision probe. A dodge of the blade also protects against its own wave.
    internal bool CommitFuryCounter(Player p){
        if(Style!=GodShot.Edge||Phase!=3||Owner is not { Live:true,Furious:true,Curtain:false } a||
           Steel(a).Move!=GodMove.Counter||!Bright(a)||!p.active||p.dead||p.ghost||
           !TrialParty.Controls(p)||!CanHitPlayer(p)||Colliding(Projectile.Hitbox,p.Hitbox)!=true)return false;
        (marked??=new bool[Main.maxPlayers])[p.whoAmI]=true;
        return true;
    }
    public override void ModifyHitPlayer(Player p,ref Player.HurtModifiers modifiers){
        if(Style is GodShot.Rays or GodShot.Well||Owner is ZenithGod a&&p.GetModPlayer<GodMotion>().Vulnerable(a))
            RiteImpact.Fixed(ref modifiers,Projectile.damage);
    }
    public override void OnHitPlayer(Player p,Player.HurtInfo info){
        if(info.Cancelled)return;
        if(Owner is ZenithGod boss){
            var motion=p.GetModPlayer<GodMotion>();
            motion.Touch(boss);
            if(info.Damage>0)motion.Observe(boss,Style,info.Damage);
        }
        if(info.Damage<=0)return;
        if(Style is GodShot.Trace or GodShot.Edge or GodShot.Lash or GodShot.Well or GodShot.Star or GodShot.Sword or GodShot.Dragon)
            (marked??=new bool[Main.maxPlayers])[p.whoAmI]=true;
        if(Style!=GodShot.Echo)Owner?.Report(p,info.Damage,Projectile.identity);
    }
    public override void ModifyDamageHitbox(ref Rectangle hitbox){
        // Leave the networked projectile pivot alone. Some pressure tests
        // call Colliding directly with Projectile.Hitbox, so fit it there too.
        if(VortexStar)hitbox=Utils.CenteredRectangle(Projectile.Center,new Vector2(StarCore));
    }
    public override bool? Colliding(Rectangle hitbox,Rectangle targetHitbox){
        if(CanDamage()==false)return false;
        if(Style==GodShot.Well)return Vector2.DistanceSquared(Projectile.Center,Vector2.Clamp(Projectile.Center,
            targetHitbox.TopLeft(),targetHitbox.BottomRight()))<=Radius*Radius;
        if(Style is GodShot.Star or GodShot.Sword){
            if(VortexStar)ModifyDamageHitbox(ref hitbox);
            return hitbox.Intersects(targetHitbox);
        }
        foreach(var e in shape)if(e.Hit(targetHitbox))return true;
        return Style==GodShot.Trace&&ImprintHit(targetHitbox);
    }
    private void Line(Vector2 u,Vector2 v,float w,int tint=0){
        if(!DuelField.Bounded){
            if(Vector2.DistanceSquared(u,v)>.01f)shape.Add(new(u,v,w,tint));
            return;
        }
        var box=DuelField.Bounds;var d=v-u;var p=u-box.Center.ToVector2();float lo=0,hi=1;
        if(TrialImpact.Slab(p.X,d.X,box.Width/2,ref lo,ref hi)&&TrialImpact.Slab(p.Y,d.Y,box.Height/2,ref lo,ref hi)
           &&hi>lo&&d.LengthSquared()>.01f)shape.Add(new(u+d*lo,u+d*hi,w,tint));
    }
    // Tier VII at the front of the ribbon (u = UnitX), in world pixels.
    // Use the authored body ratio, not the configurable avatar or NPC hitbox.
    // The centreline, aperture, travel and two-pixel tips stay in world space.
    internal static float CrestWidth(float radius){
        const float mass=.43f+.73f*.5f+.83f,body=1.70f;
        float t=Math.Clamp(radius/500f,0,1);
        float width=(25f+10f*t*t*(3-2*t))*mass*body;
        return 2*MathF.Round(width*.5f);
    }
    internal static float BladeWidth(float x,float crest){
        float f=Math.Clamp(1-MathF.Abs(x),0,1);
        return 2+(crest-2)*f*(1.5f-.5f*f);
    }
    private void Arc(Vector2 axis,float r,int tint){
        Vector2 c=Projectile.Center,side=new(-axis.Y,axis.X);
        float depth=TrialImpact.Depth(r),sweep=TrialImpact.Opening(depth),crest=CrestWidth(r);
        Vector2 Point(int i){
            var u=TrialImpact.Axis(i,sweep);
            return c+axis*(r*u.X)+side*(depth*u.Y);
        }
        var from=Point(0);
        for(int i=1;i<=TrialImpact.Sectors;i++){
            var to=Point(i);Line(from,to,BladeWidth((2*i-1f)/TrialImpact.Sectors-1,crest),tint);from=to;
        }
    }
    // Both live blades grow from the held edges. The initial radius
    // advantage eases out without a backwards step. The original travel
    // curve, including its open-arena extension, resumes at tick 16.
    private void CrossWave(int tick,int face,float travel){
        float remain=1-Math.Clamp(tick/16f,0,1);
        float radius=travel+128*remain*remain;
        float depth=TrialImpact.Depth(radius),width=CrestWidth(travel);
        float close=MathHelper.SmoothStep(0,1,1-remain);
        float relax=MathHelper.SmoothStep(1,0,Math.Clamp(tick/20f,0,1));
        float span=depth+(224*.76f-TrialImpact.Depth(224))*relax;
        // Match the very same two midpoints through the first outward
        // step. Ease the horizontal centre back without moving either tip
        // inward. Both ribbons and contact consume this single path.
        float crown=tick==0?Upright(.5f,1,radius,1).X:span-42*relax;
        float join=MathHelper.SmoothStep(1,0,Math.Clamp((tick-1)/15f,0,1));
        float setback=(radius-crown)*join*join;
        // Grow the missing rear half from the two tips. Both openings
        // point behind the frozen attack facing, never below the boss.
        float upright=MathHelper.Lerp(MathHelper.PiOver2,TrialImpact.Opening(radius),close);
        for(int part=0;part<2;part++){
            bool gold=part==0;
            float sweep=gold?TrialImpact.Opening(depth):upright;
            Vector2 last=default;
            for(int i=0;i<=TrialImpact.Sectors;i++){
                var u=TrialImpact.Axis(i,sweep);
                Vector2 local=gold?new((radius*u.X-setback)*face,depth*u.Y*face):
                    tick==0?Upright(i/(float)TrialImpact.Sectors,face,radius,1):
                    new((span*u.X-42*relax)*face,radius*u.Y*face);
                var next=Projectile.Center+local;
                if(i!=0)Line(last,next,BladeWidth((2*i-1f)/TrialImpact.Sectors-1,width),gold?2:1);
                last=next;
            }
        }
    }
    private void Cut(ZenithGod a){
        if(!Double&&facing==0)Projectile.Center=a.NPC.Center;
        var pose=Steel(a);
        if(!DuelField.Bounded&&facing==0&&pose.Wave>=0){
            cast=pose.Move;facing=(sbyte)pose.Face;clock=Age-pose.Time;
            if(SoulWorld.Host)Projectile.netUpdate=true;
        }
        if(pose.Contact){
            var raw=GodArt.Get(pose.Atlas);
            Vector2 At(Vector2 p)=>Projectile.Center+p*new Vector2(pose.Face*2,2);
            Line(At(raw.Hilt),At(raw.Tip),32,2);
            if(raw.Other!=raw.End)Line(At(raw.Other),At(raw.End),30,1);
        }
        arcStart=shape.Count;
        int t=pose.Wave;
        if(t>=0){
            shape.EnsureCapacity((pose.Move==GodMove.Counter?1:2)*TrialImpact.Sectors+2);
            float f=Math.Clamp(t/65f,0,1),r=96+2140*f*(.86f+.14f*f);
            if(!DuelField.Bounded)r+=(TrialImpact.OpenExtent-2236)*Math.Clamp((t-65)/64f,0f,1f);
            Vector2 d=new(pose.Face,0);
            if(pose.Move==GodMove.Fork){Arc(d.RotatedBy(-MathHelper.PiOver4),r,1);Arc(d.RotatedBy(MathHelper.PiOver4),r,2);}
            else if(pose.Move==GodMove.Plus)CrossWave(t,pose.Face,r);
            else Arc(d,r,1);
        }
        if(!Bright(a))return;
        bool broad=shape.Count>=32;
        if(broad)(groups??=new()).Build(shape);
        List<Projectile> packet=null;
        foreach(var q in Main.ActiveProjectiles){
            if(!BladeContact.Candidate(q))continue;
            bool held=BladeContact.Controller(q);
            if(!held&&(!SoulWorld.Host||!DuelField.Inside(q.Center)))continue;
            if(held){
                foreach(var e in shape)if(BladeContact.Probe(q,e.A,e.B,e.Width))break;
                continue;
            }
            bool hit=false;
            if(broad)hit=groups.Intercepts(shape,q);
            else foreach(var e in shape)if(e.Intercepts(q)){hit=true;break;}
            if(!hit)continue;
            if(Main.netMode==NetmodeID.Server)(packet??=new()).Add(q);
            q.active=false;
        }
        if(packet!=null)SoulWire.Dispel(packet);
    }
    // Preserve the launch vector across ticks and syncs. Clients joining
    // during the pause derive exactly the same speed from the synced age.
    internal static float VortexPace(int age)=>age<=5?0:age>=14?1:
        MathHelper.SmoothStep(0,1,(age-5)*(1f/9f));
    private void Chase(Player p){
        if(VortexStar){
            Projectile.velocity=flight*VortexPace(Age);
            Projectile.Center+=Projectile.velocity;
            return;
        }
        var to=p.Center-Projectile.Center;
        if(!DuelField.InReach(Victim,Owner.NPC.Center)||Age>48||to.LengthSquared()<176*176)tracking=false;
        if(tracking){
            float turn=MathHelper.WrapAngle(to.ToRotation()-flight.ToRotation());
            flight=flight.RotatedBy(Math.Clamp(turn,-.019f,.019f));
        }
        Projectile.Center+=flight*(Age<12?.33f:1);
        Projectile.velocity=flight;
    }
    // Host ownership is object-specific even if tML reuses an identity.
    internal CrownWyrm WyrmHead {get;private set;}
    private ushort passNumber,order;
    private byte regroup,warm;
    internal bool BodyActive(ZenithGod a)=>warm>=DragonContact.Warmup&&!a.WyrmRest&&a.Live&&links!=null;
    internal DragonPart Contact(ZenithGod a,Rectangle box){
        // A live jaw keeps the existing precise projectile damage and hit
        // callback, even with a body link folding back across it.
        if(!BodyActive(a)||Colliding(Projectile.Hitbox,box)==true)return DragonPart.None;
        return DragonContact.Touch(Projectile.Center,links,box);
    }
    internal void BindWyrm(CrownWyrm head){
        WyrmHead=head;order=(ushort)head.NPC.ai[3];
    }
    private sbyte flank;
    private void NewPass(){
        Age=0;flank=0;marked=null;
        if(SoulWorld.Host){passNumber++;Projectile.netUpdate=true;}
    }
    private void Glide(ZenithGod a,Vector2 goal,float speed){
        var delta=a.Trim(goal,54)-Projectile.Center;
        float distance=delta.Length();
        var desired=delta.SafeNormalize(Vector2.Zero)*Math.Min(distance*.095f,speed);
        flight=Vector2.Lerp(flight,desired,.19f);
        Projectile.Center=a.Trim(Projectile.Center+flight,50);
    }
    private void Dragon(ZenithGod a,Player p){
        if(SoulWorld.Host&&(WyrmHead==null||!WyrmHead.Belongs(a)||WyrmHead.Shot(a)!=Projectile)){
            Projectile.Kill();return;
        }
        Projectile.timeLeft=1200;
        Vector2 jaw=Projectile.Center;
        if(links==null){links=new Vector2[DragonBody+1];Array.Fill(links,jaw);}
        if(Age>=TrialDragon.Period)NewPass();
        bool target=DuelField.InReach(a.NPC.target,a.NPC.Center);
        bool pause=a.WyrmRest||!target&&Age<=TrialDragon.Aim;
        if(pause||regroup>0)warm=0;
        else if(warm<DragonContact.Warmup)warm++;
        if(pause||regroup>0){
            // No extra charge during the prism, recovery or a gate.
            if(Age>1||flank!=0)NewPass();
            Age=0;
            // Stagger the return of surviving heads. Normal casts start
            // immediately at the existing Serpent cue.
            if(pause)regroup=(byte)(order*19%127);
            else regroup--;
            float orbit=a.Clock*.023f+order*2.39996f;
            Glide(a,a.NPC.Center+new Vector2(330*Cos(orbit),210*Sin(orbit)),14);
        }else if(Age<=TrialDragon.Aim){
            if(SoulWorld.Host&&Victim!=a.NPC.target){
                Projectile.ai[2]=a.NPC.target;p=Main.player[Victim];flank=0;Projectile.netUpdate=true;
            }
            // Approach from the exit side of the previous pass. Near walls
            // choose a flank with room, then cut back across the arena.
            var box=a.Limits;
            if(flank==0)flank=(sbyte)(jaw.X<p.Center.X?-1:1);
            if(p.Center.X-box.Left<290)flank=1;
            if(box.Right-p.Center.X<290)flank=-1;
            int high=((passNumber+order)&1)==0?-1:1;
            if(p.Center.Y-box.Top<196)high=1;
            if(box.Bottom-p.Center.Y<196)high=-1;
            float range=Vector2.Distance(jaw,p.Center);
            if(Age==TrialDragon.Aim&&(range<160||range>720))Age--;
            if(Age<TrialDragon.Aim){
                var offset=new Vector2(flank*(325+36*(order%4)),high*(172+48*Sin(Age*.06f+order*2.39996f)));
                Glide(a,p.Center+offset,range>740?34:16+a.Phase);
            }else{
                // Only the host has a full movement history. Publish the
                // axis once. A target swap never steers an announced strike.
                var aim=SoulWorld.Host?a.WyrmAim(p):p.Center;
                flight=(aim-jaw).SafeNormalize(Vector2.UnitX);
                if(SoulWorld.Host)Projectile.netUpdate=true;
            }
        }else if(Age>=TrialDragon.Launch){
            if(Age==TrialDragon.Launch){
                flight*=26*a.Anger;
                Projectile.damage=Projectile.originalDamage=(a.Impact+1)/2;
                if(SoulWorld.Host){
                    Projectile.netUpdate=true;
                    Mod.Logger.Debug($"[PZ wyrm] charge battle={battle} summon={order} pass={passNumber} phase={a.Phase} target={Victim}");
                }
            }
            if(Age>=TrialDragon.Brake)flight*=.90f;
            // Stop at the same plane as the lane. Never slide along the
            // boundary into a player who dodged the published direction.
            var axis=flight.SafeNormalize(Vector2.UnitX);
            float step=DuelField.Limit(jaw,axis,flight.Length(),50);
            Projectile.Center=a.Trim(jaw+axis*step,50);
            if(step<.5f&&Age<TrialDragon.Brake){
                Age=TrialDragon.Brake;
                if(SoulWorld.Host)Projectile.netUpdate=true;
            }
        }
        jaw=Projectile.Center;
        // NPC AI runs before projectiles. Align the damageable head with
        // the rendered jaw again after movement, including the dash.
        if(SoulWorld.Host)WyrmHead.NPC.Center=jaw;
        float angle=flight.ToRotation();Projectile.rotation=angle;
        Vector2 prior=jaw;
        for(int j=0;j<links.Length;j++){
            var delta=links[j]-prior;
            if(delta.LengthSquared()>32*32)links[j]=prior+delta.SafeNormalize(Vector2.UnitX)*32;
            prior=links[j];
        }
        var tip=angle.ToRotationVector2()*19;Line(jaw-tip,jaw+tip,70);
    }
    private void Whip(ZenithGod a){
        Projectile.Center=a.NPC.Center;
        var pivot=Projectile.Center;float length=Age<28?640:640*Sin(MathHelper.Pi*Math.Clamp((Age-27)/22f,0,1));
        var from=pivot;Vector2 side=new(-flight.Y,flight.X);
        for(int i=1;i<=24;i++){
            float f=i/24f;
            var to=pivot+flight*(length*f)+side*(Age<28?0:Sin(f*6.28f+Age*.26f)*Sin(f*MathHelper.Pi)*56);
            Line(from,to,18);from=to;
        }
    }
    public override void AI(){
        var a=Owner;
        if(a==null||!a.Live){if(SoulWorld.Host)Projectile.Kill();return;}
        Age++;shape.Clear();
        if(Style==GodShot.Well&&Age==Detonation-35&&!heardWell){heardWell=true;DuelSound.Collapse(Projectile);}
        if(SoulWorld.Host&&Age%30==0)Projectile.netUpdate=true;
        var p=Main.player[Victim];
        switch(Style){
            case GodShot.Trace:AdvanceTrace(a);break;
            case GodShot.Edge:
                if(IndependentEdge ? Steel(a).Wave>=WaveEnd||a.Terminal||a.Curtain : !a.Blade){
                    Projectile.Kill();return;
                }
                Cut(a);break;
            case GodShot.Sword:
                if(Age>0)Projectile.Center+=flight;
                if(Age>=126||!DuelField.Inside(Projectile.Center))Projectile.Kill();
                break;
            case GodShot.Star:
                Chase(p);if(Age>=126||!DuelField.Inside(Projectile.Center))Projectile.Kill();break;
            case GodShot.Dragon:
                Dragon(a,p);break;
            case GodShot.Lash:
                Whip(a);if(Age>=50)Projectile.Kill();break;
            case GodShot.Well:
                if(Age>=Detonation+26)Projectile.Kill();break;
            case GodShot.Rays:
                if(a.Move!=GodMove.Prism){Projectile.Kill();return;}
                for(int k=0;k<8;k++){
                    var u=a.Axis(k);Line(Projectile.Center+u*118,Projectile.Center+u*TrialShot.Reach,13*TrialShot.PrismScale,k);
                }
                break;
            case GodShot.Echo:
                if(!DuelField.Member(Victim)||!p.active||p.dead||p.ghost||Age>=EchoAt(Count-1)+9){Projectile.Kill();return;}
                Vector2 slash=EchoAxis*80;
                Line(Projectile.Center-slash,Projectile.Center+slash,16);break;
        }
        if(Style is not (GodShot.Rays or GodShot.Well)||!GodMotion.Measuring||
           !Projectile.active||!Projectile.hostile||!Bright(a))return;
        foreach(var player in Main.ActivePlayers){
            if(player.dead||player.ghost||!CanHitPlayer(player)||!TrialParty.Controls(player))continue;
            if(Colliding(Projectile.Hitbox,player.Hitbox)==true)player.GetModPlayer<GodMotion>().Observe(a,Style);
        }
    }
}
