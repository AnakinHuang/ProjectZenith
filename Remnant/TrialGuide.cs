using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;
using static System.MathF;

namespace ProjectZenith.Common;

// Three authored pixel sizes, each with an ink, enamel and glint mask.
// One source texel maps to one canvas cell or two native world pixels.
[Autoload(Side=ModSide.Client)]
public sealed class TrialGuide : ModSystem {
    private static Texture2D marks;
    private static readonly Color Ink=new(34,25,61),Warm=new(255,189,98);
    private static readonly Rectangle[] cells=[new(0,0,8,8),new(0,10,12,12),new(0,24,18,16)];
    private static Texture2D Atlas(GraphicsDevice device){
        if(marks is {IsDisposed:false}&&marks.GraphicsDevice==device)return marks;
        marks?.Dispose();
        var layers=new byte[20*40];
        void Mask(int row,string[] half){
            var cell=cells[row];
            for(int y=0;y<half.Length;y++)for(int x=0;x<half[y].Length;x++){
                int layer=half[y][x]-'1';
                if(layer<0||layer>2)continue;
                layers[(cell.Y+y)*20+x]=(byte)(layer+1);
                layers[(cell.Bottom-y-1)*20+x]=(byte)(layer+1);
            }
        }
        Mask(0,[".11.....",".1211...","..13211.","11.13221"]);
        Mask(1,[".11.........",".1211.......","..13211.....","...132211...",".11.1323211.","122111333221"]);
        Mask(2,[".111..............",".12211............","..132211..........","...1323211........",
                ".11.13223211......",".121.112323211....","..111..112333211..","111223211123333221"]);
        // Inverse sample on whole cells before either canvas scales them.
        // Store a single quadrant, with a shared integral pivot for every tip.
        const int w=8*96,h=12*32;
        var pixels=new Color[w*h];
        for(int turn=0;turn<32;turn++){
            float angle=turn*(MathHelper.TwoPi/128);
            float c=Cos(angle),s=Sin(angle);
            for(int size=0;size<3;size++){
                var cell=cells[size];
                for(int y=0;y<32;y++)for(int x=0;x<32;x++){
                    float dx=x-20.5f,dy=y-20.5f;
                    int sx=(int)Floor(dx*c+dy*s)+cell.Width,sy=(int)Floor(-dx*s+dy*c)+cell.Height/2;
                    if((uint)sx>=cell.Width||(uint)sy>=cell.Height)continue;
                    int layer=layers[(cell.Y+sy)*20+sx]-1;
                    if(layer>=0)pixels[(size*128+(turn>>3)*32+y)*w+(turn&7)*96+layer*32+x]=Color.White;
                }
            }
        }
        var sheet=new Texture2D(device,w,h);
        try{sheet.SetData(pixels);}catch{sheet.Dispose();throw;}
        return marks=sheet;
    }
    public override void Unload(){
        var release=marks;marks=null;
        if(release!=null)Main.QueueMainThreadAction(release.Dispose);
    }
    internal static void Head(SpriteBatch b,Vector2 tip,Vector2 u,Color tint,int size=1){
        if(b==null||tint.A<6||u.LengthSquared()<.0001f)return;
        var sheet=Atlas(b.GraphicsDevice);
        int turn=(int)Round(u.ToRotation()*(128/MathHelper.TwoPi))&127;
        var rect=new Rectangle(0,size*128+((turn>>3)&3)*32,32,32);
        var pos=GodArt.Snap(tip);var pivot=new Vector2(21);
        float angle=(turn>>5)*MathHelper.PiOver2,a=tint.A/255f;
        var pale=Color.Lerp(tint,Color.White*a,.83f);
        for(int layer=0;layer<3;layer++){
            rect.X=(turn&7)*96+32*layer;
            var color=layer==0?Ink*(a*.86f):layer==1?tint:pale;
            b.Draw(sheet,pos,rect,color,angle,pivot,2,SpriteEffects.None,0);
        }
    }
    // Use screen-space world units after the actor transform, once.
    internal static void Sight(SpriteBatch b,Vector2 start,Vector2 end,Color tint,float alpha,bool cap=true){
        var ray=end-start;
        float length=ray.Length();
        if(b==null||length<4||alpha<=.015f)return;
        var u=ray/length;
        GodArt.Bar(b,start,end,4,Ink*(.46f*alpha));
        GodArt.Bar(b,start,end,2,tint*alpha);
        if(cap&&length>=38)Head(b,end,u,Color.Lerp(tint,Color.White,.16f)*Min(1,alpha*1.55f),0);
    }
    internal static void Route(SpriteBatch b,Vector2 p,Vector2 u,float span,float lockIn,int tick,bool dragon=false){
        if(b==null||span<10)return;
        var hue=Color.Lerp(new Color(247,95,118),Warm,lockIn);
        float gain=.36f+.60f*lockIn;
        var end=p+u*span;
        Sight(b,p,end,hue,gain*.78f,false);
        float gap=dragon?40:96;
        float drift=dragon?0:(tick%24)*1.5f;
        for(float i=(dragon?20:42)+drift;i<span-32;i+=gap){
            float fade=Min(1,Min((span-32-i)/18f,i/32));
            Head(b,p+u*i,u,Color.Lerp(hue,Color.White,.29f)*(gain*fade),dragon?0:1);
        }
        if(span>=36)Head(b,end,u,hue*gain,dragon?1:2);
    }

