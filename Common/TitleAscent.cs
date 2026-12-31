using System;
using Terraria;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static System.MathF;
using static Microsoft.Xna.Framework.Graphics.SpriteEffects;

namespace ProjectZenith.Common;

public sealed partial class CelestialRig {
    // A settled ascent uses the same joints, weapon and seam sockets as Back.
    // It doesn't query a local player, trigger a cast or select an equipment slot.
    internal void TitleRing(ArmorForm style,float time){
        Parts.Clear();
        var ring=new Piece(RadiantHalo+7,Vector2.Zero,Vector2.One,0,None,Color.White);
        switch(style){
            case ArmorForm.Solar:
                // Loop the parry corona without repeating its entrance flash.
                int age=(int)(10+8*Sin(time*4));
                Eclipse(ring,ZenithMotion.ParryTicks-age,default,.97f,1);
                break;
            case ArmorForm.Nebula:
                Add(Hexagram,Vector2.Zero,1,.28f*time,.91f+.08f*Cos(time*4));
                break;
            case ArmorForm.Stardust: Constellation(ring,time,default,1);break;
            case ArmorForm.Empyrean:
                Orbit(ring,time,new RogueView(1,1,true,0,0,Vector2.UnitX,null),0);
                break;
        }
    }
    internal void TitleSmoke(float time,bool spirit){
        Parts.Clear();
        Cinders(Vector2.Zero,1,1,time,.72f,spirit,1);
    }
    internal void RiseForTitle(int tier,float clock,in WingMotion flight,ArmorForm form){
        Parts.Clear();
        // Register the upper body and hands separately. The raised hilt
        // stays still when the torso settles behind the wearer.
        float lift=7/(TitleScene.SpiritScale*ApparitionScale);
        Body(Vector2.Zero,1,1,tier,clock,ApparitionScale,0,new Vector2(-3,RestHiltY-lift),
            MathHelper.PiOver2,.825f,false,.95f,0,flight.Aerial.HeadLift);
        var light=PlateAura(flight,0,default,0,0,0,form,out _);
        SpiritLights(0,1,1,clock,light,.95f);
    }
}

internal sealed partial class TitleScene {
    // Workshop reference crop (212 x 226). All five forms share this registration:
    // the sword hand is behind the wearer's crown, the belt behind the vambrace.
    internal static readonly Vector2 IconHub=new(110,62),IconShoulder=new(110.75f,110),
        IconWearer=new(134,150.5f),IconHilt=new(143,163);
    private static readonly Vector2 IconCenter=new(98,110);
    internal const float IconScale=.78f,PlayerScale=1.4f,SpiritScale=1.6f;
    private static WingMotion FlightPose(){
        var m=new WingMotion{Facing=1,Air=1,LiftAge=16,LiftSign=-1};
        for(int i=0;i<AerialPose.ClimbLength;i++)m.Aerial.Advance(false,true,0,0);
        return m;
    }
    internal static readonly WingMotion AscentPose=FlightPose();
    private Rectangle Part(int x,int y,int w,int h)=>new(224*cue.Face+x,208*(cue.Form-1)+y,w,h);

