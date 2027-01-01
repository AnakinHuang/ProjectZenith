using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;
using System;
using static System.MathF;
namespace ProjectZenith.Common;
internal static partial class RiteArt {
    private static Texture2D Atlas=>TexturePages.Image("Remnant/TrialAtlas");
    private static readonly Color[] Ink=[Color.White,new(230,155,95),new(219,89,165),new(171,129,255),new(255,219,123),new(255,185,104),new(72,249,172),new(104,235,252),new(238,202,118)];
    internal static Color Hue(int page)=>Ink[Math.Clamp(page,0,8)];
    private static Vector2 Snap(Vector2 p)=>new(Round(p.X),Round(p.Y));
    private static Rectangle Frame(int tile)=>tile<256?new(tile%8*128,tile/8*128,128,128):
        new(1024+(tile-256)%4*128,(tile-256)/4*128,128,128);
    private const float WeaponScale=1.31f;
    private const int Spark=319,Dial=320,SweepArc=321,Tail=322,Chevron=324,FlightEdge=325,Bloom=326;
    private static int Plate(int tile)=>256+(tile<9?tile:tile-87);
    private static Color Shade(TrialAvatar a)=>a.Stage==2&&a.Face==1?new Color(186,119,255):
        a.Stage==2?new Color(255,82,103):a.Stage==5&&a.Face==6?new Color(176,131,255):Hue(a.Stage);
    // Snap an attached effect relative to the torso's sampled origin.
    // World effects and independent projectiles retain their own origin.
    private static Vector2 PixelPoint(Vector2 pos,Vector2? anchor)=>anchor is Vector2 root?
        StagePoint(Snap(root))+Snap((pos-root)*Zoom):Snap(StagePoint(pos));
    private static void Stamp(SpriteBatch b,int tile,Vector2 pos,float angle,float scale,Color tint,bool back=false,Vector2? anchor=null){
        var effect=back?SpriteEffects.FlipHorizontally:SpriteEffects.None;
        if(EdgePose.FlipTile(tile,angle))effect|=SpriteEffects.FlipVertically;
        b.Draw(Atlas,PixelPoint(pos,anchor),Frame(tile),tint,angle,new Vector2(64),scale*Zoom,effect,0);
    }
    private static void Beam(SpriteBatch b,Vector2 s,Vector2 end,Color color,float width=2,Vector2? anchor=null){
        var d=end-s;
        // MagicPixel.xnb in 1.4.4 is a 1 x 1000 strip, not a one-texel texture.
        if(d.LengthSquared()<.01f || !float.IsFinite(d.LengthSquared()))return;
        b.Draw(TextureAssets.MagicPixel.Value,PixelPoint(s,anchor),new Rectangle(0,0,1,1),color,
            d.ToRotation(),new Vector2(0,.5f),new Vector2(d.Length(),width)*Zoom,SpriteEffects.None,0);
    }
    private static void Ring(SpriteBatch b,Vector2 p,float radius,Color c,float t,int parts,bool attached=false){
        for(int i=0;i<48;i++){
            if(parts>0 && i%(48/parts)<2)continue;
            var u=Vector2.UnitX.RotatedBy(t+i*MathHelper.TwoPi/48);
            var v=u.RotatedBy(MathHelper.TwoPi/48);
            Beam(b,p+u*radius,p+v*radius,c,anchor:attached?p:null);
        }
    }
    private static void Form(SpriteBatch b,int face,Vector2 p,float alpha,float lift,bool left,bool spirit=false){
        Rectangle r=Frame(spirit?face:Plate(face));
        if(lift<.45f){Stamp(b,spirit?face:Plate(face),p,0,1,Color.White*alpha,left);return;}
        // Independent helmet, cuirass, greaves. Quantize offsets only once
        // so a half-pixel camera pan cannot open a seam on the closing frame.
        Vector2 pivot=Snap(p);
        for(int part=0;part<3;part++){
            int y=part==0?0:part==1?(spirit?60:58):(spirit?78:85);
            int end=part==2?128:part==0?(spirit?60:58):(spirit?78:85);
            var at=pivot+new Vector2(0,y-64+Round(lift*(part-1)));
            b.Draw(Atlas,StagePoint(at),new Rectangle(r.X,r.Y+y,128,end-y),Color.White*alpha,0,new Vector2(64,0),Zoom,left?SpriteEffects.FlipHorizontally:SpriteEffects.None,0);
        }
    }
    private static void Grip(SpriteBatch b,Vector2 hand,int tile,int d,float opacity=1,float angle=0,int view=3,float size=1,Color? tint=null){
        int face=tile<9?tile:(tile-96)%9;
        var source=new Rectangle(face*64+16*view,608,16,14);
        b.Draw(Joints,StagePoint(hand),source,(tint??Color.White)*opacity,angle,new Vector2(8,7),
            new Vector2(size*Zoom),d<0?SpriteEffects.FlipHorizontally:SpriteEffects.None,0);
    }
    internal static (int view,float pitch,float size) Wrist(float angle,int direction,float depth=0){
        float side=Cos(angle)*direction;
        // A cross-body draw exposes the back of the glove, never an
        // upside-down palm. Take the end view through a narrow middle band.
        int view=side<-.37f?2:side>.37f?0:1;
        float pitch=Atan2(Sin(angle)*direction,Max(.35f,Abs(side)));
        return (view,Math.Clamp(pitch,-1.06f,1.06f)*(.52f+.36f*Abs(side)),1+depth*.09f);
    }
    private static int Steel(int face)=>face==8?18:9+face;
    private static float Tip(int face)=>BladeViews.Blade[face];
    internal static float Hilt(int face)=>BladeViews.Guard[face];
    // The horizontal weapons use the gloved hand as their pivot. All travel
    // and hit cues still use the physical axis, not the reflected UVs.
    private static void DrawSteel(SpriteBatch b,int face,Vector2 hand,int d,float rot,float opacity=1,float swing=0,float light=0,Color? dye=null){
        float socket=Hilt(face);
        Color hue=face==6?new Color(185,130,255):face==5?new Color(255,215,118):Hue(Suit(face));
        if(swing>.05f)Stamp(b,SweepArc,hand,d>0?rot:rot+1.83f,Tip(face)*WeaponScale/55f,hue*(opacity*swing*.87f));
        int twist=(int)Round(5*Math.Clamp(swing,0,1));
        float span=socket+WeaponScale*Tip(face);
        Vector2 point=hand+Polar(rot,span);
        if(twist>0){
            int row=42+twist;
            View(b,face,hand,d,row,d>0?rot:rot-PI,Color.White*opacity);
            point=hand+Polar(rot,Lens(BladeViews.Axis[row],1,span).X);
        }else TrialSword(b,face,hand,d,rot,WeaponScale,(dye??Color.White)*opacity);
        var wrist=Wrist(rot,d);
        Grip(b,hand,face,d,opacity,wrist.pitch,wrist.view,tint:dye);
        if(light>.01f)Stamp(b,Spark,point,rot,.57f,hue*(light*opacity));
    }
    // The hilt travels on a shallow arc across the belt. The steel passes
    // through the camera plane twice, so its projected length (not its
    // thickness) contracts at the two edge-on poses. No overhead chop.
    private static void Quickdraw(SpriteBatch b,TrialAvatar a,Vector2 p,int d){
        bool answer=a.Countering;
        float age=answer?CounterBeat(TrialAvatar.Answer-a.CounterLeft):a.Tick-a.Warn;
        if(age<(answer?0:-22)){
            var raised=Carry(RigPose.From(a),p,d,a.ArmLead,LiftAge(age,answer));
            FlightImage(b,a,a.SuitTile,p,Color.White,d<0,true,sword:raised);
            return;
        }
        var pose=DrawGeometry(a,p,d,age,answer);
        var sword=SideSword.Crossing(pose,answer?(age-1)*1.72f:StrokeClock(age)+1,a.Form!=0?Forms[a.Form]:Shade(a));
        FlightImage(b,a,a.SuitTile,p,Color.White,d<0,true,sword:sword);
        if(!answer)ChargeLight(b,a,p,d,age,pose);
    }
    private static void DrawCrossing(SpriteBatch b,RigPose rig,Vector2 p,int d,DrawPose pose,float trail,Color? effects,ArmParts parts){
        int face=rig.Face;
        Color tone=effects??Color.Transparent;
        float snap=Sin(PI*pose.Pull),press=pose.Gather*(1-pose.Pull),drive=pose.Pull*(1-pose.Settle);
        var hand=pose.Hand;
        bool behind=pose.Depth<-.03f;
        // Within the arm layer the steel passes behind the cuff before it
        // comes forward again. The glove always closes over the grip.
        if(behind&&(parts&ArmParts.Upper)!=0)DrawArmourBlade(b,face,pose,d);
        Sleeve(b,rig,p,hand,d,1,press,drawing:true,parts:parts);
        if((parts&ArmParts.Forearm)==0)return;
        if(effects.HasValue&&press>.04f){
            var at=Vector2.Lerp(pose.Guard,pose.Tip,.12f);
            Stamp(b,Spark,at,pose.Angle,.22f+.12f*press,tone*(.83f*press));
        }
        // A short horizontal flash at the belt meets the leading side of
        // the projectile. This local trail is never another hitbox.
        float lead=trail<5?.15f*S(trail/3):.15f+.85f*S((trail-5)/10f);
        float follow=S((trail-14)/16);
        if(lead>.001f&&follow<1){
            // The moving tip describes an oval, tapering to two hairlines.
            // The ivory lip and a short inner echo catch up at full extension.
            int band=face switch{8=>4,7=>3,6=>6,5=>1,3=>2,2=>5,1=>6,_=>7};
            var source=new Rectangle(544+32*band,0,32,64);
            Vector2 previous=default;
            for(int i=0;i<=42;i++){
                float u=i/42f, phi=PI*(1.21f-1.4f*u);
                var next=p+new Vector2(d*(12+89*Cos(phi)),4+22*Sin(phi)-5*Cos(phi));
                if(i>0){
                    float flow=S((lead-u+.05f)*11)*S((u-follow*.93f)*4.7f)*S(lead*7)*(1-follow);
                    float swell=Sin(PI*u);
                    if(flow>.004f){
                        Vector2 delta=next-previous,centre=(previous+next)*.5f;
                        var inwards=new Vector2(-d*delta.Y,d*delta.X).SafeNormalize(Vector2.UnitY);
                        float fat=3+(17+19*Max(0,swell))*flow*(1-.55f*follow);
                        Fabric(b,9,centre,source,new Color(255,255,255,90)*(.80f*flow),
                            delta.ToRotation(),new Vector2(16,d>0?47:17),new Vector2(delta.Length()/9,fat/64),
                            d>0?SpriteEffects.FlipVertically:SpriteEffects.None);
                        if(u>.26f&&u<.93f){
                            var off=inwards*(5+5*swell)+new Vector2(0,5*follow);
                            Beam(b,previous-off,next-off,Color.Lerp(tone,Color.White,.45f)*(.66f*flow),1.35f);
                        }
                        if(u<.34f||u>.64f){
                            var off=inwards*(5+10*swell+5*follow);
                            Beam(b,previous+off,next+off,Color.Lerp(tone,Color.White,.52f)*(.76f*flow),1.1f);
                        }
                    }
                }
                previous=next;
            }
        }
        if(!behind)DrawArmourBlade(b,face,pose,d);
        var wrist=Wrist(pose.Angle,d,pose.Depth);
        Grip(b,hand,face,d,1,wrist.pitch,wrist.view,wrist.size);
        float glint=.76f*drive*(1-follow)+.42f*snap;
        if(effects.HasValue&&glint>.02f)Stamp(b,Spark,pose.Tip,pose.Angle,.53f,tone*glint);
    }
    private static float S(float t){
        t=Math.Clamp(t,0,1);
        return t*t*(3-2*t);
    }
    internal static void Guard(SpriteBatch b,Vector2 p,int facing,float t){
        float show=Sin(PI*S(t));
        Vector2 c=p-new Vector2(facing*22,8);
        Stamp(b,38,c,0,.7f,Color.White*show,facing>0);
        Stamp(b,41,c-new Vector2(0,44*S(t)),0,1,Color.White*show);
        Stamp(b,24,c-new Vector2(0,44*S(t)),0,1.3f,Color.LightCyan*show);
    }
    // Use the same segment drawings as the armour ceremony, one loop only.
    private static void Drake(SpriteBatch b,Vector2 p,float t,float alpha){
        for(int j=11;j>=0;j--){
            float a=t*PI*2.3f-j*.22f;
            var pos=p+new Vector2(90*Cos(a),49*Sin(a));
            var angle=new Vector2(-90*Sin(a),49*Cos(a)).ToRotation();
            int tile=j==0?25+(int)(t*12)%4:j==11?37:32+j%5;
            Stamp(b,tile,pos,angle,j==0?.72f:.97f-.035f*j,Color.White*alpha);
        }
    }
    private static void Memory(SpriteBatch b,int stage,Vector2 p,float k){
        float fade=S(k*6)*S((1-k)*6),close=S((k-.24f)*1.4f);
        var white=Color.White*fade;
        switch(stage){
            case 1:
                for(int j=-1;j<=1;j++){
                    var q=p+new Vector2(j*(48-30*k),52-96*S(k*1.23f)+Abs(j)*14);
                    Stamp(b,9,q,-PI/2+j*.44f,.68f,white);
                    Stamp(b,24,q-new Vector2(0,18),0,.6f,Color.Wheat*fade);
                }
                break;
            case 2:
                for(int i=-1;i<=1;i+=2)for(int m=0;m<8;m++){
                    float a=k*7+m*.45f;
                    var q=p+new Vector2(i*(28+7*Sin(a)),37-m*9-13*k);
                    Stamp(b,24,q,a,.64f,(i<0?Color.MediumPurple:Color.Crimson)*fade);
                }
                break;
            // The split moon belongs to the entrance only. Keep the actual blade between the two halves.
            case 3:
                var z=p-new Vector2(0,60);
                Stamp(b,19,z-new Vector2(7,16)*close,0,1,white);
                Stamp(b,20,z+new Vector2(7,16)*close,0,1,white);
                Stamp(b,12,z+new Vector2(122*(k-.48f),-42*(k-.48f)),-.34f,1,white);
                break;
            case 4:
                // Three jewels introduce the Hallowed trial. No parry before a hit.
                for(int j=-1;j<=1;j++){
                    float amount=S((k-.13f*(j+1))*5);
                    var q=p+new Vector2(j*29,-58+Abs(j)*8);
                    Stamp(b,41,q,0,1,white*amount);
                    Stamp(b,24,q,0,1,Color.Wheat*(amount*fade));
                }
                break;
            case 5:
                Stamp(b,48+Math.Clamp((int)(k*59),0,47),p,0,1,white);
                // Only the active blade enters the hand after assembly.
                break;
            case 6:
                for(int j=-1;j<=1;j+=2)
                    Stamp(b,j<0?14:15,p+new Vector2(j*60*(1-close),27),-PI/2-j*.63f*(1-close),1,white*(1-close));
                Stamp(b,16,p+new Vector2(0,27),-PI/2,1,white*close);
                break;
            case 7:
                for(int j=0;j<10;j++){
                    float a=j*PI*.2f+k;
                    var q=p+new Vector2(99*Cos(a),69*Sin(a))*(1-close);
                    Stamp(b,9+j,q,a,.64f,white*(1-close));
                }
                Drake(b,p,k,fade);
                break;
        }
    }
    // One armour index for the trial, its portrait and reward.
    internal static int Suit(int face)=>face==0?1:face<=2?2:face<=4?face:face<=6?5:face-1;
    internal static void Portrait(SpriteBatch b,Rectangle area,Color tint,int stage){
        float size=Math.Clamp(Math.Min(area.Width/240f,area.Height/178f),.35f,2f);
        int face=TrialAvatar.Visage(stage);
        // Preserve the low grip in the portrait. The curved Crimson edge
        // extends ten texels below a straight point.
        Vector2 p=Snap(area.Center.ToVector2()+new Vector2(-5,face==2?-12:-2)*size);
        var pose=new WingMotion{Facing=1,Air=1,LiftAge=16};
        Regalia(b,face,p,Figure*size,tint,0,pose);
        // Use an articulated arm instead of keeping a raised fist in the plate.
        using var pass=new ActorSpace(p,size);
        var rig=new RigPose(face,0,0,0,0);
        var held=Carry(rig,p,1,0,-34) with {Dye=tint};
        FlightImage(b,rig,face,p,tint,false,0,true,sword:held);
    }
    private static void Crest(SpriteBatch b,TrialAvatar a,Vector2 p,Color c,float t){
        // Each trail is tied to the animation clock, never the number of draw
        // calls. Trail motes outside the physical core are small and fading.
        float warm=a.Clock<78?S(a.Clock/55f):S((a.Tick+3f)/a.Warn);
        if(a.Clock<78){
            float gather=S(a.Clock/77f);
            float power=Sin(gather*PI);
            float size=1.6f-.75f*gather;
            Stamp(b,Dial,p,t*.67f,size,c*(power*.65f));
            for(int j=0;j<6;j++){
                var point=p+Polar(j*PI/3+t*.67f,51*size);
                Stamp(b,327+a.Face,point,j*PI/3+t*.67f,.85f+.26f*gather,Color.White*power);
                Stamp(b,Spark,point,-t,.88f,Color.White*power);
                Stamp(b,Tail,point,PI+j*PI/3+t*.67f,.67f,c*(power*.57f));
            }
            return;
        }
        if(a.InRite||a.Recovering)return;
        bool wind=a.Tick<a.Warn;
        float pulse=wind?warm:1-S((a.Tick-a.Warn)/20f);
        if(a.Dash){
            var dir=a.NPC.velocity.SafeNormalize(Vector2.UnitX*a.NPC.direction);
            var n=new Vector2(-dir.Y,dir.X);
            for(int side=-1;side<=1;side+=2){
                for(int j=0;j<3;j++){
                    var o=p+n*side*(19+7*j)-dir*(4+9*j);
                    Stamp(b,Tail,o,dir.ToRotation()+side*.075f,1.88f-.37f*j,c*(.42f-.12f*j));
                    Stamp(b,Spark,o,t,.32f,Color.White*.56f);
                }
            }
            Stamp(b,FlightEdge,p+dir*19,dir.ToRotation(),1.62f,c*.9f);
        }
        if(!a.Signature||pulse<=0)return;
        var hub=p-new Vector2(0,9);
        int arms=a.Stage switch{1=>3,2=>4,3=>2,4=>4,5=>2,6=>6,_=>10};
        float reach=54+21*warm;
        for(int j=0;j<arms;j++){
            float phi=t*.95f+j*MathHelper.TwoPi/arms;
            var star=hub+new Vector2(Cos(phi)*reach,Sin(phi)*reach*(a.Stage==7?.76f:.9f));
            Color hue=a.Stage switch{
                4=>j%2==0?Color.LightCyan:Color.Gold,
                5=>a.Face==5?Color.Wheat:Color.MediumPurple,
                6=>j%2==0?Color.SpringGreen:Color.LightSkyBlue,
                7=>Rays[j%6],_=>c};
            if(a.Stage is 3 or 5 or 6)Stamp(b,SweepArc,hub,phi,reach/55f,hue*(pulse*.64f));
            if(a.Stage==2)Stamp(b,FlightEdge,star,phi+PI*.5f,.65f,hue*(pulse*.81f));
            if(a.Stage is 1 or 4 or 7)Stamp(b,Chevron,star,phi-PI/2,.75f,hue*(pulse*.78f));
            if(a.Stage<=3||a.Stage==5||j%2==0){
                float inside=warm*.25f+.78f;
                int badge=327+a.Face;
                Stamp(b,Bloom,star,phi,1.64f,hue*(pulse*.75f));
                Stamp(b,badge,star,phi,inside,Color.White*(.91f*pulse));
            }
            Stamp(b,Spark,star,phi,.68f+.21f*warm,Color.Lerp(hue,Color.White,.34f)*pulse);
        }
        if(a.Stage>=4)Stamp(b,Dial,hub,-t*.48f,reach/52f,c*(pulse*.53f));
        if(wind&&a.Stage>=5){
            for(int i=0;i<6;i++){
                float s=(t*.85f+i*.38f)%1;
                float phi=i*PI/3-t*.62f;
                var point=hub+Polar(phi,reach+46*(1-s));
                Stamp(b,Tail,point,phi+PI,.52f,c*(.59f*Sin(s*PI)*pulse));
                Stamp(b,Spark,point,phi,.46f,Color.White*(Sin(s*PI)*pulse));
            }
        }
    }
    private static void Wake(SpriteBatch b,Vector2 at,Vector2 u,Color tint,float age,float size){
        var n=new Vector2(-u.Y,u.X);
        float r=u.ToRotation();
        Stamp(b,Tail,at,r,size,tint*.87f);
        for(int s=-1;s<=1;s+=2){
            float k=(age*.036f+(s<0?.5f:0))%1;
            var q=at-u*((16+30*k)*size)+n*(s*(6+3*Sin(6*k)));
            Stamp(b,Spark,q,r,.33f*(1-k),tint*(1-k));
        }
    }
    internal static void Draw(SpriteBatch b,TrialAvatar a,Vector2 screen){
        NPC n=a.NPC;
        if(a.InRite)RiteBoundary.Draw(b,a,screen);
        using var pass=new ActorSpace(n.Center-screen);
        Vector2 p=n.Center-screen+a.FloatOffset*S((a.Clock-54)/24f);
        int stage=a.Stage,face=Math.Clamp(a.Face,0,8),d=n.spriteDirection<0?-1:1;
        float t=a.Clock/60f,alpha=Math.Clamp(a.Clock/52f,0,1);
        Color glow=a.Form>0?Forms[a.Form]:Shade(a);
        Crest(b,a,p,glow,t);
        if(a.Clock<78){
            float k=a.Clock/78f;
            Ring(b,p,107-52*k,glow*Sin(k*PI),-3*k,6);
            Stamp(b,24,p,0,.9f,glow*Sin(k*PI));
            Memory(b,stage,p,k);
            float emerge=S((k-.35f)/.54f);
            if(emerge>0)Harness(b,a,p,t,emerge,emerge);
            if(stage==5&&k>=.85f){
                var rig=new RigPose(face,0,0,0,0);
                FlightImage(b,rig,face,p,Color.White,d<0,0,true,sword:Carry(rig,p,d,0,35+(a.Clock-66)));
                return;
            }
            if(stage==5){
                float gather=S((k-.23f)/.62f);
                float pitch=MathHelper.Lerp(-PI*.5f,ReadyPitch,gather);
                var hilt=p+new Vector2(d*MathHelper.Lerp(107,22,gather),MathHelper.Lerp(25,10,gather));
                float angle=d==1?pitch:PI-pitch;
                TrialSword(b,face,hilt,d,angle,WeaponScale,Color.White*S(k*5));
            }
            Form(b,face,p,alpha,64*Pow(1-k,3),d<0);
            return;
        }
        int body=a.SuitTile;
        if(a.InRite){Nebula(b,a,p,d);LastWard(b,a,p);return;}
        if(a.Recovering){
            BreakWard(b,a,p);
            float release=S((a.RiteFrame-a.RiteEnd)/24f);
            for(int j=0;j<8;j++){
                float q=j*PI/4+.26f*release;
                Stamp(b,24,p+Polar(q,44+88*release),q,.62f*(1-release),Color.Aquamarine*(1-release));
            }
            Harness(b,a,p,t);
            if(a.RiteFrame-a.RiteEnd<=10){
                Channel(b,a,p,d,S((a.RiteFrame-a.RiteEnd)/10f));
                return;
            }
            float rest=S((a.RiteFrame-a.RiteEnd-12)/40f);
            var palm=CarryHand(RigPose.From(a),p,d,a.ArmLead,rest);
            var held=new SideSword(palm,FacingPitch(d,MathHelper.Lerp(.94f,CarryPitch,rest)));
            FlightImage(b,a,face,p,Color.White,d<0,true,sword:held);
            return;
        }
        Defenses(b,a,p,d);
        if(a.Evading){
            Harness(b,a,p,t,.72f);
            Sleeve(b,a,p,a.Socket(p,d*(22+a.ArmLead),10),d,.63f);
            DrawSteel(b,face,a.Socket(p,d*(22+a.ArmLead),10),d,d==1?-.84f:PI+.84f,.72f);
            Airframe(b,a,face,p,.57f,d<0,true);
            Stamp(b,24,p,0,.74f,Color.Plum*.7f);return;
        }
        if(a.Sidestep||a.Countering)Footwork(b,a,p,d);
        if(a.Countering){
            Harness(b,a,p,t);
            Quickdraw(b,a,p,d);
            return;
        }
        if(a.Dash)RushWake(b,a,p);
        if(a.Charges&&(a.Tick<a.Warn||a.Turning))RushLine(b,a,screen);
        if(a.Dash)for(int j=DashMemory.Count;j>=1;j--){
            if(!DashMemory.Sample(n,a.ShadowAge,j,out var ghost))continue;
            var shade=Local(ghost-screen);
            FlightImage(b,a,body,shade,Color.Lerp(glow,Color.White,.4f)*(.61f-.105f*j),d<0,true,ghost:true);
            Ring(b,shade,9,new Color(14,32,68)*.94f,0,0);
            Ring(b,shade,7,new Color(163,249,255)*.96f,0,0);
        }
        float wind=Math.Clamp(a.Tick/(float)a.Warn,0,1);
        bool tele=a.Tick<a.Warn;
        Harness(b,a,p,t);
        if(a.NovaWindup){
            float charge=a.Tick/(float)a.Warn;
            for(int j=0;j<8;j++){
                var u=Vector2.UnitX.RotatedBy(a.NovaAngle+j*PI/4);
                Beam(b,p+u*64,p+u*(79+charge*54),Color.Aquamarine*(.35f+.55f*charge),2);
            }
        }
        if(!a.Signature){Extra(b,a,p,screen,d,wind,tele);return;}
        if(stage==7 && tele){
            var core=p-new Vector2(0,12);
            for(int k=0;k<6;k++){
                var u=Vector2.UnitX.RotatedBy(k*PI/3+t*.76f);
                var v=u.RotatedBy(MathHelper.TwoPi/3);
                float reach=105-24*wind;
                Beam(b,core+u*reach,core+v*reach,(k%2==0?Color.Cyan:Color.MediumPurple)*(.15f+.4f*wind));
                Stamp(b,24,core+u*reach,0,.14f+.09f*wind,Color.LightCyan*.94f);
            }
        }
        if(a.Guard){
            float beat=Sin(PI*Math.Clamp(2f*a.Tick/a.Warn,0,1));
            int shield=stage==5&&face==6?355:354;
            Stamp(b,shield,p,0,1,Color.White*(.79f+.21f*beat),d<0,p);
        }
        if(tele){
            Vector2 target=Local(a.Aim-screen);
            Ring(b,target,8+14*(1-wind),Danger(glow)*.85f,-t,4);
        }
        if(a.DrawSide!=0||a.SideCut&&tele&&a.CutDelay<=a.Warn+13-a.Tick){Quickdraw(b,a,p,d);return;}
        if(stage==5){
            int age=a.Tick-a.Warn;
            float cut=S(age/13f),returnCut=S((age-19)/11f),settle=S((age-34)/18f);
            if(age>35&&a.CutDelay==a.Tactics.Reload-(age-13))settle=1;
            float lead=tele?MathHelper.Lerp(CarryPitch,-1.38f,S(wind)):
                MathHelper.Lerp(-1.38f+2.64f*cut-1.71f*returnCut,CarryPitch,settle);
            float swipe=tele?0:Max(Sin(PI*cut),.8f*Sin(PI*returnCut));
            Strike(b,a,p,d,tele?1-S(wind):settle,10,FacingPitch(d,lead),1,swipe,.56f+.44f*swipe);
            return;
        }
        float stroke=a.StrokeAge;
        float relax=S((stroke-18)/22f);
        float arc=tele?MathHelper.Lerp(CarryPitch,-1.5f,S(wind)):
            MathHelper.Lerp(-1.5f+2.42f*S(stroke/13),CarryPitch,relax);
        float low=tele?1-S(wind):relax;
        Vector2 offset=Vector2.Zero;
        float rot=FacingPitch(d,arc);
        if(stage==1){
            float brace=tele?wind:1-S((a.Tick-a.Warn-11)/12f);
            float aim=(a.Aim-n.Center).SafeNormalize(Vector2.UnitX*d).ToRotation();
            if(a.Dash)aim=n.velocity.ToRotation();
            float neutral=FacingPitch(d,CarryPitch);
            rot=neutral+MathHelper.WrapAngle(aim-neutral)*brace;
            low=1-brace;
            offset=new Vector2((a.Dash?5:-3)*d,-4)*brace;
        }
        float swing=tele||stage==1?0:Sin(PI*S(a.StrokeAge/18f));
        Strike(b,a,p,d,low,9,rot,1,swing,tele?wind:.45f,offset);
    }
    internal static void Blade(Projectile pr,TrialAvatar a,SpriteBatch layer=null){
        SpriteBatch b=layer??Main.spriteBatch;
        var u=pr.velocity.SafeNormalize(Vector2.UnitX);
        var at=pr.Center-Main.screenPosition;
        int s=TrialShot.Kind(pr),source=TrialShot.SourceFace(pr,a);
        if(s==TrialShot.Spell&&b!=null&&!Main.dedServ){
            var half=new Vector2(Main.screenWidth,Main.screenHeight)*.5f;
            var span=half/Main.GameViewMatrix.Zoom+new Vector2(400);
            if(Abs(at.X-half.X)>span.X||Abs(at.Y-half.Y)>span.Y)return;
        }
        if(TrialShot.Stationary(s)){Impact(b,pr,a,s,source,at,u);return;}
        Color hue=a.Stage==5?(source==5?new Color(255,216,122):new Color(190,137,255)):s==1?Color.Aquamarine:Shade(a);
        if(s>=TrialShot.Echo){Technique(b,pr,a,at,u,s);return;}
        hue=Danger(hue);
        // Several previews may share one emitter. The centre stays clear
        // until launch, and every warning still marks its actual trajectory.
        float separation=Vector2.Distance(pr.Center,a.NPC.Center);
        if(pr.ai[1]>0&&(a.Stage==7&&(s==3||s==5)||separation<70)){
            float gap=Max(0,78*TrialSize.Growth-Vector2.Dot(pr.Center-a.NPC.Center,u));
            float limit=DuelField.Limit(pr.Center,u,s==4?920:a.Skill==4||a.Skill==5?740:430);
            if(limit>gap){
                var cue=at+u*gap;
                Forecast(b,cue,at+u*limit,hue,.48f,false);
                TrialGuide.Head(b,StagePoint(cue),u,hue*.96f);
                Stamp(b,Spark,cue,u.ToRotation(),.34f,Color.White*.87f);
            }
            return;
        }
        float reveal=a.Stage>=5?S((separation/TrialSize.Growth-30)/63):1;
        bool fan=a.Stage==7&&s==3;
        // Travel away from the *launch point* matters too. A moving caster
        // can already be clear of the hub while the five blades still coincide.
        if(fan)reveal=Min(reveal,S((TrialShot.Age(pr)-13)/8f));
        if(pr.ai[1]>0){
            Forecast(b,at,at+u*(s==4?920:a.Skill==4||a.Skill==5?740:430),hue,.48f);
            Stamp(b,Dial,at,TrialShot.Age(pr)*.068f,.42f,hue*.72f);
            Stamp(b,Spark,at,0,.65f,hue);
        }else{
            if(reveal>.08f)Wake(b,at-u*12,u,hue*reveal,TrialShot.Age(pr),fan?.72f:1.61f);
            Stamp(b,FlightEdge,at,u.ToRotation(),1,hue*(.63f*reveal));
        }
        // Use the actual held master, including the face frozen at release.
        // Its socket is 32,24. Put the tip on the front of the existing core,
        // never move the projectile itself. The handle trails outside it.
        float yaw=u.ToRotation();
        int side=u.X<0?-1:1;
        float size=.83f*TrialSize.Growth;
        float bladeReach=(Tip(source)+Hilt(source)/WeaponScale)*size;
        var grip=at-u*(bladeReach-TrialSize.Core(s)*.5f);
        if(!fan&&pr.ai[1]<=0&&reveal>.001f)
            TrialSword(b,source,grip-u*(13*TrialSize.Growth),side,yaw,size,hue*(.28f*reveal));
        if(reveal>.001f)
            TrialSword(b,source,grip,side,yaw,size,hot*((pr.ai[1]>0?.64f:1)*reveal));
        if(reveal<1)TrialGuide.Head(b,StagePoint(at),u,hue*(1-reveal));
        Stamp(b,Spark,at,yaw,.31f,Color.White*.84f);
        if(pr.ai[1]<=0)Barb(b,at+u*15,u,6,reveal);
    }
    internal static bool Keeper(SpriteBatch b,NPC npc,Vector2 screen)=>
        !TrialFight.Active&&!ZenithArrival.Hides(npc);
}
