using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;

namespace ProjectZenith.Common;

// A visible inner wall keeps the central gap between the eight prism sockets
// off the playfield. It never adds a hit, modifies a beam or homes on a player.
internal static class PrismGuard {
    internal const int Radius=240;
    private const int Ready=ZenithGod.Gather-12;
    private static Vector2 Outward(ZenithGod a,Player p)=>
        (p.Center-a.AxisOrigin).SafeNormalize(a.Time<45?Vector2.UnitX:a.Axis(0).RotatedBy(ZenithGod.Pi8));

    internal static void Guide(ZenithGod a,Player p){
        Vector2 delta=p.Center-a.AxisOrigin;
        float distance=delta.Length();
        if(distance>Radius+p.velocity.Length()+20)return;
        // A late teleport must be resolved to a clear sector atomically,
        // without first adding a radial velocity through an active ray.
        if(a.Time>=ZenithGod.Gather&&distance<Radius-12)return;
        Vector2 normal=Outward(a,p);
        float speed=Vector2.Dot(normal,p.velocity);
        // Accelerate outwards while charging. At full strength remove only
        // inward travel. Tangential input and outward dashes remain available.
        float floor=a.Time<Ready?MathHelper.SmoothStep(0,Radius,Math.Clamp(a.Time/68f,0,1)):Radius;
        float aim=distance<floor?Math.Min(7f,(floor-distance)*.25f):floor-distance;
        if(speed<aim)p.velocity+=normal*(aim-speed);
        DuelField.Move(p);
    }
    internal static bool Clear(Vector2 origin,Vector2 axis,Rectangle box,float width=78){
        for(int k=0;k<8;k++){
            var u=axis.RotatedBy(MathHelper.PiOver4*k);
            if(new LitEdge(origin+u*118,origin+u*4100,width).Hit(box))return false;
        }
        return true;
    }
    // Fallback for a solid wall, a hook, or a teleport which bypassed velocity.
    // Search from the closest open sector and snap across the ring, never
    // drag a character through live beams. Check this player's actual box.
    internal static bool Landing(ZenithGod a,Player p,out Vector2 pos,Vector2? entry=null){
        pos=default;
        Vector2 axis=a.Axis(0),outward=entry??Outward(a,p);
        // Bias the fallback between the current and predicted lane centres.
        // Before ignition, the six-tick preview holds the locked direction.
        Vector2 future=a.Axis(0,6);
        Vector2 bisector=(axis+future).SafeNormalize(axis);
        int nearest=(int)MathF.Round(MathHelper.WrapAngle(outward.ToRotation()-bisector.ToRotation()-ZenithGod.Pi8)/MathHelper.PiOver4);
        // Try the eight center lines first. In built-up arenas also search
        // both sides of those lanes, retaining clearance through tick +6.
        for(int pass=0;pass<3;pass++)for(int j=0;j<8;j++){
            int lane=nearest+(j%2==1?(j+1)/2:-j/2);
            float offset=pass==0?0:pass==1?.095f:-.095f;
            Vector2 mid=bisector.RotatedBy(ZenithGod.Pi8+MathHelper.PiOver4*lane+offset);
            for(int radius=256;radius<=928;radius+=32){
                Vector2 pick=a.AxisOrigin+mid*radius;
                var box=Utils.CenteredRectangle(pick,p.Size);
                var corner=box.TopLeft();
                if(DuelField.Bounded&&!DuelField.Fits(corner,p)||!DuelField.Safe(corner,p.width,p.height))continue;
                if(!Clear(a.AxisOrigin,axis,box,86)||!Clear(a.AxisOrigin,future,box,86))continue;
                pos=corner;return true;
            }
        }
        return false;
    }
    internal static void Update(ZenithGod a){
        if(a.Time<Ready||a.Time>=ZenithGod.Gather+a.PrismDuration)return;
        RiteBoundary.Eight(a);
    }
    internal static void Draw(SpriteBatch b,ZenithGod a,Vector2 screen,bool quiet){
        Vector2 center=GodArt.Snap(a.AxisOrigin-screen);
        float rise=MathHelper.SmoothStep(0,1,Math.Clamp(a.Time/45f,0,1));
        var rim=new Color(255,206,125);
        var lane=new Color(107,241,226);
        bool ready=a.Time>=ZenithGod.Gather;
        float strength=ready?.56f:.9f;
        for(int k=0;k<8;k++){
            Vector2 outward=(a.Time<45?(MathHelper.PiOver4*k).ToRotationVector2():a.Axis(k)).RotatedBy(ZenithGod.Pi8);
            Vector2 last=center+outward.RotatedBy(-ZenithGod.Pi8)*Radius;
            for(int s=1;s<=12;s++){
                var next=center+outward.RotatedBy((s-6)*ZenithGod.Pi8/6)*Radius;
                GodArt.Bar(b,last,next,2,(s is 6 or 7?lane:rim)*(strength*rise));
                last=next;
            }
            if(a.Time<45)continue;
            var mark=center+outward*(Radius+(ready?4:12));
            if(!ready&&!quiet){
                var arrow=mark-outward*(12+((ZenithGod.Gather-a.Time)%24));
                TrialGuide.Head(b,arrow,outward,lane*.6f,0);
            }
            TrialGuide.Head(b,mark,outward,lane*strength,ready?0:1);
        }
    }
}

