using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using static System.MathF;
namespace ProjectZenith.Common;

// Geometry and clocks are shared by the server's damage tests and the client.
internal static class TrialImpact {
    internal const int FlightEnd=46, LayerTime=15, Hold=60, Burst=8, Fade=18;
    internal const int Tell=16, FadeArc=14, Sectors=144;
    // A world-space sweep, independent of camera zoom and client resolution.
    internal static int Extent(int stage)=>stage switch{1=>384,2=>512,3=>704,4=>888,5=>1120,6=>1480,_=>2200};
    internal const int OpenExtent=4608;
    private static int LocalTravel(int stage)=>stage switch{1=>60,2=>70,3=>84,4=>96,5=>108,6=>128,_=>158};
    // Keep every original near-field sample. In open terrain the crest
    // continues after that point, without delaying the next action.
    private static int Extra(int stage)=>Math.Max(0,(OpenExtent-Extent(stage)+23)/24);
    internal static int Travel(int stage)=>LocalTravel(stage)+(DuelField.Bounded?0:Extra(stage));
    internal static int Level(int stage,int age)=>Math.Clamp(age/LayerTime,0,Ascent.Well(stage));
    internal static int Collapse(int stage)=>LayerTime*Ascent.Well(stage)+Hold;
    // Double each authored pixel radius after rounding. The warning, pull and
    // burst share this boundary. Player wells retain their own scale.
    internal const int WellScale=2;
    internal static int Radius(int stage,int age)=>WellScale*(int)Round(GravityWell.NormalRadius*(10+Level(stage,age))*.1f*TrialSize.FixedGrowth);
    internal static bool Hits(int type,int stage,int age)=>type==TrialShot.DrawCut?
        age>=Tell&&age<Tell+Travel(stage):age>=Collapse(stage)&&age<Collapse(stage)+Burst;
    internal static int Finish(int type,int stage)=>type==TrialShot.DrawCut?Tell+Travel(stage)+FadeArc:Collapse(stage)+Burst+Fade;
    internal static float Reach(int stage,int age){
        int last=LocalTravel(stage)-1;
        if(!DuelField.Bounded&&age-Tell>last){
            // Ease from the authored end speed into the distant part.
            float u=Math.Clamp((age-Tell-last)/(float)Extra(stage),0,1);
            float slope=1.14f*(Extent(stage)-82)/last*Extra(stage)/(OpenExtent-Extent(stage));
            return Extent(stage)+(OpenExtent-Extent(stage))*u*(1-(1-slope)*(1-u)*(1-u));
        }
        float t=Math.Clamp((age-Tell)/(float)last,0f,1f);
        return 82+(Extent(stage)-82)*t*(.86f+.14f*t);
    }
    internal static float Depth(float radius)=>34+(radius-82)*.235f;
    // A short opening behind the off hand stays open at every magnification.
    internal static float Opening(float depth)=>PI-Asin(Math.Clamp(38f/depth,.318f,.985f));
    internal static Vector2 Axis(int index,float rim){
        float a=rim*(2f*index/Sectors-1);
        return new(Cos(a),Sin(a));
    }
    internal static Vector2 Point(Vector2 at,float sign,float radius,Vector2 u)=>
        at+new Vector2(sign*radius*u.X,Depth(radius)*u.Y);
    internal static float Edge(Vector2 u)=>11+5*(u.Y+1)*.5f+3*Max(0,u.X);
    // Clip both endpoints, including a segment that crosses a field corner.
    internal static bool Slab(float at,float delta,float half,ref float begin,ref float end){
        if(Abs(delta)<.0001f)return Abs(at)<=half;
        float a=(-half-at)/delta,b=(half-at)/delta;
        begin=Max(begin,Min(a,b));end=Min(end,Max(a,b));return begin<=end;
    }
    internal static bool Clip(ref Vector2 u,ref Vector2 v){
        if(!DuelField.Bounded)return true;
        var b=DuelField.Bounds;Vector2 pos=u-b.Center.ToVector2(),d=v-u;
        float lo=0,hi=1;
        if(!Slab(pos.X,d.X,b.Width*.5f,ref lo,ref hi)||!Slab(pos.Y,d.Y,b.Height*.5f,ref lo,ref hi))return false;
        v=u+d*hi;u+=d*lo;return true;
    }
    internal static bool CollisionAt(int kind,int stage,int age,Vector2 at,Vector2 unit,Rectangle target){
        if(!Hits(kind,stage,age)||!DuelField.Inside(target.Center.ToVector2()))return false;
        Vector2 near=Vector2.Clamp(at,target.TopLeft(),target.BottomRight());
        if(kind==TrialShot.Well){
            var range=Radius(stage,age);return Vector2.DistanceSquared(at,near)<=range*range;
        }
        return Crosses(stage,age,at,unit.X<0?-1:1,target.Center.ToVector2(),Vector2.Zero,target.Size()*.5f);
    }
    // Test only the candidate angles near the moving rectangle. The same
    // segments define the bright crest. A fast bullet cannot skip the rim.
    internal static bool Crosses(int stage,int age,Vector2 at,int sign,Vector2 p,Vector2 velocity,Vector2 half){
        float rx=Reach(stage,age),ry=Depth(rx);
        var aa=new Vector2(rx,ry);
        var centre=p+velocity*.5f;
        var delta=centre-at;
        var extent=half+new Vector2(Abs(velocity.X),Abs(velocity.Y))*.5f;
        var expanded=extent+new Vector2(11);
        var dist=new Vector2(Abs(delta.X),Abs(delta.Y));
        if((Vector2.Max(Vector2.Zero,dist-expanded)/aa).LengthSquared()>1.003f||
            ((dist+expanded)/aa).LengthSquared()<.996f)return false;
        float phi=Atan2(delta.Y/ry,sign*delta.X/rx);
        float span=(expanded/aa).Length();
        float angle=span>=.95f?MathHelper.TwoPi:Asin(span)+.05f;
        float rim=Opening(ry);
        int i0=Math.Max(0,(int)Floor((phi-angle+rim)*Sectors/(2*rim)));
        int i1=Math.Min(Sectors,(int)Ceiling((phi+angle+rim)*Sectors/(2*rim)));
        if(Abs(phi)+angle>PI){i0=0;i1=Sectors;}
        var a=Point(at,sign,rx,Axis(i0,rim));
        for(int i=i0+1;i<=i1;i++){
            Vector2 u=Axis(i,rim),b=Point(at,sign,rx,u),head=a,tail=b;a=b;
            if(!Clip(ref head,ref tail))continue;
            Vector2 mid=(head+tail)*.5f-centre;
            Vector2 h=(tail-head)*.5f;
            float taper=Math.Clamp((1-Abs(2f*(i-.5f)/Sectors-1))/.26f,.4f,1f);
            float extra=Edge(u)*.5f*taper;
            if(Abs(mid.X)>extent.X+Abs(h.X)+extra||Abs(mid.Y)>extent.Y+Abs(h.Y)+extra)continue;
            // Separating axes of a segment and a swept, expanded AABB.
            if(!Overlap(mid,h,velocity*.5f,half,extra)||!Overlap(mid,velocity*.5f,h,half,extra))continue;
            return true;
        }
        return false;
    }
    private static bool Overlap(Vector2 delta,Vector2 edge,Vector2 other,Vector2 half,float margin){
        var normal=new Vector2(-edge.Y,edge.X);
        return Abs(Vector2.Dot(normal,delta))<=Abs(Vector2.Dot(normal,other))+
            Abs(normal.X)*(half.X+margin)+Abs(normal.Y)*(half.Y+margin)+.001f;
    }
}
public sealed partial class TrialBlade {
    private bool retired;
    internal void Retire(){retired=true;Projectile.Kill();}
    private TrialAvatar Source(){
        int id=(int)Projectile.ai[0];
        return (uint)id<Main.maxNPCs&&Main.npc[id] is {active:true,life:>0,ModNPC:TrialAvatar a}?a:null;
    }
    internal bool LandOnWall(){
        var a=Source();
        if(a==null||!TrialShot.Seed(Style,a.Stage))return false;
        var stop=Projectile.Center+Projectile.velocity;
        if(DuelField.Inside(Projectile.Center))DuelField.Trim(Projectile.Center,ref stop);
        Projectile.Center=DuelField.Clamp(stop,DuelField.Bounds,2,2);
        Projectile.Kill();return true;
    }
    // A missed blade, a barrier or an ordinary tile each produce one well.
    // Retiring projectiles on despawn or before the last stand produces none.
    public override void OnKill(int timeLeft){
        if(!SoulWorld.Host||retired||Style is not (TrialShot.Left or TrialShot.Right))return;
        var a=Source();
        if(a==null||a.InRite||a.Recovering||!TrialShot.Seed(Style,a.Stage)||!a.NPC.HasValidTarget)return;
        retired=true;
        if(a.Graded){
            int count=0;
            foreach(var p in Main.ActiveProjectiles)
                if(p.ModProjectile is TrialBlade&&p.ai[0]==a.NPC.whoAmI&&TrialShot.Kind(p)==TrialShot.Well&&
                    ++count>=(a.Refinement<2?1:2))return;
        }
        var at=Projectile.Center;
        if(DuelField.Bounded)at=DuelField.Clamp(at,DuelField.Bounds,2,2);
        Projectile.NewProjectile(Projectile.GetSource_Death(),at,Vector2.Zero,Type,
            a.Hazard/2,0,Main.myPlayer,a.NPC.whoAmI,0,TrialShot.Well);
    }
    private bool CanStrike()=>Source() is TrialAvatar a&&!a.InRite&&!a.Recovering&&
        TrialImpact.Hits(Style,a.Stage,(int)Projectile.ai[1]);
    private bool InsideAttack(Rectangle target)=>Source() is TrialAvatar a&&
        TrialImpact.CollisionAt(Style,a.Stage,(int)Projectile.ai[1],Projectile.Center,
            Projectile.velocity.SafeNormalize(Vector2.UnitX),target);
    private bool heardWell;
    private void UpdateAttack(TrialAvatar owner){
        int age=(int)++Projectile.ai[1],rank=owner.Stage;
        Projectile.timeLeft=60;
        if(age>=TrialImpact.Finish(Style,rank)){Retire();return;}
        bool well=Style==TrialShot.Well;
        if(SoulWorld.Host&&(age==1||age%30==0||age==(well?TrialImpact.Collapse(rank):TrialImpact.Tell)))
            Projectile.netUpdate=true;
        if(!well){Parry(owner,age);return;}
        int max=TrialImpact.Collapse(rank);
        if(age==max-35&&!heardWell){heardWell=true;DuelSound.Collapse(Projectile);}
        if(age>=max-TrialImpact.Hold||age<10)return;
        // Apply once per authoritative player, including host-owned followers.
        if(!TrialParty.Available||!SoulWorld.Host){
            if(Main.netMode!=NetmodeID.Server)Attract(Main.LocalPlayer,owner,age,rank,max);
            return;
        }
        foreach(var p in Main.ActivePlayers)
            if(TrialParty.Controls(p))Attract(p,owner,age,rank,max);
    }
    private void Attract(Player p,TrialAvatar owner,int age,int rank,int max){
        if(!p.active||p.dead||p.ghost||p.grapCount>0||!DuelField.Allows(p.whoAmI))return;
        var to=Projectile.Center-p.Center;
        float dist=to.Length(),radius=TrialImpact.Radius(rank,age);
        if(dist<6||dist>=radius)return;
        if(owner.Graded&&owner.Refinement>=2){
            foreach(var q in Main.ActiveProjectiles){
                if(q.whoAmI==Projectile.whoAmI||q.ModProjectile is not TrialBlade||q.ai[0]!=Projectile.ai[0]||TrialShot.Kind(q)!=TrialShot.Well)continue;
                int otherAge=(int)q.ai[1]+(q.whoAmI>Projectile.whoAmI?1:0);
                if(otherAge<10||otherAge>=max-TrialImpact.Hold)continue;
                float other=q.Distance(p.Center);
                if(other<6)continue;
                float w=other/TrialImpact.Radius(rank,otherAge);
                if(w<dist/radius||w==dist/radius&&q.whoAmI<Projectile.whoAmI)return;
            }
        }
        var dir=to/dist;
        p.velocity+=DuelImpulse.Attraction(p.velocity,dir*(.038f+.058f*(1-dist/radius)),2.8f);
    }
}

