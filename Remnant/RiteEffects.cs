using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using static System.MathF;

namespace ProjectZenith.Common;

internal static partial class RiteArt {
    private static readonly Color[] Forms=[Color.White,new(255,156,66),new(74,255,217),
        new(255,115,239),new(128,205,255),new(255,81,117),new(80,248,196)];
    private static readonly Color[] Rays=[new(255,103,110),new(255,187,90),new(255,235,122),
        new(83,255,177),new(98,198,255),new(201,143,255)];
    private static readonly Color[] Motes=[Color.White,new(153,230,255),new(212,108,248),new(74,220,255),
        new(255,162,245),new(121,241,161),new(75,184,252),new(238,176,255)];
    private static Color Spectrum(float phase){
        int index=(int)phase;
        return Color.Lerp(Rays[index%6],Rays[(index+1)%6],phase-index);
    }
    private static Vector2 Polar(float a,float r)=>new Vector2(Cos(a),Sin(a))*r;
    private static void LockMark(SpriteBatch b,Vector2 center,float wind,Color c){
        float turn=S(wind*1.6f)*PI*.5f,reach=31-13*S(wind*1.65f);
        for(int i=0;i<4;i++){
            float t=i*PI/2+turn;
            Vector2 q=center+Polar(t,reach);
            TrialGuide.Head(b,StagePoint(q),-t.ToRotationVector2(),c,0);
            Stamp(b,24,q,0,.17f,c);
        }
    }
    private static void Extra(SpriteBatch b,TrialAvatar a,Vector2 p,Vector2 screen,int d,float wind,bool tele){
        var mode=a.Move;
        Color c=Danger(Forms[(int)mode]);
        var target=Local(a.Aim-screen);
        var aim=(target-p).SafeNormalize(Vector2.UnitX*d);
        float angle=aim.ToRotation();
        int age=a.Tick-a.Warn;
        float release=tele?wind:1-S(age/31f);
        bool rift=mode==TrialMove.Vortex;
        if(tele){
            if(mode==TrialMove.Lock)LockMark(b,target,wind,c);
            else Ring(b,target,8+14*(1-wind),c*.8f,-a.Clock*.024f,4);
            if(mode==TrialMove.Lash){
                Vector2 tip=Local(TrialShot.Anchor(a,aim)-screen+aim*DuelField.Limit(TrialShot.Anchor(a,aim),aim,TrialShot.Length(a.Stage)));
                Forecast(b,p,tip,c,.18f+.34f*wind);
                for(int j=-1;j<=1;j+=2)
                    Stamp(b,24,tip+Polar(angle+PI*.5f,j*10*(1-wind)),angle,.28f,c*wind);
            }
        }
        if(mode==TrialMove.Lock){ThrowAim(b,a,p,d,aim,wind,tele);return;}
        if(mode==TrialMove.Mirror){RifleAim(b,a,p,screen,d,wind,tele);return;}
        if(mode is TrialMove.Solar or TrialMove.Vortex){
            if(a.Dash){
                aim=a.NPC.velocity.SafeNormalize(aim);angle=aim.ToRotation();
                for(int j=-1;j<=1;j+=2){
                    var point=p+Polar(angle+j*PI*.5f,21);
                    for(int m=0;m<5;m++){
                        float tail=17*m+3;
                        var q=point-aim*tail;
                        Beam(b,q,q-aim*14,c*(.83f-.15f*m),m<2?3:2);
                        Stamp(b,24,q,angle,.26f-.036f*m,c*(.95f-.16f*m));
                    }
                }
            }
            if(release>0){
                var seal=p+aim*42;
                for(int i=-4;i<=4;i++){
                    float v=angle+i*.29f;
                    Beam(b,seal+Polar(v,20),seal+Polar(v+.24f,20),c*release,2);
                    if(i%2==0)Stamp(b,24,seal+Polar(v,21),v,.29f,c*release);
                }
            }
        }
        float cloak=rift&&tele?1-.53f*wind:1;
        int tile=mode==TrialMove.Lash?193:a.Stage==7?18:9+a.Face;
        bool sword=mode is TrialMove.Solar or TrialMove.Vortex;
        float down=tele?1-S(wind*3):S((age-17)/19f);
        float rest=FacingPitch(d,sword?CarryPitch:ReadyPitch);
        float aimPitch=angle-d*.75f*(1-S(wind));
        float turn=tele?rest+MathHelper.WrapAngle(aimPitch-rest)*S(wind*3):
            angle+MathHelper.WrapAngle(rest-angle)*S((age-17)/19f);
        if(sword){
            Strike(b,a,p,d,down,9,turn,cloak,a.Dash?.82f:0,release*.6f);
            return;
        }
        Airframe(b,a,a.SuitTile,p,cloak,d<0,true);
        var palm=a.Socket(p,d*(22+a.ArmLead),9);
        Sleeve(b,a,p,palm,d,cloak);
        Stamp(b,tile,palm,turn,WeaponScale,Color.White);
        var wrist=Wrist(turn,d);
        Grip(b,palm,a.SuitTile,d,cloak,wrist.pitch,wrist.view);
        Stamp(b,24,palm+Polar(turn,26),turn,.36f,c*release);
    }
    private static void Gem(SpriteBatch b,int tile,int role,Vector2 at,float scale,Color tint,Vector2? anchor=null){
        if(role==0){Stamp(b,tile,at,0,scale,tint,anchor:anchor);return;}
        Fabric(b,8,at,new Rectangle(432+(tile-209)*32,(role-1)*24,32,24),tint,
            0,new Vector2(16,12),new Vector2(scale),SpriteEffects.None,anchor:anchor);
    }
    // The combat row owns both the slots and the material. The entrance
    // reveals it without writing charges or advancing either cooldown.
    private static void DefenseGems(SpriteBatch b,TrialAvatar a,Vector2 p){
        int capacity=a.Capacity,cap=capacity+(a.CanEvade?1:0);
        bool opening=a.Clock<78;
        bool gilded=a.FuryLevel==2;
        var detail=opening?VortexDisplay.CurrentDetail:EffectDetail.Off;
        if(opening&&(a.Clock<=30||detail==EffectDetail.Off))return;
        for(int j=0;j<cap;j++){
            float x=(j-(cap-1)*.5f)*20f;
            Vector2 q=p+new Vector2(x,-95+.006f*x*x);
            bool extra=j==capacity,on=extra?a.Fourth:j<a.Blocks;
            float fade=1,size=1;
            if(opening){
                // Keep the last socket empty until the jewel in the
                // Remnant's palm has disappeared into the breastplate.
                bool moon=a.Stage==3;
                int begin=extra?KeeperSeated:moon?35:30+5*j;
                if(a.Clock<=begin)continue;
                float settle=S((a.Clock-begin)/(extra?16f:12f));
                fade=settle;
                if(detail==EffectDetail.Full){
                    size=.68f+.32f*settle;
                    if(extra){
                        // Rise along the outside of the visor. The slot
                        // stays on the right even when the actor turns.
                        q+=new Vector2(6*Sin(PI*settle),18*(1-settle));
                    }else if(!moon)q.Y+=10*(1-settle);
                }
                if(moon){
                    // Frame the two halves instead of covering the moon.
                    // Converge as the split disc vanishes.
                    if(detail==EffectDetail.Full){
                        float flank=1-S((a.Clock-64)/13f);
                        q+=new Vector2(Sign(x)*36,-12)*flank;
                    }else fade*=S((a.Clock-69)/8f);
                }
            }
            Color tint=(on?Color.White:new Color(108,111,133)*.5f)*fade;
            if(gilded){
                // Change the stone, retaining each form's mount, glint and charge tint.
                var slot=new Rectangle(extra?32:0,a.Form*24,32,24);
                b.Draw(FurySheet.Slots.Value,PixelPoint(q,p),slot,tint,0,new Vector2(16,12),
                    1.06f*size*Zoom,SpriteEffects.None,0);
            }else Gem(b,extra?210:209,a.Form,q,1.06f*size,tint,p);
            if(on)Stamp(b,24,q,0,(extra?.27f:.17f)*size,Color.White*(.65f*fade),anchor:p);
        }
    }
    private static void Defenses(SpriteBatch b,TrialAvatar a,Vector2 p,int d){
        DefenseGems(b,a,p);
        if(a.Deflect>0){
            // The guardian has its own clock. Ease into the brace over seven
            // frames, yield under the impact and return through the last twenty.
            float age=TrialAvatar.ParryLength-a.Deflect;
            float lift=S((age+1)/7f),hold=S(a.Deflect/20f);
            float raise=hold*(lift+(1-lift)*S(a.ParryCarry/20f));
            float recoil=S((age-7)/3)*(1-S((age-10)/6));
            float opacity=.67f*raise;
            // Pose zero is the Remnant that also leads the sword echo.
            // The wrist, bevel, crest and streamers reflect as a single image.
            int face=a.Face,level=a.FuryLevel;
            float tilt=d*(.32f*(1-raise)-.068f*recoil);
            var at=PixelPoint(p+new Vector2(d*(25+34*raise-5*recoil),-10+9*raise+3*recoil),p);
            var flip=d<0?SpriteEffects.FlipHorizontally:SpriteEffects.None;
            if(level==2){
                // Gold is the same pose cropped at (16,12). Its (64,64) pivot
                // therefore becomes (48,52). No sword pixels are repainted.
                b.Draw(FurySheet.Guards.Value,at,new Rectangle(face%3*96,face/3*96,96,96),
                    Color.White*opacity,tilt,new Vector2(48,52),Zoom,flip,0);
            }else b.Draw(Atlas,at,Frame(141+face),Color.White*opacity,tilt,new Vector2(64),Zoom,flip,0);
            if(level>0){
                var lamp=new FuryLight(a.FuryClock,level==2,opacity,a.furyMark.Heat);
                // Side visor, rear pauldron, raised arm and the two loose greaves.
                lamp.Plume(b,0,at+new Vector2(10*d,-20).RotatedBy(tilt)*Zoom,-d,Zoom,tilt);
                lamp.Plume(b,1,at+new Vector2(-19*d,-10).RotatedBy(tilt)*Zoom,-d,Zoom,tilt);
                lamp.Plume(b,2,at+new Vector2(6*d,-7).RotatedBy(tilt)*Zoom,d,Zoom,tilt);
                lamp.Plume(b,3,at+new Vector2(-18*d,20).RotatedBy(tilt)*Zoom,-d,Zoom,tilt);
                lamp.Plume(b,4,at+new Vector2(-2*d,20).RotatedBy(tilt)*Zoom,d,Zoom,tilt);
            }
            float glint=1-S(Abs(age-7)/5);
            if(glint>0){
                Color tone=level==2?new Color(255,210,91):level==1?new Color(93,255,239):Shade(a);
                var contact=at+new Vector2(25*d,-31).RotatedBy(tilt)*Zoom;
                b.Draw(Atlas,contact,Frame(Spark),Color.Lerp(tone,Color.White,.38f)*glint,
                    tilt-1.28f*d,new Vector2(64),(.41f+.36f*glint)*Zoom,flip,0);
            }
        }
        if(a.Evading){
            for(int i=1;i<7;i+=2){
                var q=a.NPC.oldPos[i];
                if(q==Vector2.Zero)continue;
                // oldPos is already in world pixels. Translate the whole
                // rig, including its float offset, without scaling the gap.
                var offset=Snap(q-a.NPC.position);
                using var echo=new ActorSpace((pivot??p)+offset,Zoom);
                FlightImage(b,a,a.Face,Snap(p)+offset,Color.MediumPurple*(.7f-.085f*i),d<0);
            }
            Ring(b,p,57,Color.Plum*.82f,a.Clock*.12f,6,true);
        }
    }
    private static void DrinkPose(SpriteBatch b,TrialAvatar a,Vector2 p,int d){
        bool blue=a.RiteFrame>45;
        float offset=a.RiteFrame-(blue?TrialAvatar.BlueTick:TrialAvatar.RedTick);
        float raised=S(1-Math.Min(1,Math.Max(0,Abs(offset)-3)/17f));
        var q=a.Socket(p,d*(22+5*raised),11-28*raised);
        var c=blue?Color.DeepSkyBlue:Color.Salmon;
        Sleeve(b,a,p,q,d,1,0,raised);
        float tilt=-d*1.42f*raised;
        if(raised>.001f)
            NativeFrame(b,blue?Terraria.ID.ItemID.SuperManaPotion:Terraria.ID.ItemID.SuperHealingPotion,
                false,0,q+new Vector2(-4*d,-3),new Vector2(.5f),23,tilt,Color.White*S(raised*4),d<0);
        Grip(b,q,a.SuitTile,d,1,tilt*.57f);
        if(offset>0&&offset<21)for(int j=0;j<7;j++){
            float u=offset/21f;
            var star=p+new Vector2(18*Sin(2*j+u*3),20-u*61-j*3);
            Stamp(b,24,star,0,.31f*(1-u),c);
        }
    }
    private static void Nebula(SpriteBatch b,TrialAvatar a,Vector2 p,int d){
        NebulaCircle(b,a,p);
        if(a.RiteFrame<82){
            Airframe(b,a,a.SuitTile,p,1,d<0,true);
            DrinkPose(b,a,p,d);
        }else Channel(b,a,p,d);
    }
    private static void NebulaCircle(SpriteBatch b,TrialAvatar a,Vector2 p){
        using var scope=new ActorSpace(a.NPC.Center-Main.screenPosition,TrialSize.FixedGrowth);
        float t=a.RiteFrame/60f;
        float build=S((a.RiteFrame-5)/64f),fade=S((a.RiteEnd-a.RiteFrame)/18f);
        float power=build*fade;
        float radius=62+39*build+4*Sin(t*4)+3*a.Charge;
        Color magenta=Forms[(int)TrialMove.Nebula],blue=new(120,192,255);
        Vector2 hub=p-new Vector2(0,5);
        Stamp(b,206,hub,-t*.29f,.9f+1.28f*build,Color.White*(power*.88f));
        Stamp(b,Dial,hub,t*.41f,(radius+22)/51f,Color.Lerp(magenta,blue,.52f)*(power*.82f));
        for(int m=0;m<6;m++){
            float az=t*.41f+m*PI/3;
            var node=hub+Polar(az,radius+22);
            Stamp(b,327+a.Face,node,az,.84f,Color.Lerp(Color.White,Rays[m],.38f)*power);
            Stamp(b,Spark,node,-az,.86f,Rays[m]*power);
            Stamp(b,Chevron,node,az+PI/2,.82f,Rays[m]*(power*.81f));
        }
        Harness(b,a,p,t,1-.30f*power);
        // Two triangles write themselves behind the avatar. Leave air around
        // the body and keep the active projectile colours on top.
        for(int h=0;h<6;h++){
            float theta=PI*h/3-PI/2+t*.48f;
            Vector2 q=hub+Polar(theta,radius);
            Vector2 v=hub+Polar(theta+2*PI/3,radius);
            float k=S((a.RiteFrame-h*4)/24f);
            Color hue=h%2==0?magenta:blue;
            Beam(b,q,Vector2.Lerp(q,v,k),hue*(.47f*fade),2);
            Stamp(b,24,q,theta,.39f+.12f*Sin(t*6+h),hue*(k*fade));
            for(int j=0;j<4;j++){
                float r=theta+j*.256f;
                var u=hub+Polar(r,radius+7);
                Beam(b,u,hub+Polar(r+.205f,radius+7),Color.Plum*(.59f*power));
            }
        }
        for(int h=0;h<12;h++){
            float k=(t*.87f+h*.619f)%1;
            var at=hub+Polar(PI*h/6-t*.88f,156-112*k);
            Stamp(b,24,at,t,.09f+.14f*k,(h%2==0?blue:magenta)*(Sin(k*PI)*fade));
        }
        if(a.RiteFrame<TrialAvatar.Gather){
            float rise=S(a.RiteFrame/44f);
            for(int j=-1;j<=1;j+=2)
                Beam(b,hub+new Vector2(j*(42-38*rise),25),hub+new Vector2(j*(42-38*rise),25-93*rise),magenta*(1-rise),2);
        }
        // The charge sockets count only completed revolutions.
        for(int j=0;j<a.ChargeCap;j++){
            Vector2 at=hub+new Vector2((j-(a.ChargeCap-1)*.5f)*22,82);
            Gem(b,211,3,at,1.1f,(j<a.Charge?Color.White:Color.SlateGray*.63f)*fade);
            if(j<a.Charge)Stamp(b,24,at,0,.34f,Color.Violet*fade);
        }
    }
    // An echo is a swordsman even when the caster or a stationary
    // mirror fires a gun. Preserve the original four / two pose clocks.
    private const int TerraPage=384; // First virtual tile after the 384 TrialAtlas cells.
    internal static int EchoBlade(int face,int weapon,int pose,bool fullSwing,bool wind){
        if(weapon is OrbitDeck.Zenith or OrbitDeck.Fractal)return OrbitDeck.EchoTile(weapon,pose);
        if(face==7&&weapon is TrialShot.TrueNight or TrialShot.TrueLight){
            // Each replacement sword has four swings and two wrist poses
            // drawn onto the VI body. Preserve the original cell origin.
            return TerraPage+(weapon-TrialShot.TrueNight)*6+(fullSwing?pose:wind?4:5);
        }
        if(fullSwing)return 141+face+pose*9;
        // III has its own pair. IV, both V visors and VI follow in order.
        return (face==3?252:212+2*(face-4))+(wind?0:1);
    }
    private static void EchoStamp(SpriteBatch b,int tile,Vector2 at,float tilt,float scale,Color ink,bool left){
        if(tile<TerraPage){Stamp(b,tile,at,tilt,scale,ink,left);return;}
        int k=tile-TerraPage;
        b.Draw(TexturePages.Image("Remnant/TerraEcho"),PixelPoint(at,null),new Rectangle(k%4*128,k/4*128,128,128),
            ink,tilt,new Vector2(64),scale*Zoom,left?SpriteEffects.FlipHorizontally:SpriteEffects.None,0);
    }
    private static void Technique(SpriteBatch b,Projectile pr,TrialAvatar a,Vector2 at,Vector2 u,int s){
        int age=TrialShot.Age(pr);
        float kSize=TrialSize.Growth;
        float r=u.ToRotation();
        bool wind=pr.ai[1]>0;
        if(s==TrialShot.Prism){Prism(b,pr,a);return;}
        if(s==TrialShot.Whip){
            var hand=TrialShot.Anchor(a,u);
            Vector2 tail=hand;
            Span<LitEdge> cord=stackalloc LitEdge[TrialShot.Links];
            int count=0;
            for(int i=1;i<=TrialShot.Links;i++){
                var end=TrialShot.Cord(hand,u,TrialShot.Length(a.Stage),age,i);
                bool clipped=DuelField.Trim(tail,ref end);
                cord[count++]=new(tail,end,11*kSize);tail=end;
                if(clipped)break;
            }
            GodStrike.Plates(b,Main.screenPosition,cord[..count],age>=8&&age<=19,true,.76f*kSize,false);
            var prev=tail-Main.screenPosition;
            Stamp(b,FlightEdge,prev,r,.9f*kSize,ember);
            if(!wind)Barb(b,prev,u,6,1);
            Stamp(b,Spark,prev,r,.63f+.62f*Sin(age*PI/28),Color.LightCyan);
            return;
        }
        if(TrialShot.IsEcho(s)){
            var source=TrialShot.EchoForm(s);
            int face=TrialShot.SourceFace(pr,a);
            Color trail=source!=TrialMove.Signature?Forms[(int)source]:
                face==6?Color.MediumPurple:face==5?Color.Wheat:Shade(a);
            trail=Danger(trail);
            float alpha=wind?S((age+1)/18f):1;
            int pose=age<23?0:age<32?1:age<43?2:3;
            int blade=TrialShot.Weapon(pr);
            bool paired=blade is OrbitDeck.Zenith or OrbitDeck.Fractal;
            int tile=EchoBlade(face,blade,pose,source is TrialMove.Signature or TrialMove.Nebula,wind);
            Color armor=paired?Color.White:hot;
            float tilt=u.X<0?MathHelper.WrapAngle(r-PI):r;
            // The echo carries baked-in steel. Keep it on the front side
            // of vertical through the raised and lowered wrist poses.
            if(EdgePose.Curved(EdgePose.Skin(face)))tilt=Math.Clamp(tilt,-.53f,1.23f);
            if(wind){
                float gap=Max(0,61*kSize-Vector2.Dot(pr.Center-a.NPC.Center,u));
                if(gap<305)Forecast(b,at+u*gap,at+u*305,trail,.19f+.5f*alpha,gap<=0);
                if(gap>0){
                    TrialGuide.Head(b,StagePoint(at+u*gap),u,trail*(.37f+.55f*alpha));
                    Stamp(b,24,at+u*gap,r,.29f,Color.White*alpha);
                    return;
                }
                EchoStamp(b,tile,at-u*(12*(1-alpha)),tilt*.47f,(.56f+.69f*alpha)*kSize,armor*(.68f*alpha),u.X<0);
                Stamp(b,24,at,0,.59f*alpha,Color.LightCyan);
            }else{
                float Fade(Vector2 v)=>S((Vector2.Distance(v,a.NPC.Center-Main.screenPosition)/kSize-35)/61);
                float show=Fade(at);
                if(show<1)TrialGuide.Head(b,StagePoint(at),u,trail*(1-show));
                if(show>.02f)Wake(b,at,u,trail*show,age,1.72f);
                for(int j=3;j>0;j--){
                    var echo=at-u*(j*23);
                    float ink=Fade(echo)*show;
                    if(ink>.02f)EchoStamp(b,tile,echo,tilt*.47f,1.25f*kSize,trail*((.32f-.072f*j)*ink),u.X<0);
                }
                if(show>.01f)EchoStamp(b,tile,at,tilt*.47f,1.25f*kSize,armor*((paired?.97f:.90f)*show),u.X<0);
                Stamp(b,24,at,r,.44f,Color.LightSalmon);
                Barb(b,at+u*23,u,7,show);
            }
            return;
        }
        if(s==TrialShot.Reflection){MirrorRound(b,pr,a.Stage,at,u,age,kSize);return;}
        if(s==TrialShot.Return){
            Color parried=ember;
            if(wind){
                Forecast(b,at,at+u*180,parried,.58f);
                Stamp(b,Dial,at,age*.13f,.41f,parried);
            }else Wake(b,at,u,parried,age,1.32f);
            TrialGuide.Head(b,StagePoint(at),u,parried,2);
            if(!wind)Barb(b,at+u*13,u,6,1);
            Stamp(b,Spark,at,r,.61f,Color.White);
            return;
        }
        if(s==TrialShot.Spell){
            // One silhouette per shot. No second cutout crossing the hand.
            float phase=(pr.identity&int.MaxValue)%6+age*.057f;
            Color tone=Danger(a.Stage==4?Spectrum(phase):Motes[a.Stage]);
            if(!wind){
                float size=TrialShot.SpellSize(a.Stage,age);
                float tail=Min(1.05f*size,Max(0,age-TrialShot.Delay(a.Stage))*8);
                if(tail>0&&a.Stage==4){
                    // The vanilla Rainbow Rod mask is white. Carry its phase
                    // along the trail without adding another projectile.
                    for(int k=5;k>0;k--)
                        Beam(b,at-u*(tail*k*.2f),at-u*(tail*(k-1)*.2f),Danger(Spectrum(phase+.73f*k))*(1-.13f*k),8-k);
                    Stamp(b,Bloom,at,0,size/116,tone*.6f);
                }else if(tail>0){
                    var middle=at-u*(tail*.44f);
                    Beam(b,at-u*tail,middle,tone*.32f,2);
                    Beam(b,middle,at,tone*.68f,4);
                }
                // Mark the live centre of hollow or rotating native frames.
                if(a.Stage is 2 or 6){
                    Stamp(b,Bloom,at,0,size/132,tone*.48f);
                    Stamp(b,Spark,at,age*.08f,size/235,Color.White*.86f);
                }
            }
            SpellFlight(b,a,at,r,age,wind?.72f:1,pr.identity,tone);
            if(!wind){
                float span=TrialShot.SpellSize(a.Stage,age);
                // The vanilla pine needle is deep green. Keep its contour and
                // place a narrow lit vein along the actual flight axis.
                if(a.Stage==5){
                    Beam(b,at-u*(span*.28f),at+u*(span*.27f),Motes[5]*.82f,3);
                    Beam(b,at-u*(span*.07f),at+u*(span*.27f),Color.LightYellow*.9f,2);
                }
                Barb(b,at+u*Math.Clamp(span*.29f,8,23),u,5,.96f);
            }
            return;
        }
        Color c=s switch{
            TrialShot.Flare=>Forms[1],TrialShot.Left or TrialShot.Right=>Forms[5],_=>Forms[2]};
        c=Danger(c);
        bool thrown=s is TrialShot.Left or TrialShot.Right;
        if(wind){
            Forecast(b,at,at+u*234,c,.50f);
            Stamp(b,24,at,0,.51f,c);
        }else{
            for(int j=1;j<=4;j++){
                var p=at-u*(j*8);
                Color tint=c;
                Beam(b,p,p+u*9,tint*(.78f-j*.15f),j==1?3:2);
                if(j%2==0)Stamp(b,24,p,r,.17f,tint*(.78f-.10f*j));
            }
        }
        if(!wind){
            Wake(b,at-u*8,u,c,age,1.12f);
            Stamp(b,FlightEdge,at,r,.85f,c*.7f);
        }else Stamp(b,Dial,at,-r+age*.08f,.37f,c*.62f);
        if(thrown){
            var kit=ThrowKit(a.Stage,TrialShot.SourceFace(pr,a));
            // Spinning pairs counter-rotate. Knives and spears keep the tip
            // along the actual velocity, including the short guidance turn.
            bool axial=a.Stage==7||kit.shot==Terraria.ID.ProjectileID.ShadowFlameKnife;
            float spin=axial?PI/2:kit.angle+(wind?0:age*(s==TrialShot.Left?-.31f:.31f));
            NativeFrame(b,kit.shot,true,0,at,new Vector2(.5f),kit.flying*kSize,r+spin,Color.White*(wind?.72f:1));
        }else if(s==TrialShot.Flare){
            // Borrow one arrow frame only. No vanilla AI, extra spawns or debuffs.
            int id=a.Stage switch{
                2=>ProjectileID.FireArrow,3=>ProjectileID.HellfireArrow,
                4=>ProjectileID.HolyArrow,
                5=>TrialShot.SourceFace(pr,a)==6?ProjectileID.VenomArrow:ProjectileID.IchorArrow,
                6=>ProjectileID.ChlorophyteArrow,7=>ProjectileID.MoonlordArrow,
                _=>throw new ArgumentOutOfRangeException(nameof(a.Stage))
            };
            NativeFrame(b,id,true,0,at,new Vector2(.5f),44*kSize,r+PI/2,Color.White*(wind?.72f:1));
        }else if(s==TrialShot.Rift&&b!=null&&!Main.dedServ){
            // Share the ammunition of the current tier, but never its mirror
            // muzzle or telegraph. Keep a two-pixel streak readable at any zoom.
            var gun=Rifle(a.Stage);
            var ink=Color.White*(wind?.72f:1);
            if(a.Stage==6)NativeFrame(b,gun.shot,true,age/4,at,new Vector2(.5f),32*kSize,r+PI/2,ink);
            else{
                var texture=Native(gun.shot,true);
                var frame=texture.Frame(1,Math.Max(1,Main.projFrames[gun.shot]),0,0);
                var profile=RoundProfile(kSize);
                float wide=Math.Clamp(profile.length*frame.Width/frame.Height,profile.shaft,profile.crest);
                var end=at-u*(profile.length*.5f);
                Beam(b,end,at+u*(profile.length*.5f),wine*(wind?.58f:.89f),wide+4);
                b.Draw(texture,StagePoint(at),frame,ink,r+PI/2,frame.Size()*.5f,
                    new Vector2(wide/frame.Width,profile.length/frame.Height)*Zoom,SpriteEffects.None,0);
            }
        }
        if(!wind)Barb(b,at+u*16,u,6,1);
    }
}