    // Streaks use an integer step tied to the material pixel, without
    // snapping the character's translation or the subpixel flight timing.
    private void Dashlet(Vector2 pos,float length,float weight,Color color,bool trail){
        int step=Math.Max(1,(int)Round(s*IconScale*1.18f));
        int Count(float n)=>Math.Max(1,(int)Round(n/step));
        Vector2 p=new(Round(pos.X/step)*step,Round(pos.Y/step)*step);
        int span=Count(length);
        void Ink(int x,int y,int w,int h,Color c){
            b.Draw(sheet,p+new Vector2(x,y)*step,new Rectangle(1344,1114,1,1),c,0,
                Vector2.Zero,new Vector2(w,h)*step,None,0);
        }
        Ink(0,0,1,span,Add(color,.8f*weight));
        if(span>2){
            Ink(0,0,1,Math.Max(1,span/3),Add(Color.White,.37f*weight));
            Ink(0,span+1,1,1,Add(color,.51f*weight));
        }
        if(trail&&span>1)Ink(-1,1,3,1,Add(color,weight*.47f));
    }
    private void Wind(Vector2 at,Color color,float drive){
        for(int i=0;i<40;i++){
            float z=Noise(6*i+60);
            float a=Frac(Noise(6*i+61)+t*(.45f+.82f*z));
            float dx=(i%2==0?-1:1)*(24+62*Noise(6*i+62));
            float f=Sin(a*PI);
            Vector2 p=at+new Vector2(dx+Sin(6*a+i)*2,260*a-121)*s;
            float length=s*(2+10*drive)*(.62f+z);
            Color c=Color.Lerp(color,Color.White,Noise(6*i+63)*.67f);
            Dashlet(p,length,(.18f+z*.37f)*f*f,c,i%6==0);
        }
    }
    // Use the local texel centres of the linked armor cell. Do not snap
    // the whole character to a window grid, or stretch a single pixel.
    private Texture2D glints;
    private void SuitGlint(Vector2 origin,Vector2 at,float unit,int cell,Color ink,float intensity){
        if(intensity<.02f)return;
        var u=(at-origin)/unit;
        var p=origin+new Vector2(Floor(u.X)+.5f,Floor(u.Y)+.5f)*unit;
        var tex=glints??=Load("Art/TitleGlint");
        var root=new Vector2(20.5f);
        b.Draw(tex,p,new Rectangle(cell*40,0,40,40),Add(ink,intensity),0,root,unit,None,0);
        b.Draw(tex,p,new Rectangle(cell*40,40,40,40),Add(Color.White,intensity),0,root,unit,None,0);
    }
    private void Climb(Vector2 at,Color color,float drive){
        float px=s*IconScale;
        Vector2 root=RoundPoint(at-IconCenter*px);
        Vector2 hub=root+IconHub*px,ally=root+IconShoulder*px,player=root+IconWearer*px;
        float rack=px*SpiritScale;
        // Regalia positions its own hub. Remove that transform once.
        var mount=CelestialRig.HaloCenter(AscentPose,t,0,0,false);
        RiteArt.Regalia(b,cue.Face,hub-mount*rack,rack,Color.White,t,AscentPose,cue.Rank>=5,1,cue.Form);
        Motif(hub,rack);
        Shields(hub,rack,color);
        Apparition(ally,Ascent.Shields(cue.Rank),rack);
        Smoke(ally,rack,true);
        Wearer(player,root+IconHilt*px,drive,color,px);
        Smoke(player,rack,false);
        float a=1-Ceremony.Step(0,26,cue.Phase%TitleCue.FormLength);
        if(a>0){
            SuitGlint(ally,ally-new Vector2(-8,22)*s,rack*SpiritHelmet,0,color,a*.73f);
            SuitGlint(player,player+new Vector2(0,2)*s,px*PlayerScale,1,color,a*.73f);
        }
    }

