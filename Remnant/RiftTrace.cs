using System;
using System.IO;
using Terraria;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectZenith.Common;

// One hostile carrier for the whole imprint. Each swept slice has its
// own birth time, clipping, collision and fade. No extra NPC or trail swarm.
public sealed partial class GodStrike {
    private const int Fade=10;
    // Even the shortest profile holds the entire path past the 26-tick
    // flight and the 20-tick recovery, before releasing older slices.
    private int traceLife,laid;
    private float speed,laidLength;
    private Vector2 axis;
    internal int TraceLife=>traceLife;
    internal int TraceCount=>laid;
    internal float TraceLength=>laidLength;
    internal const float TraceWidth=30*ZenithGod.RiftGrowth;
    private int FirstLive=>Math.Max(0,Age-traceLife+Fade+1);
    private float EchoScale=>speed*(1.85f/75)*ZenithGod.RiftGrowth;
    // End the backing strip behind the last exposed point. Keep the end
    // anchored to the measured stroke, including a fractional wall stop.
    private float PointScale=>Math.Min(EchoScale,laidLength/16);
    private float PointStart=>laidLength-8*PointScale;
    private float Shoulder=>Math.Max(0,PointStart-11*PointScale);
    private float RadiusAt(float along){
        if(along<=Shoulder)return TraceWidth*.5f;
        float u=(along-Shoulder)/(PointStart-Shoulder);
        return MathHelper.Lerp(TraceWidth*.5f,ZenithGod.EdgeHalf*PointScale,u);
    }
    // The last few native cells close onto the blade. The strip uses the
    // same stepped cross sections when drawn and when testing contact.
    private void Backing(int i,SpriteBatch b,Vector2 screen,Color color){
        float x=i*speed,stop=Math.Min(PointStart,(i+1)*speed);
        if(x>=stop)return;
        float flat=Math.Min(stop,Shoulder);
        void Span(float a,float z,float width){
            if(b==null)Line(AtTrace(a),AtTrace(z),width);
            else GodArt.Bar(b,AtTrace(a)-screen,AtTrace(z)-screen,width,color);
        }
        if(x<flat){Span(x,flat,TraceWidth);x=flat;}
        for(int j=1;x<stop&&j<=5;j++){
            float z=j==5?stop:Math.Min(stop,Shoulder+(PointStart-Shoulder)*(j*.2f));
            if(x>=z)continue;
            Span(x,z,2*MathF.Round(RadiusAt((x+z)*.5f)));x=z;
        }
    }
    // Anchor at the observed tip, even on the last partial step. The
    // enlarged guards can extend past the luminous centre strip.
    private bool Imprint(int i,out Vector2 center,out float scale){
        center=default;scale=0;
        if((i&1)==0||i<FirstLive||i>=laid)return false;
        float end=Math.Min(laidLength,(i+1)*speed);
        if(end-i*speed<speed*.88f)return false;
        scale=EchoScale;
        center=AtTrace(end-38.8f*scale);
        return true;
    }
    private bool ImprintHit(Rectangle box){
        // Never re-arm expired slices or extrapolate beyond a clipped stroke.
        float u=Vector2.Dot(box.TopLeft()+box.Size()*.5f-Projectile.Center,axis);
        float pad=(Math.Abs(axis.X)*box.Width+Math.Abs(axis.Y)*box.Height)*.5f;
        if(u+pad<FirstLive*speed||u-pad>laidLength)return false;
        for(int i=FirstLive|1;i<laid;i+=2)
            if(Imprint(i,out var center,out float scale)&&
                ZenithGod.MeetsSword(box,center,axis,scale,0))return true;
        return false;
    }

