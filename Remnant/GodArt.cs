using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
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
    public override void Load(){
        // The exact same coordinates are available on a headless server.
        using var r=new BinaryReader(new MemoryStream(Mod.GetFileBytes(Path+"Poses.bin")));
        frames=new DivineFrame[1335];
        Vector2 Read()=>new(r.ReadInt16(),r.ReadInt16());
        for(int i=0;i<frames.Length;i++){
            int sheet=r.ReadInt16();
            var rect=new Rectangle(r.ReadInt16(),r.ReadInt16(),r.ReadInt16(),r.ReadInt16());
            frames[i]=new(sheet,rect,-Read(),Read(),Read(),Read(),Read());
            if((uint)sheet>=8||rect.Width<=0||rect.Height<=0)throw new InvalidDataException("Sanctum atlas frame "+i);
        }
        if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Sanctum atlas version");
    }
    public override void Unload(){frames=null;}
    internal static DivineFrame Get(int frame)=>frames[frame];
    internal static int Pose(ZenithGod a)=>a.Blade&&a.Time<a.ClipEnd?
        a.Steel.Atlas:
        a.Move==GodMove.Prism?1326+a.Clock/4%8:722+a.Clock*2/3%192;
    internal static Vector2 Snap(Vector2 p)=>new(2*Round(p.X*.5f),2*Round(p.Y*.5f));
    internal static void Paste(SpriteBatch b,int index,Vector2 pos,int face,Color color,float scale=2,float angle=0){
        var f=frames[index];
        Texture2D tex=TexturePages.Pose(f.Page);
        var origin=f.Origin;
        if(face<0)origin.X=f.Box.Width-origin.X;
        b.Draw(tex,Snap(pos),f.Box,color,angle,origin,scale,face<0?SpriteEffects.FlipHorizontally:SpriteEffects.None,0);
    }
    internal static void Portrait(SpriteBatch b,Rectangle area,Color color){
        float size=Math.Min(area.Width/205f,area.Height/218f);
        Vector2 p=area.Center.ToVector2()+new Vector2(0,7*size);
        Paste(b,36,p,1,color,size);Paste(b,720,p,1,color,size);Paste(b,722,p,1,color,size);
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
    // One consumed plate. The visual clock may outlive the hit gate.
    // Source-space cracks and shards share the frame origin (46,79).
    private static void Shatter(SpriteBatch b,Vector2 p,int d,int left,bool quiet,bool reduced){
        int age=Math.Clamp(TrialAvatar.ParryLength-left,0,TrialAvatar.ParryLength);
        float rise=.22f+.78f*MathHelper.SmoothStep(0,1,(age+1)/7f);
        float power=rise*MathHelper.SmoothStep(1,.64f,(age-8)/18f);
        float u=Math.Clamp((age-40)/20f,0,1);
        if(quiet||age<40){
            float alpha=power*(1-MathHelper.SmoothStep(0,1,u));
            Paste(b,1294+Math.Min(age,31),p,d,Color.White*(alpha*.84f));
            Paste(b,1264+Math.Min(age,29),p,d,Color.White*alpha);
            if(quiet||age<29)return;
        }
        var sheet=FurySheet.Guards.Value;
        var flip=d<0?SpriteEffects.FlipHorizontally:SpriteEffects.None;
        var pivot=new Vector2(46,79);
        if(age<40){
            // The short central branches light up before the crack reaches the rim.
            float glow=(reduced?.42f:.70f)*MathHelper.SmoothStep(1,.34f,(age-36)/4f);
            for(int i=0;i<2;i++){
                float k=MathHelper.SmoothStep(0,1,(age-28-i*4)/4f);
                if(k>0)b.Draw(sheet,p,new Rectangle(288,i*144,92,141),Color.White*(glow*k),0,pivot,2,flip,0);
            }
            return;
        }
        // Each tile contains only its own wedge. At u=0 they reconstruct the
        // last intact pose exactly. Separation, rotation and gravity are local.
        float fade=power*(1-MathHelper.SmoothStep(0,1,u));
        if(fade<1f/255)return;
        float drift=reduced?.48f:1;
        for(int i=0;i<8;i++){
            float angle=(i+.5f)*MathHelper.PiOver4-.27f;
            float reach=(42+12*(i%3))*u*(2-u)*drift;
            var push=new Vector2(d*Cos(angle)*reach,Sin(angle)*reach+52*u*u*drift);
            float spin=(i%2==0?.32f:-.28f)*u*d*drift;
            b.Draw(sheet,Snap(p+push),new Rectangle(i%4*96,288+i/4*144,92,141),
                Color.White*fade,spin,pivot,2,flip,0);
        }
    }
    // In the recovery frames the baked cyan tail stops moving before
    // the tip does. Bridge only that last gap, behind the original steel.
    private static void FollowTip(SpriteBatch b,Vector2 p,BladePose pose){
        int frame=pose.Frame;
        if(frame is <61 or >66)return;
        float fade=(67-frame)/6f;
        var flip=new Vector2(pose.Face*2,2);
        var start=p+Get(pose.Atlas).Tip*flip;
        for(int n=frame;n>=61;n--){
            var end=p+Get(pose.Atlas-frame+n-1).Tip*flip;
            float taper=(frame-n+1f)/(frame-60);
            float opacity=fade*(.55f+.45f*taper);
            Bar(b,start,end,6+14*taper,new Color(56,191,208)*(.48f*opacity));
            Bar(b,start,end,2+6*taper,new Color(162,255,255)*(.93f*opacity));
            Bar(b,start,end,2,Color.White*opacity);
            start=end;
        }
    }
    // Pose7 contains the entire row. The third jewel is the pivot for
    // both facings. Clearance follows the action, never the charge count.
    internal static void StatusRow(SpriteBatch b,ZenithGod a,Vector2 p,float fade){
        int y=a.Blade&&a.Time<a.ClipEnd?(a.Move==GodMove.Counter?110:140):78;
        var row=p+new Vector2(0,y*2);
        int state=a.Plates+(a.Dodge?5:0);
        if(a.Furious){
            b.Draw(FurySheet.Slots.Value,Snap(row),new Rectangle(0,144+21*state,105,21),
                Color.White*fade,0,Get(1254).Origin,2,SpriteEffects.None,0);
        }else Paste(b,1254+state,row,1,Color.White*fade);
    }
    internal static void Draw(SpriteBatch b,ZenithGod a,Vector2 screen){
        Vector2 p=Snap(a.NPC.Center-screen);int d=a.Face,t=a.Clock;
        bool quiet=ModContent.GetInstance<VortexDisplay>().DisableEffects;
        if(a.Move==GodMove.Prism)PrismGuard.Draw(b,a,screen,quiet);
        float spent=a.Move==GodMove.Spent?Math.Clamp(a.Time/(float)ZenithGod.RecoveryTicks,0,1):0;
        float riseBack=MathHelper.SmoothStep(1,0,Math.Clamp((a.Time-ZenithGod.RecoilLead)/(float)ZenithGod.RecoilOverlap,0,1));
        float sag=Min(riseBack,spent*5);
        p.Y+=Round(4*sag)*2;
        bool blink=a.FirstRush&&a.Time<14;
        if(blink&&a.Time<10){
            var from=Snap(a.BlinkFrom-screen);
            if(!quiet)Paste(b,Pose(a),from,d,new Color(162,223,255)*(.38f*(1-a.Time/10f)));
            BlinkGate(b,from,a.Time/10f,false,quiet);
        }
        if(a.Rushing&&a.Time<a.Warn){
            float length=a.RunLength;
            int remaining=a.Warn-a.Time;
            TrialGuide.Lanes(b,a.NPC.Center,screen,a.Direction,a.ChargeTravel,remaining,a.NPC.Size*.5f,a.Rift);
            TrialGuide.Route(b,p,a.Direction,length,Math.Clamp(a.Time/(float)a.Warn,0,1),a.Time);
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
        if(a.Move==GodMove.Spent)ZenithArrival.Shock(b,p,d,a.Time,false,VortexDisplay.CurrentDetail);
        Paste(b,(72+t/2)%720,p,d,color*(a.Blade?.64f:1));
        Paste(b,a.Blade||a.Phased?721:720,p,d,color);
        int pose=Pose(a);
        if(!quiet&&a.Move==GodMove.Plus)FollowTip(b,p,a.Steel);
        float pulse=a.VortexCue;
        if(a.Phase>0&&!a.Curtain&&color.A>0){
            float gold=a.FlameGold,opacity=color.A/255f;
            // Overlap the authored banks on the same tick. A softer fade on
            // the lower layer keeps the centre lit as the taller flame grows.
            var cyan=gold<1?new FuryLight(t,false,opacity*(1-gold*gold),1,a.Phase==2||a.Terminal?1.20f:1):default;
            var gilt=gold>0?new FuryLight(t,true,opacity*gold,1):default;
            var hub=p+new Vector2(-4*d,-60);var mark=p+new Vector2(11*d-1,-84);
            if(gold<1)cyan.Seal(b,hub,mark,new Vector2(2.55f),0,d,2);
            if(gold>0)gilt.Seal(b,hub,mark,new Vector2(2.55f),0,d,2);
            Paste(b,pose,p,d,color);
            if(gold<1)cyan.God(b,p,pose,d,pulse);
            if(gold>0)gilt.God(b,p,pose,d,pulse);
        }else{
            Paste(b,pose,p,d,color);
            if(pulse>0)FurySheet.Glass(b,p,pose-722,d,pulse*(color.A/255f));
        }
        if(fusion>0)RiftArt.Draw(b,a,screen,quiet);
        if(blink)BlinkGate(b,p,a.Time/14f,true,quiet);
        if(a.Move==GodMove.Prism){
            // The prism is a persistent spell. Its shield never cracks on a timer.
            Paste(b,1294+t/3%32,p,d,Color.White*.84f);
            Paste(b,1264+t/2%30,p,d,Color.White);
        }else if(a.Flash>0&&fusion==0&&!a.Curtain&&!a.Terminal)
            Shatter(b,p,d,a.Flash,quiet,ModContent.GetInstance<VortexDisplay>().ReduceEffects);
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
            StatusRow(b,a,p,1-fusion);
        }else if(a.Move==GodMove.Spent){
            ZenithArrival.Shock(b,p,d,a.Time,true,VortexDisplay.CurrentDetail);
            if(a.Repelling)return;
            // Keep the six authored beats in sync with the entire vulnerable window.
            float tick=spent*60f;
            float readout=MathHelper.SmoothStep(1,0,Math.Clamp((a.Time-ZenithGod.RecoveryTicks+9)/9f,0,1));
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
                    Bar(b,v-Vector2.UnitX*w,v+Vector2.UnitX*w,2,rim*readout);
                    if(w>2)Bar(b,v-Vector2.UnitX*(w-2),v+Vector2.UnitX*(w-2),2,
                        Color.Lerp(new Color(86,96,126),j<0?Color.White:ice,glow)*readout);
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
    private void VortexPinwheel(SpriteBatch b,Vector2 p,bool live,bool quiet){
        var axis=flight.SafeNormalize(Vector2.UnitX);
        bool trail=!quiet&&!ModContent.GetInstance<VortexDisplay>().ReduceEffects;
        float rise=Math.Clamp(Age/12f,0,1);
        float spin=Age*.145f;
        float radius=StarCore*.5f;
        Color shade=new(20,46,89);
        Color light=live?Color.White:Cyan;
        if(trail&&live){
            GodArt.Bar(b,p-axis*14,p-axis*30,6,Cyan*.58f);
            GodArt.Bar(b,p-axis*30,p-axis*44,4,Violet*.33f);
        }
        // Three curved vanes frame the lit centre. The tips and wake do
        // not extend the contact area. Keep a dark lip on bright skies.
        for(int j=0;j<3;j++){
            float angle=spin+j*MathHelper.TwoPi/3;
            var tip=p+angle.ToRotationVector2()*(14+8*rise);
            var knee=p+(angle-.78f).ToRotationVector2()*radius;
            var root=p+(angle-1.22f).ToRotationVector2()*6;
            GodArt.Bar(b,root,knee,10,shade);
            GodArt.Bar(b,knee,tip,8,shade);
            GodArt.Bar(b,root,knee,6,Violet);
            GodArt.Bar(b,knee,tip,4,Cyan);
        }
        GodArt.Ring(b,p,radius-4,8,shade,-spin,6);
        GodArt.Ring(b,p,radius-4,4,Cyan,-spin,6);
        GodArt.Bar(b,p-axis*5,p+axis*5,8,light);
        if(!live)TrialGuide.Head(b,p+axis*26,axis,Cyan*.86f,0);
    }
    internal bool Paint(SpriteBatch b,Vector2 screen,ZenithGod a){
        Vector2 p=Projectile.Center-screen;
        bool quiet=ModContent.GetInstance<VortexDisplay>().DisableEffects;
        bool live=Bright(a);
        if(Style==GodShot.Trace){PaintTrace(b,screen,quiet);return false;}
        if(Style==GodShot.Well){Void(b,p,quiet);return false;}
        if(Style==GodShot.Dragon){
            if(links!=null)RiteArt.Drake(b,Projectile.Center,screen,links,Projectile.rotation,Age,
                DuelField.Limit(Projectile.Center,Projectile.rotation.ToRotationVector2(),780*a.Anger,50),DragonContact.Scale,true);
            return false;
        }
        if(Style==GodShot.Sword){
            Vector2 axis=flight.SafeNormalize(Vector2.UnitY);
            if(!live){
                float reach=DuelField.Limit(Projectile.Center,axis,520);
                TrialGuide.Sight(b,p,p+axis*reach,Cyan,.62f,!FanBlade);
                if(FanBlade){
                    // Show the committed rays without stacking five hilts on the caster.
                    Vector2 tip=p+axis*Min(reach,51+2*(20+Age));
                    if(reach>18)TrialGuide.Head(b,tip,axis,Cyan);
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
        if(VortexStar){VortexPinwheel(b,p,live,quiet);return false;}
        if(Style==GodShot.Star){
            var dir=flight.SafeNormalize(Vector2.UnitX);
            for(int j=0;j<3;j++){
                float theta=Age*.18f+j*MathHelper.TwoPi/3;
                var tip=p+theta.ToRotationVector2()*15;
                GodArt.Bar(b,tip,p+(theta-.97f).ToRotationVector2()*9,4,Cyan);
                GodArt.Bar(b,p+(theta-.97f).ToRotationVector2()*9,p,4,Violet);
            }
            GodArt.Bar(b,p,p-dir*24,4,Cyan*.55f);
            if(!live)TrialGuide.Head(b,p+dir*24,dir,Cyan*.78f,0);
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
        if(b==Main.spriteBatch&&Priming(a)){
            foreach(var e in PrimeCross(a,out var opacity)){
                bool gold=e.Tint==2;
                DirectWave(b,e.A-screen,e.B-screen,e.Width,gold?Gold:Cyan,false,quiet,gold?opacity.X:opacity.Y);
            }
            return false;
        }
        if(Style==GodShot.Edge&&(!HasWave(a)||b!=Main.spriteBatch))return false;
        if(Style is not (GodShot.Edge or GodShot.Rays))return false;
        for(int i=Style==GodShot.Edge?arcStart:0;i<shape.Count;i++){
            var e=shape[i];
            Vector2 u=e.A-screen,v=e.B-screen;
            Color tone=Style==GodShot.Rays?Main.hslToRgb((Age*.005f+e.Tint*.125f)%1,.82f,.67f):
                e.Tint==2?Gold:Cyan;
            if(Style==GodShot.Edge){
                float f=live?1:Math.Clamp((WaveEnd-Steel(a).Wave)/14f,0,1)*.39f;
                DirectWave(b,u,v,e.Width,tone,live,quiet,f);
                continue;
            }
            if(!live){
                TrialGuide.Sight(b,u,v,tone,.9f,false);
                GodArt.Bar(b,u,v,e.Width,tone*.16f);
            }else{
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
                            if(len-f>=14)TrialGuide.Head(b,mark+d*12,d,color*.83f,0);
                        }
                    }
                }
                GodArt.Ring(b,u+d*8,14,6,Color.White,Age*.11f,4);
            }
        }
        return false;
    }
}
