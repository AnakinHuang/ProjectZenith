using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

public sealed partial class ZenithGod {
    // The form is locked on selection. Expiry can restore vulnerability
    // mid-flight, but never changes the announced trajectory, damage or pose.
    internal bool Rift {get;private set;}
    private Vector2 riftStart;
    private float riftLength;
    internal int StrokeTicks=>Rift?Math.Max(1,(int)MathF.Ceiling(riftLength/ChargeSpeed-.0001f)):26;
    internal float RunLength=>Rift?RayLength(riftLength+Nose):RayLength(ChargeSpeed*26);
    internal int ContactPower=>Rift?(Impact+1)/2:Impact;
    internal const float RiftScale=4f;
    internal const float Tail=36*RiftScale,Nose=38.8f*RiftScale;
    internal float RiftMix{
        get {
            if(!Rift)return 0;
            float t=Math.Clamp(Math.Min(Time-Warn+17,Warn+StrokeTicks+12-Time)/12f,0,1);
            return MathHelper.SmoothStep(0,1,t);
        }
    }
    private void LockRift(Player p){
        riftStart=NPC.Center;
        var lead=Move==GodMove.Pursuit?Vector2.Zero:p.velocity*6;
        if(lead.LengthSquared()>90*90)lead=lead.SafeNormalize(Vector2.Zero)*90;
        Direction=(p.Center+lead-riftStart).SafeNormalize(Vector2.UnitX*Face);
        NPC.direction=NPC.spriteDirection=Direction.X<0?-1:1;
        // Advance strictly along the announced ray, even on a diagonal
        // against a wall. The travel begins at the body, not at a second warp.
        riftLength=RayLength(26*ChargeSpeed);
        Mod.Logger.Debug($"[PZ rift] battle={Battle} tick={Clock} move={Move} travel={riftLength:F0} damage={ContactPower}");
    }
    internal float RayLength(float reach)=>RayLength(reach,Direction);
    private float RayLength(float reach,Vector2 heading){
        var o=NPC.Center;
        var b=Limits;
        const int pad=66;
        if(heading.X!=0)reach=Math.Min(reach,((heading.X>0?b.Right-pad:b.Left+pad)-o.X)/heading.X);
        if(heading.Y!=0)reach=Math.Min(reach,((heading.Y>0?b.Bottom-pad:b.Top+pad)-o.Y)/heading.Y);
        return Math.Max(0,reach);
    }
    // The same four spans as the wearable sword, tested as rotated
    // rectangles. Cover the last substep so a fast point cannot tunnel.
    internal static bool MeetsSword(Rectangle box,Vector2 center,Vector2 u,float scale,float sweep){
        var v=new Vector2(-u.Y,u.X);
        Vector2 half=box.Size()*.5f,offset=box.TopLeft()+half-center;
        float x=Math.Abs(u.X),y=Math.Abs(u.Y);
        float along=Vector2.Dot(offset,u),side=Math.Abs(Vector2.Dot(offset,v));
        bool Band(float lo,float hi,float width){
            float midpoint=((lo+hi)*scale-sweep)*.5f;
            float a=((hi-lo)*scale+sweep)*.5f,h=width*scale;
            return Math.Abs(along-midpoint)<=a+half.X*x+half.Y*y&&
                side<=h+half.X*y+half.Y*x&&
                Math.Abs(offset.X-midpoint*u.X)<=half.X+a*x+h*y&&
                Math.Abs(offset.Y-midpoint*u.Y)<=half.Y+a*y+h*x;
        }
        return Band(36,38.8f,3.5f)||Band(0,36,6.2f)||Band(-23,0,10.8f)||Band(-36,-23,3.7f);
    }
    private bool RiftContact(Rectangle victim,ref Rectangle box){
        box=Dashing&&NPC.damage>0&&MeetsSword(victim,NPC.Center,Direction,RiftScale,NPC.velocity.Length())?
            victim:Rectangle.Empty;
        return true;
    }
}

// The gilded weapon, its sixteen live glints and the taper are the
// wearable rift's native cells. Compose the entire rig in the sword basis.
internal static class RiftArt {
    private static Texture2D Art(string name)=>ModContent.Request<Texture2D>("ProjectZenith/Art/"+name,ReLogic.Content.AssetRequestMode.ImmediateLoad).Value;
    internal static void Blade(SpriteBatch b,Vector2 at,float angle,float size,Color tint,int frame){
        b.Draw(Art(frame<0?"RiftEcho":"ZenithHeld"),GodArt.Snap(at),
            new Rectangle(frame<0?0:(12+(frame&15))*56,0,56,56),tint,
            angle+MathHelper.PiOver4,new Vector2(28),size,SpriteEffects.None,0);
    }
    internal static void Draw(SpriteBatch b,ZenithGod a,Vector2 screen,bool quiet){
        var p=GodArt.Snap(a.NPC.Center-screen);
        Vector2 u=a.Direction,v=new(-u.Y,u.X);
        float angle=u.ToRotation(),mix=a.RiftMix,scale=ZenithGod.RiftScale*CelestialRig.SwordExtent(mix);
        float carry=a.Sheltered?.88f:1f;
        var cyan=new Color(85,243,238);
        var anchor=p-u*ZenithGod.Tail;
        var center=anchor+u*(36*scale);
        var tip=center+u*(38.8f*scale);
        if(!quiet&&a.Dashing){
            float tail=Math.Min(300,(a.ShadowAge+1)*a.ChargeSpeed);
            for(int j=-1;j<=1;j++)
                GodArt.Bar(b,anchor-u*tail+v*(j*26),anchor+v*(j*5),j==0?6:4,cyan*(.51f*mix));
        }
        // The atlas is pivoted at the torso. Offset it by the original
        // neck-to-ring distance in local space before rotating about the hilt.
        var rig=GodArt.Snap(anchor+v*64);
        int rack=18+(int)MathF.Round(3*MathF.Sin(.13f*a.Clock));
        GodArt.Paste(b,rack,rig,1,Color.White*(.88f*mix),2,angle);
        GodArt.Paste(b,721,rig,1,Color.White*mix,2,angle);
        Blade(b,center,angle,scale,Color.White*(carry*mix),a.Clock*2/5);
        float pulse=.5f+.5f*MathF.Sin(a.Clock*.6f);
        var light=Color.White*(.94f*mix);
        GodArt.Bar(b,tip-u*8,tip+u*(12+pulse*8),4,light);
        for(int sign=-1;sign<=1;sign+=2){
            var bend=tip-u*10+v*sign*(15+pulse*3);
            GodArt.Bar(b,tip+u*6,bend,4,light);
            GodArt.Bar(b,bend,tip-u*61+v*sign*32,4,cyan*(.86f*mix));
        }
    }
}