    private void StartTrace(ZenithGod a){
        traceLife=90+10*a.Tier;
        speed=a.ChargeSpeed;
        // Match the receiver's normalization of the transmitted velocity.
        axis=flight.SafeNormalize(Vector2.UnitX);
        laid=0;laidLength=0;
    }
    private void WriteTrace(BinaryWriter w){
        w.Write((byte)traceLife);w.Write(speed);w.Write((byte)laid);w.Write(laidLength);
    }
    private void ReadTrace(BinaryReader r){
        traceLife=r.ReadByte();speed=r.ReadSingle();laid=r.ReadByte();laidLength=r.ReadSingle();
        axis=flight.SafeNormalize(Vector2.UnitX);
    }
    private Vector2 AtTrace(float offset)=>Projectile.Center+axis*offset;
    private void AdvanceTrace(ZenithGod a){
        if(a.Terminal||a.Curtain||Phase!=a.Phase){Projectile.Kill();return;}
        // Use observed displacement, including a partial final step. A late
        // snapshot must not lay a line beyond the last real sword position.
        if(a.Rift&&laid<26&&Age<=28){
            float traveled=Vector2.Dot(a.NPC.Center-Projectile.Center,axis);
            float length=Math.Clamp(traveled,0,Math.Min(26,Age)*speed);
            if(length>laidLength){
                laidLength=length;
                laid=Math.Min(26,(int)MathF.Ceiling(length/speed-.0001f));
                if(SoulWorld.Host&&(laid==26||laid%6==0||!a.Dashing))Projectile.netUpdate=true;
            }
        }
        if(Age>=Math.Max(1,laid)+traceLife-1||Age>=31&&laid==0){Projectile.Kill();return;}
        if(FirstLive>=laid)return;
        for(int i=FirstLive;i<laid;i++)Backing(i,null,default,default);
        float from=Math.Max(FirstLive*speed,PointStart);
        float point=Math.Max(from,laidLength-2.8f*PointScale);
        if(from<point)Line(AtTrace(from),AtTrace(point),2*ZenithGod.EdgeHalf*PointScale);
        if(point<laidLength)Line(AtTrace(point),AtTrace(laidLength),2*ZenithGod.TipHalf*PointScale);
    }
    internal void PaintTrace(SpriteBatch b,Vector2 screen,bool quiet){
        var side=new Vector2(-axis.Y,axis.X);
        float angle=axis.ToRotation();
        var sea=new Color(36,172,191);
        var mint=new Color(121,255,241);
        for(int i=Math.Max(0,Age-traceLife);i<laid;i++){
            int life=traceLife+i-Age;
            float alpha=Math.Clamp(life/(float)Fade,0,1);
            float end=Math.Min(PointStart,(i+1)*speed);
            var from=AtTrace(i*speed)-screen;
            var to=AtTrace(end)-screen;
            float strength=life>Fade?1:.32f;
            bool body=end>i*speed;
            if(body)Backing(i,b,screen,sea*(.31f*alpha*strength));
            if(body&&life>Fade){
                for(int sign=-1;sign<=1;sign+=2){
                    var rim=side*(sign*(TraceWidth*.5f-2));
                    if(end<=Shoulder)GodArt.Bar(b,from+rim,to+rim,2,sea*.82f);
                    else {
                        float start=Math.Max(i*speed,Shoulder);
                        var join=AtTrace(start)-screen;
                        if(i*speed<start)GodArt.Bar(b,from+rim,join+rim,2,sea*.82f);
                        Vector2 Offset(float s)=>side*(sign*Math.Max(0,RadiusAt(s)-2));
                        GodArt.Bar(b,join+Offset(start),to+Offset(end),2,sea*.82f);
                    }
                }
                GodArt.Bar(b,from,to,4,mint*.85f);
            }
            if(Imprint(i,out var center,out float scale)){
                RiftArt.Blade(b,center-screen,angle,scale,Color.White*.8f,-1);
            }else {
                // An odd or clipped stroke may end between two imprints.
                // In that case borrow only the native top-right texels.
                if(i==laid-1&&laidLength>0){
                    float pointScale=PointScale;
                    var p=AtTrace(laidLength-38.8f*pointScale)-screen;
                    RiftArt.EchoPoint(b,p,angle,pointScale,Color.White*(.8f*alpha*strength));
                }
                if(body&&life<=Fade&&!quiet)
                    GodArt.Bar(b,from+side*6,to+side*2,2,mint*(.45f*alpha));
            }
        }
    }
}
