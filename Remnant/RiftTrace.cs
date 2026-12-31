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
    internal const float TraceWidth=30;

    private void StartTrace(ZenithGod a){
        traceLife=90+10*a.Tier;
        speed=a.ChargeSpeed;
        axis=a.Direction;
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
        for(int i=Math.Max(0,Age-traceLife+Fade+1);i<laid;i++){
            Line(AtTrace(i*speed),AtTrace(Math.Min(laidLength,(i+1)*speed)),TraceWidth);
        }
    }
    internal void PaintTrace(SpriteBatch b,Vector2 screen,bool quiet){
        var side=new Vector2(-axis.Y,axis.X);
        float angle=axis.ToRotation();
        var sea=new Color(36,172,191);
        var mint=new Color(121,255,241);
        for(int i=Math.Max(0,Age-traceLife);i<laid;i++){
            int life=traceLife+i-Age;
            float alpha=Math.Clamp(life/(float)Fade,0,1);
            float end=Math.Min(laidLength,(i+1)*speed);
            var from=AtTrace(i*speed)-screen;
            var to=AtTrace(end)-screen;
            float strength=life>Fade?1:.32f;
            GodArt.Bar(b,from,to,TraceWidth,sea*(.31f*alpha*strength));
            if(life>Fade){
                for(int sign=-1;sign<=1;sign+=2){
                    var rim=side*(sign*13);
                    GodArt.Bar(b,from+rim,to+rim,2,sea*.82f);
                }
                GodArt.Bar(b,from,to,4,mint*.85f);
            }
            if(i%2==1&&end-i*speed>=speed*.88f&&life>Fade){
                float scale=speed*1.85f/75;
                // Keep each sword tip in its own two-slice interval.
                var center=to-axis*(38.8f*scale);
                RiftArt.Blade(b,center,angle,scale,Color.White*.8f,-1);
            }else if(life<=Fade&&!quiet){
                GodArt.Bar(b,from+side*6,to+side*2,2,mint*(.45f*alpha));
            }
        }
    }
}
