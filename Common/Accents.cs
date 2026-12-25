using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;

namespace ProjectZenith.Common;

public sealed partial class CelestialRig
{
    // Match the seven-tick raise and let the orange recede with the double.
    public static float BlockHeat(int left) => left<=0 ? 0 :
        ZenithMotion.Ease((ZenithMotion.ParryTicks-left+1)/7f)*ZenithMotion.Ease(left/14f);

    // Hand the foreground to the real block as it rises. The class
    // anchor keeps its own clock even when the hands are fully occupied.
    internal static float GuardCover(int left) => left<=0 ? 0 :
        ZenithMotion.Ease((ZenithMotion.ParryTicks-left+1)/3f)*ZenithMotion.Ease(left/8f);

    private void ParrySparks(Vector2 at,Vector2 axis,float age,int side,int gravity)
    {
        if(age<2 || age>=24)return;
        float glint=ZenithMotion.Ease((age-2)/5)*(1-ZenithMotion.Ease((age-7)/9));
        if(glint>0) {
            var cross=new Vector2(-axis.Y,axis.X)*(side*gravity);
            // A short curved streak hugs the leading edge of First Fractal.
            var last=at-axis*15;
            for(int j=1;j<=6;j++) {
                float t=j/6f;
                var edge=at+axis*(t*36-15)+cross*(MathF.Sin(t*MathF.PI)*5);
                float f=glint*(1-.58f*MathF.Abs(2*t-1));
                ThreadOfFire(last,edge,3.3f,new Color(255,69,12,106)*(.6f*f));
                ThreadOfFire(last,edge,1.2f,new Color(255,215,103,213)*f);
                last=edge;
            }
        }
        float elapsed=age-7;
        if(elapsed<0)return;
        for(int j=0;j<8;j++) {
            float t=(elapsed-j%3)/(10+j%4*2f);
            if(t<0 || t>=1)continue;
            var v=V((j*2.4f-.7f).ToRotationVector2(),side,gravity);
            float a=1-ZenithMotion.Ease(t);
            var point=at+v*((7+1.7f*j)*(1-a)+4+8*t)+new Vector2(0,gravity*(11*t*t-6*t));
            var tone=Color.Lerp(new Color(255,222,126,242),new Color(255,71,16,135),t)*a;
            Ray(point,v,1.5f+a*(j%3+2),j%3==0?1.8f:1.1f,tone);
        }
    }

    // Fixed-cost, draw-only accents, projected onto the same side view as
    // the ring. No Dust allocation, updates, random state or server traffic.
    private void Motes(Piece ring,float time,int gravity,float power,bool nebula)
    {
        power*=ring.Tint.A/255f;
        if(power<.005f)return;
        float face=(ring.Tile-Halo)%8/7f;
        float side=(ring.Flip&SpriteEffects.FlipHorizontally)!=0 ? -1 : 1;
        int count=nebula?5:6;
        for(int i=0;i<count;i++) {
            float t=(time*(nebula?.68f:.52f)+i*.381966f)%1;
            float a=power*MathF.Sin(t*MathF.PI);
            if(a<.04f)continue;
            float theta=i*MathHelper.TwoPi/count+(nebula?1.9f*t:-.42f*t);
            float r=nebula?32-10*t:21+7*t;
            Vector2 Project(float x,float y) =>
                (new Vector2(x*side*(.78f+.22f*face),y*gravity)*ring.Scale).RotatedBy(ring.Angle);
            var xy=theta.ToRotationVector2()*r;
            var pos=ring.At+Project(xy.X,xy.Y+(nebula?0:4-9*t));
            if(nebula) {
                var tangent=Project(-xy.Y*.065f,xy.X*.065f);
                var hue=i%2==0 ? new Color(216,80,255,134) : new Color(255,95,180,147);
                Ray(pos-tangent,tangent,5.5f,2.3f,hue*(.46f*a));
                Ray(pos,tangent,3.6f,1.25f,hue*a);
                Ray(pos+tangent*.5f,Vector2.UnitY,1.8f,1.7f,new Color(255,210,255,224)*a);
            } else {
                var tone=i%3==0 ? new Color(255,218,111,211) : new Color(94,205,255,192);
                Ray(pos,Vector2.UnitY,2.7f,2.3f,tone*(a*.74f));
                if(i%2==0) {
                    float glint=a*a;
                    Ray(pos,Vector2.UnitX,1+3*glint,1,tone*glint);
                    Ray(pos,Vector2.UnitY,1+5*glint,1,new Color(235,252,255)*glint);
                }
            }
        }
    }
}

public sealed partial class CelestialArt
{
    // Reveal a higher tier in place with complementary integer crops. No
    // doubled armor silhouettes, lost opacity, or rotated/flipped seams.
    private static void Submit(List<DrawData> cache,DrawData draw,Piece part,float preview,bool socket=false,float weight=1)
    {
        if(cache==null) { Main.EntitySpriteDraw(draw); return; }
        if(part.Growth<=0 || !draw.sourceRect.HasValue) {
            if(part.SweepWeight>0f)Sweep(cache,draw,part,preview);
            else cache.Add(draw);
            return;
        }
        Rectangle src=draw.sourceRect.Value, next=src;
        int tile=part.Tile;
        if(socket)next.X+=src.Width;
        else if(tile==27) { /* The crystal's color carries its charge. */ }
        else if(tile>=CelestialRig.Halo && tile<CelestialRig.RadiantHalo)next.Y+=src.Height;
        else if(tile is >=0 and <16)next.X+=part.Palette==0 ? draw.texture.Width/8 : src.Width;
        else { cache.Add(draw); return; }

        int height=src.Height;
        int cut=height-Math.Clamp((int)MathF.Round(height*part.Growth),1,height-1);
        bool inverted=(part.Flip&SpriteEffects.FlipVertically)!=0;
        void Slice(Rectangle cell,int top,int rows,Color ink)
        {
            var slice=draw;
            slice.sourceRect=new Rectangle(cell.X,cell.Y+top,cell.Width,rows);
            slice.origin.Y-=inverted ? height-top-rows : top;
            slice.color=ink;
            if(part.SweepWeight>0f)Sweep(cache,slice,part,preview);
            else cache.Add(slice);
        }

        var fill=tile==27 ? Color.Lerp(draw.color,Color.White*weight,.63f+.28f*part.Growth) : draw.color;
        Slice(src,0,cut,draw.color);
        Slice(next,cut,height-cut,fill);
        // A faint rising edge, with a dark cap until actual readiness.
        float edge=MathF.Sin(part.Growth*MathF.PI)*(draw.color.A/255f);
        if(edge>.05f)Slice(next,cut,1,new Color(118,126,138,26)*edge);
    }
}