    private Texture2D details,solarSeal,nebulaSeal,starsSeal,redSeal,redMist;
    private Texture2D Details=>details??=Load("Art/TitleDetails");
    // The title is filtered on the same grid as the surrounding regalia.
    internal const float SpiralPitch=CelestialRig.SwirlPitch,SpiralRate=CelestialRig.SwirlRate;
    private void Motif(Vector2 at,float size){
        if(cue.Rank<4)return;
        if(cue.Form==(int)ArmorForm.Vortex){
            // Rotate one continuous three-arm sprite instead of stretching
            // a white pixel for each segment. Keep the original centre and rate.
            b.Draw(Details,at,CelestialRig.SwirlFrame(CelestialRig.SwirlFrames),Color.White,t*SpiralRate,
                new Vector2(20),size*SpiralPitch,None,0);
            return;
        }
        guardian.TitleRing((ArmorForm)cue.Form,t);
        foreach(var cell in guardian.Parts){
            int index=cell.Shine;
            Vector2 pt=at+cell.At*size;
            void Cell(Texture2D texture,int w,int h,int cols,Vector2 origin,int n,Vector2 ratio){
                b.Draw(texture,pt,new Rectangle(n%cols*w,n/cols*h,w,h),cell.Tint,cell.Angle,
                    origin,cell.Scale*size*ratio,cell.Flip,0);
            }
            switch(cell.Tile){
                case 31:
                    Vector2 d=Polar(cell.Angle,cell.Scale.X*.5f*size);
                    Stroke(pt-d,pt+d,cell.Scale.Y*size,cell.Tint);
                    break;
                case CelestialRig.SolarSeal:
                    Cell(solarSeal??=Load("Art/SolarSeal"),34,34,16,new(17),index,Vector2.One);break;
                case CelestialRig.Hexagram:
                    Cell(nebulaSeal??=Load("Art/NebulaSeal"),33,33,1,new(16.5f),0,Vector2.One);break;
                case CelestialRig.StardustSeal:
                    Cell(starsSeal??=Load("Art/StardustSeal"),33,33,24,new(16),index,Vector2.One);break;
                case CelestialRig.BloodSight:
                    Cell(redSeal??=Load("Art/EmpyreanSight"),33,33,24,new(16),index,Vector2.One);break;
                case CelestialRig.BloodFlare:
                    Cell(sigils,20,24,4,new(10,12),cell.FlareFrame*4+2+index,new(18f/20,20f/24));break;
            }
        }
    }
    private void Smoke(Vector2 at,float size,bool spirit){
        if(cue.Form!=(int)ArmorForm.Empyrean)return;
        guardian.TitleSmoke(t,spirit);
        foreach(var cell in guardian.Parts)
            b.Draw(redMist??=Load("Art/EmpyreanMist"),at+cell.At*size,new Rectangle(cell.Shine*13,0,13,17),
                cell.Tint,cell.Angle,new Vector2(6,8),cell.Scale*size,cell.Flip,0);
    }

    private void Shields(Vector2 hub,float unit,Color light){
        int count=Math.Clamp(cue.Rank-1,0,4);
        for(int i=0;i<count;i++){
            float x=(i-(count-1)*.5f)*12;
            Vector2 at=hub+new Vector2(x,Abs(x)>10?-28:-31)*unit;
            bool ready=i==3;
            float scale=(ready?1.08f:.9f)*unit;
            Haze(at,17*unit,17*unit,light,.24f+.08f*Cos(2.7f*t+i));
            b.Draw(sheet,at,Part(197,33,18,18),Color.White,0,new Vector2(9),scale*16/18,None,0);
            if(!ready)continue;
            int tone=ArmorTheme.Tone((ArmorForm)cue.Form);
            int row=tone<0?CelestialRig.BloodBank+9-tone:tone;
            b.Draw(sigils,at,new Rectangle(20,row*24,20,24),Color.White,0,
                new Vector2(10,12),new Vector2(18f/20,20f/24)*scale,None,0);
            SuitGlint(at,at-new Vector2(2,3)*unit,scale*16/18,2,Color.White,.74f*Pow(Max(0,Sin(2.7f*t)),7));
        }
    }

