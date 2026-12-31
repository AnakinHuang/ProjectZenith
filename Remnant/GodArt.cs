using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ID;
using Terraria.GameContent;
using Terraria.ModLoader;
using static System.MathF;
namespace ProjectZenith.Common;

internal readonly record struct DivineFrame(int Page,Rectangle Box,Vector2 Origin,Vector2 Hilt,Vector2 Tip,Vector2 Other,Vector2 End);
public sealed class GodArt:ModSystem {
    private const string Path="Remnant/Sanctum/";
    private static DivineFrame[] frames;
    private static Texture2D[] sheets;
    public override void Load(){
        // The exact same coordinates are available on a headless server.
        using var r=new BinaryReader(new MemoryStream(Mod.GetFileBytes(Path+"Poses.bin")));
        frames=new DivineFrame[1335];sheets=new Texture2D[8];
        Vector2 Read()=>new(r.ReadInt16(),r.ReadInt16());
        for(int i=0;i<frames.Length;i++){
            int sheet=r.ReadInt16();
            var rect=new Rectangle(r.ReadInt16(),r.ReadInt16(),r.ReadInt16(),r.ReadInt16());
            frames[i]=new(sheet,rect,-Read(),Read(),Read(),Read(),Read());
            if((uint)sheet>=sheets.Length||rect.Width<=0||rect.Height<=0)throw new InvalidDataException("Sanctum atlas frame "+i);
        }
        if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Sanctum atlas version");
    }
    public override void Unload(){frames=null;sheets=null;}
    internal static DivineFrame Get(int frame)=>frames[frame];
    internal static int Pose(ZenithGod a)=>a.Blade&&a.Time<a.ClipEnd?
        a.Steel.Atlas:
        a.Move==GodMove.Prism?1326+a.Clock/4%8:722+a.Clock*2/3%192;
    internal static Vector2 Snap(Vector2 p)=>new(2*Round(p.X*.5f),2*Round(p.Y*.5f));
    internal static void Paste(SpriteBatch b,int index,Vector2 pos,int face,Color color,float scale=2,float angle=0){
        var f=frames[index];
        Texture2D tex=sheets[f.Page]??=ModContent.Request<Texture2D>("ProjectZenith/"+Path+"Pose"+f.Page,AssetRequestMode.ImmediateLoad).Value;
        var origin=f.Origin;
        if(face<0)origin.X=f.Box.Width-origin.X;
        b.Draw(tex,Snap(pos),f.Box,color,angle,origin,scale,face<0?SpriteEffects.FlipHorizontally:SpriteEffects.None,0);
    }
    internal static void Portrait(SpriteBatch b,Rectangle area,Color color){
        float size=Math.Min(area.Width/205f,area.Height/218f);
        Vector2 p=area.Center.ToVector2()+new Vector2(0,7*size);
        foreach(int i in new[]{36,720,722})Paste(b,i,p,1,color,size);
    }
    internal static void Bar(SpriteBatch b,Vector2 a,Vector2 z,float width,Color tint){
        a=Snap(a);z=Snap(z);var d=z-a;
        if(d.LengthSquared()<1)return;
        b.Draw(TextureAssets.MagicPixel.Value,a,new Rectangle(0,0,1,1),tint,d.ToRotation(),new Vector2(0,.5f),
            new Vector2(d.Length()+1,Math.Max(2,2*Round(width*.5f))),SpriteEffects.None,0);
    }
    internal static void Ring(SpriteBatch b,Vector2 v,float r,float width,Color tint,float rotate=0,int n=72){
        var start=v+rotate.ToRotationVector2()*r;
        for(int j=1;j<=n;j++){
            var end=v+(rotate+MathHelper.TwoPi*j/n).ToRotationVector2()*r;
            Bar(b,start,end,width,tint);start=end;
        }
    }
    private static void Lens(SpriteBatch b,Vector2 at,Vector2 u,Color tint,int tick,int k){
        // Faceted PZ lens. Its white tip and the start of the ray share a socket.
        var v=new Vector2(-u.Y,u.X);
        var hue=Main.hslToRgb((tick*.005f+k*.125f)%1,.83f,.68f);
        for(int j=-8;j<=8;j++){
            float depth=8-Math.Abs(j);
            var p=at+j*2*u;
            Bar(b,p-v*(depth*1.4f+2),p+v*(depth*1.4f+2),4,new Color(27,23,68));
            Bar(b,p-v*(depth*1.4f),p+v*(depth*1.4f),2,j<0?new Color(119,106,184):Color.Lerp(hue,tint,.52f));
            Bar(b,p-v*depth,p,2,Color.Lerp(hue,tint,.19f));
        }
        Bar(b,at-u*16,at+u*14,4,tint);
        Bar(b,at-v*11,at+u*15,2,tint);
    }
    internal static void BlinkGate(SpriteBatch b,Vector2 at,float t,bool arrival,bool quiet){
        float gain=arrival?Math.Clamp(1-Abs(t-.28f)*1.39f,0,1):1-t;
        var light=Color.Lerp(new Color(66,219,255),new Color(245,236,255),gain)*gain;
        float radius=arrival?20+78*t:98-75*t;
        Ring(b,at,radius,4,light*.84f,t*.5f,32);
        for(int i=0;i<8;i++){
            float angle=i*MathHelper.PiOver4;
            Vector2 u=angle.ToRotationVector2();
            float r=i%2==1?38:i%4==0?84:140;
            Bar(b,at+u*6,at+u*r*gain,4,light);
            if(!quiet){
                Bar(b,at+u*radius,at+u*(radius+19),4,new Color(255,195,115)*gain);
                Bar(b,at+u*8,at+u*(r*.6f*gain),8,light*.4f);
            }
        }
        Bar(b,at-Vector2.UnitY*32*gain,at+Vector2.UnitY*32*gain,10,Color.White*(gain*.86f));
    }
    internal static void Draw(SpriteBatch b,ZenithGod a,Vector2 screen){
        Vector2 p=Snap(a.NPC.Center-screen);int d=a.Face,t=a.Clock;
        bool quiet=ModContent.GetInstance<VortexDisplay>().DisableEffects;
        if(a.Move==GodMove.Prism)PrismGuard.Draw(b,a,screen,quiet);
        float spent=a.Move==GodMove.Spent?Math.Clamp(a.Time/60f,0,1):0;
        float sag=Min(1,Min(spent*5,(1-spent)*4));
        p.Y+=Round(4*sag)*2;
        bool blink=a.FirstRush&&a.Time<14;
        if(blink&&a.Time<10){
            var from=Snap(a.BlinkFrom-screen);
            if(!quiet)Paste(b,Pose(a),from,d,new Color(162,223,255)*(.38f*(1-a.Time/10f)));
            BlinkGate(b,from,a.Time/10f,false,quiet);
        }
        if(a.Rushing&&a.Time<a.Warn){
            float length=a.RunLength;
            Bar(b,p,p+a.Direction*length,4,new Color(255,148,96)*.86f);
            for(int i=86;i<length-24;i+=76){
                var mid=p+a.Direction*i;
                for(int side=-1;side<=1;side+=2)Bar(b,mid,mid-a.Direction.RotatedBy(side*.6f)*14,4,Color.White);
            }
            Ring(b,p,96-40*a.Time/(float)a.Warn,4,new(248,204,124),0,12);
        }
        var color=a.Phased?new Color(117,216,255)*.44f:Color.Lerp(Color.White,new Color(191,207,235),sag);
        if(a.Sheltered){
            float blend=Math.Clamp(Min(a.VeilAge/5f,a.VeilLeft/9f),0,1);
            color=Color.Lerp(Color.White,new Color(127,202,255)*.54f,blend);
        }
        if(blink)color*=.42f+.58f*Math.Clamp(a.Time/9f,0,1);
        float fusion=a.RiftMix;
        if(a.Rift)color*=1-fusion;
        if(a.Dashing&&!a.Rift||a.Wake)for(int i=DashMemory.Count;i>0;i--){
            if(!DashMemory.Sample(a.NPC,a.ShadowAge,i,out var ghost))continue;
            var center=Snap(ghost-screen);
            Paste(b,Pose(a),center,d,new Color(109,232,255)*(.54f-.105f*i));
            Ring(b,center,14,3,new Color(171,250,255)*.86f,0,8);
        }
        if(!quiet&&a.Phased&&!a.Dashing&&!a.Retreating&&fusion==0&&(!a.Sheltered||a.NPC.velocity.LengthSquared()>=36))for(int i=3;i>0;i--)
            Paste(b,Pose(a),p-a.NPC.velocity*1.5f*i,d,new Color(87,237,247)*(.24f-.05f*i));
        Paste(b,(72+t/2)%720,p,d,color*(a.Blade?.64f:1));
        Paste(b,a.Blade||a.Phased?721:720,p,d,color);
        Paste(b,Pose(a),p,d,color);
        if(fusion>0)RiftArt.Draw(b,a,screen,quiet);
        if(blink)BlinkGate(b,p,a.Time/14f,true,quiet);
        if(a.Flash>0&&fusion==0||a.Move==GodMove.Prism){
            int at=a.Move==GodMove.Prism?t/3%32:12-a.Flash;
            Paste(b,1294+at,p,d,Color.White*.84f);
            Paste(b,1264+t/2%30,p,d,Color.White);
        }
        if(a.Move==GodMove.Prism){
            float rise=Math.Clamp(a.Time/44f,0,1);
            for(int i=0;i<8;i++){
                float turn=a.Time<45?0:MathHelper.SmoothStep(0,a.Direction.ToRotation(),Math.Clamp((a.Time-45)/6f,0,1));
                var axis=a.Time<51?(MathHelper.PiOver4*i+turn).ToRotationVector2():a.Axis(i);
                var hand=p+axis*(58+32*rise);bool real=i%4==0;
                var light=real?Color.White:new Color(151,229,255)*.83f;
                Bar(b,p+axis*57,hand,real?14:8,light*.50f);
                Paste(b,1334,hand,1,light,2,axis.ToRotation());
                Lens(b,hand+axis*19,axis,light,t,i);
            }
            Ring(b,p,118,2,new Color(165,241,255)*.6f,t*.01f,32);
        }else if(!a.Terminal&&!a.Curtain){
            int y=a.Blade&&a.Time<a.ClipEnd?(a.Move==GodMove.Counter?110:140):78;
            var row=p+new Vector2(0,y*2);
            if(a.Furious)a.furyMark.Draw(b,row,t,30,true,true);
            else Paste(b,1254+a.Plates+(a.Dodge?5:0),row,1,Color.White*(1-fusion));
        }else if(a.Move==GodMove.Spent){
            // Six ten-tick facets, emptied from the outside in. Purely visual.
            int tick=Math.Clamp(a.Time,0,59);
            var ice=new Color(161,236,255);
            var rim=new Color(41,42,78);
            if(!quiet){
                if(tick<24)Ring(b,p,88+3*tick,4,ice*(1-tick/24f));
                for(int k=0;k<8;k++){
                    float f=(tick-3*k)/39f;
                    if(f<0||f>=1)continue;
                    var at=Snap(p+new Vector2((k%2==0?1:-1)*(54+18*(k/2)+f*16),-72+12*(k%3)+168*f*f));
                    float glint=Min(1,Min(f*6,(1-f)*4));
                    Bar(b,at-Vector2.UnitY*(10+f*12),at,4,ice*(glint*.46f));
                    Bar(b,at-Vector2.UnitY*4,at+Vector2.UnitY*6,4,Color.White*glint);
                    Bar(b,at-Vector2.UnitX*4,at+Vector2.UnitX*4,2,ice*glint);
                }
            }
            for(int k=0;k<6;k++){
                int n=k%2==0?k/2:5-k/2;
                var at=p+new Vector2((2*n-5)*9,144);
                float glow=Math.Clamp((10*(k+1)-tick)/5f,0,1);
                for(int j=-3;j<=3;j++){
                    float w=8-2*Abs(j);
                    var v=at+Vector2.UnitY*(2*j);
                    Bar(b,v-Vector2.UnitX*w,v+Vector2.UnitX*w,2,rim);
                    if(w>2)Bar(b,v-Vector2.UnitX*(w-2),v+Vector2.UnitX*(w-2),2,
                        Color.Lerp(new Color(86,96,126),j<0?Color.White:ice,glow));
                }
            }
        }
    }
}