    // Only the locked, straight part of a wind-up receives an envelope.
    // It is a pair of boundaries, with no filled area and no gameplay state.
    internal static float RailPower(int left)=>left<=0||left>=16?0:
        MathHelper.SmoothStep(0,1,(16-left)/6f)*MathHelper.SmoothStep(0,1,left/5f);
    private static void Rail(SpriteBatch b,Vector2 world,Vector2 screen,Vector2 u,Vector2 offset,
            float from,float to,float power,Color hue){
        if(to-from<3||power<=.01f)return;
        var begin=world+offset+u*from;
        var end=world+offset+u*to;
        if(!TrialImpact.Clip(ref begin,ref end))return;
        var v=end-begin;
        float len=v.Length();
        if(len<3)return;
        var at=begin-screen;
        var glow=Color.Lerp(hue,Color.White,.58f);
        GodArt.Bar(b,at,end-screen,2,glow*(.23f*power));
        // The accent glides inside the true extent, never beyond either end.
        float w=Min(28,len*.33f),f=Math.Clamp(power,0,1);
        var mark=at+u*((len-w)*f);
        GodArt.Bar(b,mark,mark+u*w,2,glow*(.16f*power));
    }
    internal static Vector2 Support(Vector2 u,Vector2 half)=>
        new(-Math.Sign(u.Y)*half.X,Math.Sign(u.X)*half.Y);
    internal static void Lanes(SpriteBatch b,Vector2 world,Vector2 screen,Vector2 u,
            float travel,int left,Vector2 half,bool rift=false){
        float power=RailPower(left);
        if(b==null||power<=.01f||travel<110||ModContent.GetInstance<VortexDisplay>().DisableEffects)return;
        var side=new Vector2(-u.Y,u.X);
        var corner=Support(u,half);
        for(int sign=-1;sign<=1;sign+=2){
            if(!rift){
                // Tangent supports of the swept axis-aligned NPC rectangle.
                Rail(b,world,screen,u,corner*sign,0,travel,power,Warm);
                continue;
            }
            // Four swept sword bands share the collision constants.
            const float k=ZenithGod.RiftScale;
            var cool=new Color(98,235,236);
            void Band(float a,float z,float r)=>Rail(b,world,screen,u,side*(sign*r*k),a*k,z*k,power,cool);
            Band(-36,-23,ZenithGod.GripHalf);
            Band(-23,travel/k,ZenithGod.GuardHalf);
            Band(travel/k,travel/k+36,ZenithGod.EdgeHalf);
            Band(travel/k+36,travel/k+38.8f,ZenithGod.TipHalf);
        }
    }
}