    // Menu sprites have their own crop, pivot and pixel size. Attach the
    // luminous part of bank 0 to the visor, using the very same transform as
    // the helmet. The Vortex bank is a rear vent and keeps its original socket.
    private static readonly Vector2 Neck=new(23,26),Torso=new(23,35);
    private const float SpiritHelmet=46f/54;
    internal static Piece VisorFlare(Piece cell,Piece? spirit){
        if(cell.Shine<0||cell.Shine%72>=24||cell.Shine/72==3)return cell;
        // The centre of the lit texels in a 40px plume is (23, 19.5).
        Vector2 hot=new Vector2(3,-.5f)*cell.Scale;
        if(spirit is Piece helm){
            Vector2 ratio=helm.Scale*SpiritHelmet;
            var seam=(new Vector2(34.5f,27)-new Vector2(27)-hot)*ratio;
            return cell with { At=helm.At+seam.RotatedBy(helm.Angle),
                Angle=helm.Angle,Scale=cell.Scale*ratio };
        }
        const float unit=PlayerScale/SpiritScale;
        var lamp=new Vector2(29,21)-Neck-hot;
        return cell with { At=(Neck-Torso+lamp.RotatedBy(-FlightArmor.Pitch))*unit,
            Angle=-FlightArmor.Pitch,Scale=cell.Scale*unit };
    }
    private void Flare(Piece cell,Vector2 at,float size){
        int frame=cell.Shine;
        b.Draw(lights,at,new Rectangle(frame%24*40,frame/24*40,40,40),cell.Tint*1.38f,
            cell.Angle,new Vector2(20),cell.Scale*size,cell.Flip,0);
    }
    private void Apparition(Vector2 at,int tier,float size){
        guardian.RiseForTitle(tier,t,AscentPose,(ArmorForm)cue.Form);
        Piece helmet=default;
        foreach(var cell in guardian.Parts){
            int key=cell.Tile;
            Vector2 p=at+cell.At*size;
            if(key is >=4 and <8)helmet=cell;
            if(key==CelestialRig.ArmorFlare){
                var spark=VisorFlare(cell,helmet);
                Flare(spark,at+spark.At*size,size);
                continue;
            }
            if(key==CelestialRig.Fractal){
                Suspended(p,cell.Angle,SpiritSteel.Scale(cell)*size,cell.Tint,cell.Flip,cell.BraceSide,false);
                continue;
            }
            if(key==31){
                Vector2 d=Polar(cell.Angle,cell.Scale.X*.5f*size);
                Stroke(p-d,p+d,cell.Scale.Y*size,cell.Tint);
                continue;
            }
            Rectangle r=key switch{
                <4=>Part(0,0,54,54),<8=>Part(54,0,54,54),
                <12=>Part(108,0,44,44),<16=>Part(152,0,44,44),
                16=>Part(196,0,16,16),28=>Part(196,16,16,16),
                17=>Part(0,54,40,40),18=>Part(40,54,86,86),
                _=>new Rectangle(106*(key-19),1040+106*(cue.Form-1),106,106)
            };
            float span=key switch{<8=>46,<16=>38,16 or 28=>14,17=>34,18=>74,_=>92};
            b.Draw(sheet,p,r,cell.Tint,cell.Angle,new Vector2(r.Width*.5f),cell.Scale*(size*span/r.Width),cell.Flip,0);
        }
    }
    // The wearer's single hand and the spirit's two fists use different
    // spans sampled from the same source. Both pivot inside the real grip.
    private void Suspended(Vector2 at,float angle,float size,Color shade,SpriteEffects flip,int brace,bool single=true){
        int skin=EdgePose.Skin(cue.Face);
        b.Draw(steel??=Load("Art/SpiritSteel"),at,SpiritSteel.Cell(skin,CelestialRig.Fractal,single),
            shade,angle,SpiritSteel.Grip,size,SpiritSteel.Facing(skin,angle,flip,brace),0);
    }

    private void Wearer(Vector2 at,Vector2 belt,float drive,Color light,float px){
        float unit=PlayerScale*px;
        void Limb(Rectangle r,float u,float v,float turn=0){
            Vector2 joint=new(u,v);
            b.Draw(sheet,at+(joint-Torso)*unit,r,Color.White,turn,joint,unit,None,0);
        }
        for(int i=0;i<2;i++){
            float side=i*2-1;
            Vector2 boot=at+new Vector2(side*6,32)*unit;
            Haze(boot,14*unit,42*unit,light,.28f+.22f*drive);
            for(int j=0;j<5;j++){
                float a=Frac(t*(.85f+.63f*Noise(17+j))+Noise(i*6+j));
                Vector2 start=boot+new Vector2((2.7f+2*a)*Sin(j*46+a*6),28*a)*unit;
                Dashlet(start,(2+drive*5)*unit,(1-a)*.96f,light,false);
            }
        }
        Limb(Part(0,144,46,64),33,30);
        const float angle=2.425f;
        if(cue.Face==8)RiteArt.TitleSword(b,belt,angle,px*1.1f,Color.White,tick);
        else Suspended(belt,angle,unit,Color.White,None,1);
        Limb(Part(126,54,46,74),23,43);
        Limb(Part(46,144,46,64),23,35);
        Limb(Part(92,144,46,64),Neck.X,Neck.Y,-FlightArmor.Pitch);
        Limb(Part(172,54,46,64),14,30);
        Limb(Part(138,144,46,64),14,30);
        guardian.WearerLights(AscentPose,1,1,t,0,form:(ArmorForm)cue.Form);
        foreach(var cell in guardian.Parts){
            var spark=VisorFlare(cell,null);
            Flare(spark,at+spark.At*px*SpiritScale,px*SpiritScale);
        }
    }
}