public sealed partial class GodStrike {
    private static readonly Color Cyan=new(93,245,245),Gold=new(255,196,96),Violet=new(203,151,255);
    private void Void(SpriteBatch b,Vector2 p,bool quiet){
        float r=Size,strength=Age>=Detonation?Math.Clamp(1-(Age-Detonation-8)/18f,0,1):1;
        if(r<2)return;
        // Scanlines have the same radius as the circular collision test.
        for(int y=-(int)r;y<r;y+=8){
            float x=Sqrt(Max(0,r*r-y*y));
            GodArt.Bar(b,p+new Vector2(-x,y),p+new Vector2(x,y),8,
                (Age>=Detonation?Violet*.46f:new Color(8,3,34)*.47f)*strength);
        }
        if(Age<Grow)GodArt.Ring(b,p,Radius,2,Violet*.46f,0,96);
        RiteArt.Singularity(b,Projectile.Center,p,8,Age,Detonation);
    }
    public override bool PreDraw(ref Color light){
        var a=Owner;
        if(a==null)return false;
        if(!GodCanvas.Presented)Paint(Main.spriteBatch,Main.screenPosition,a);
        return false;
    }
    internal bool Paint(SpriteBatch b,Vector2 screen,ZenithGod a){
        Vector2 p=Projectile.Center-screen;
        bool quiet=ModContent.GetInstance<VortexDisplay>().DisableEffects;
        bool live=Bright(a);
        if(Style==GodShot.Trace){PaintTrace(b,screen,quiet);return false;}
        if(Style==GodShot.Well){Void(b,p,quiet);return false;}
        if(Style==GodShot.Dragon){
            if(links!=null)RiteArt.Drake(b,Projectile.Center,screen,links,Projectile.rotation,Age,
                DuelField.Limit(Projectile.Center,Projectile.rotation.ToRotationVector2(),780,50),1.75f);
            return false;
        }
        if(Style==GodShot.Sword){
            Vector2 axis=flight.SafeNormalize(Vector2.UnitY);
            if(!live){
                float reach=DuelField.Limit(Projectile.Center,axis,520);
                GodArt.Bar(b,p,p+axis*reach,2,Cyan*.62f);
                if(FanBlade){
                    // Show the committed rays without stacking five hilts on the caster.
                    Vector2 across=new(-axis.Y,axis.X);
                    Vector2 tip=p+axis*Min(reach,51+2*(20+Age));
                    if(reach>18){
                        GodArt.Bar(b,tip,tip-axis*14+across*7,4,Cyan);
                        GodArt.Bar(b,tip,tip-axis*14-across*7,4,Cyan);
                        GodArt.Bar(b,tip,tip-axis*6,2,Color.White);
                    }
                    return false;
                }
                GodArt.Ring(b,p,10+Math.Min(16,-Age)*.52f,2,Cyan*.85f,Age*.05f,8);
            }else if(!quiet){
                GodArt.Bar(b,p-axis*90,p-axis*142,4,Cyan*.42f);
                GodArt.Bar(b,p-axis*32,p-axis*110,6,Violet*.47f);
            }
            float fade=FanBlade?Min(1,Age*.15f):live?1f:.68f;
            RiteArt.FlyingSword(b,Weapon,p,axis,Color.White*fade,1);
            GodArt.Bar(b,p-axis*6,p+axis*6,live?6:2,Color.White);
            return false;
        }
        if(Style==GodShot.Lash){DrawChain(b,screen,live,quiet);return false;}
        if(Style==GodShot.Echo){
            RiteArt.EchoShade(b,EchoWeapon,p,EchoAxis,After,quiet);
            DrawEchoCut(b,p,live,quiet);return false;
        }
        if(Style==GodShot.Star){
            var dir=flight.SafeNormalize(Vector2.UnitX);
            for(int j=0;j<3;j++){
                float theta=Age*.18f+j*MathHelper.TwoPi/3;
                var tip=p+theta.ToRotationVector2()*15;
                GodArt.Bar(b,tip,p+(theta-.97f).ToRotationVector2()*9,4,Cyan);
                GodArt.Bar(b,p+(theta-.97f).ToRotationVector2()*9,p,4,Violet);
            }
            GodArt.Bar(b,p,p-dir*24,4,Cyan*.55f);
            GodArt.Ring(b,p,6,6,live?Color.White:Cyan,Age*.05f,4);
            return false;
        }
        // The atlas already includes both blades and the moving trails. During
        // the close swing, collision segments are never part of the picture.
        if(Double){
            var pose=Steel(a);
            if(pose.Time<pose.End){
                float alpha=Math.Clamp((pose.End-pose.Time)/20f,0,1)*Math.Clamp((pose.Time+1)/6f,0,1);
                // Only the silhouette and its own hand weapons persist here.
                // The ten swords, charge counters and boss bar follow the real actor.
                GodArt.Paste(b,721,p,pose.Face,new Color(119,210,255)*(.51f*alpha));
                GodArt.Paste(b,pose.Atlas,p,pose.Face,new Color(179,244,255)*(.68f*alpha));
                if(!quiet&&pose.Time<10)
                    GodArt.BlinkGate(b,GodArt.Snap(p),pose.Time/10f,false,false);
            }
        }
        if(Style==GodShot.Edge&&(!HasWave(a)||b!=Main.spriteBatch))return false;
        if(Style is not (GodShot.Edge or GodShot.Rays))return false;
        for(int i=Style==GodShot.Edge?arcStart:0;i<shape.Count;i++){
            var e=shape[i];
            Vector2 u=e.A-screen,v=e.B-screen;
            Color tone=Style==GodShot.Rays?Main.hslToRgb((Age*.005f+e.Tint*.125f)%1,.82f,.67f):
                e.Tint==2?Gold:Cyan;
            if(!live){
                if(Style==GodShot.Edge){
                    float f=Math.Clamp((WaveEnd-Steel(a).Wave)/14f,0,1);
                    GodArt.Bar(b,u,v,6,tone*(f*.52f));
                }else{
                    GodArt.Bar(b,u,v,4,tone*.9f);
                    if(Style==GodShot.Rays)GodArt.Bar(b,u,v,e.Width,tone*.16f);
                }
            }else{
                if(Style==GodShot.Rays){
                    var d=(v-u).SafeNormalize(Vector2.UnitX);Vector2 side=new(-d.Y,d.X);
                    float len=Vector2.Distance(u,v);
                    var color=Color.Lerp(tone,Color.White,.48f);
                    GodArt.Bar(b,u,v,78,tone*.57f);
                    GodArt.Bar(b,u,v,60,tone*.82f);
                    GodArt.Bar(b,u,v,38,color);
                    GodArt.Bar(b,u,v,20,Color.White);
                    if(!quiet){
                        for(int j=-1;j<=1;j+=2){
                            GodArt.Bar(b,u+side*j*34,v+side*j*34,2,color*.92f);
                            for(float f=(Age*12+e.Tint*41+53*j+160)%160;f<len;f+=160){
                                Vector2 mark=u+d*f+side*(j*26);
                                GodArt.Bar(b,mark,mark+d*Min(49,len-f),4,Color.White*.8f);
                                GodArt.Bar(b,mark-side*j*6,mark+d*Min(12,len-f),3,Color.White*.83f);
                            }
                        }
                    }
                    GodArt.Ring(b,u+d*8,14,6,Color.White,Age*.11f,4);
                    continue;
                }
                if(!quiet)GodArt.Bar(b,u,v,e.Width*1.38f,tone*.28f);
                GodArt.Bar(b,u,v,e.Width,tone*.84f);
                GodArt.Bar(b,u,v,e.Width*.38f,Color.White*.96f);
            }
        }
        return false;
    }
}