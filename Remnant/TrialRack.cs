using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using System.Collections.Generic;
using Terraria.ModLoader;
using System;
using static System.MathF;
using static Microsoft.Xna.Framework.Graphics.SpriteEffects;

namespace ProjectZenith.Common;
public partial class TrialAvatar {
    // Client cosmetics have no input into attack selection, position or hitboxes.
    internal WingMotion Rack;
    internal int LegPose {get; private set;}
    private float stride;
    internal float TorsoLean,HelmPitch,LegTrail,ArmLead;
    internal Vector2 FloatOffset;
    internal Vector2 Socket(Vector2 at,float x,float y)=>at+new Vector2(x,y).RotatedBy(TorsoLean);
    // Aim from the neck instead of pitching the whole torso toward the cursor.
    // Acceleration drives the shoulder first, then the boots catch up.
    private Vector2 lastSpeed;
    internal int SwordReturn{get;private set;}=12;
    private void Articulate(int d,Vector2 v){
        var delta=NPC.HasValidTarget?Main.player[NPC.target].Center-NPC.Center:focus-NPC.Center;
        float view=Atan2(delta.Y+15,Abs(delta.X)+14);
        float pitch=Math.Clamp(view*.62f,-.40f,.45f)*d;
        float age=Tick-Warn;
        bool casting=InRite&&RiteFrame>81;
        if(casting){
            var eye=CastDir;
            pitch=Stage==7?eye.Y*eye.X*.29f:eye.Y*.43f*Math.Clamp(eye.X*3,-1,1);
        }
        if(Countering)age=RiteArt.CounterBeat(Answer-CounterLeft)-4;
        float coil=Clock>=78&&!InRite&&!Recovering&&age<0?
            ZenithMotion.Ease((age+18)/16f):0;
        float drive=Clock>=78&&!InRite&&!Recovering&&age>=0&&age<25?Sin(PI*age/25f):0;
        float vx=Math.Clamp(v.X/19f,-1,1),vy=Math.Clamp(v.Y/15f,-1,1);
        float accel=Math.Clamp((v.X-lastSpeed.X)/11f,-1,1);
        float low=0;
        float lean= .14f*vx+.056f*accel+.044f*vy*d-.105f*coil*d+.078f*drive*d;
        if(!InRite&&!Recovering&&(Countering||DrawSide!=0)){
            float beat=Countering?RiteArt.CounterBeat(Answer-CounterLeft):age;
            float draw=Countering?ZenithMotion.Ease(beat/4):ZenithMotion.Ease((beat+22)/17);
            float snap=ZenithMotion.Ease((beat-(Countering?3:0))/(Countering?7:11));
            float relax=ZenithMotion.Ease((beat-(Countering?13:20))/(Countering?6:15));
            float tension=draw*(1-snap),push=snap*(1-relax);
            // Hold the crouch through the bright edge. Shoulders unwind before the feet do.
            low=draw*(1-ZenithMotion.Ease((beat-(Countering?11:16))/(Countering?7:16)));
            lean=.065f*vx+.035f*accel+d*(.195f*low-.08f*Sin(PI*snap)-.085f*Sin(PI*relax));
            pitch+=d*(.18f*tension-.10f*push);
            drive=push;coil=tension;
        }
        if(casting)lean+=.065f*CastDir.X;
        TorsoLean=MathHelper.Lerp(TorsoLean,Math.Clamp(lean,-.23f,.23f),.26f);
        HelmPitch=MathHelper.Lerp(HelmPitch,pitch*.84f+TorsoLean*.16f,.22f);
        LegTrail=MathHelper.Lerp(LegTrail,.31f*vx+.085f*accel-.055f*vy*d,.18f);
        ArmLead=MathHelper.Lerp(ArmLead,-2.6f*coil+4.3f*drive+.9f*vx*d,.34f);
        float breath=Sin((Clock+RiteFrame)*.069f)*1.3f;
        Vector2 pose=new(vx*1.5f-2.2f*d*coil,breath+1.65f*coil-1.85f*drive+1.2f*vy);
        if(!InRite&&!Recovering&&(Countering||DrawSide!=0))pose+=new Vector2(d*(-2.7f*coil+3.5f*drive),5.6f*low-1.65f*coil+1.85f*drive);
        FloatOffset=Vector2.Lerp(FloatOffset,pose,.23f);
        lastSpeed=v;
    }
    private void UpdatePose(){
        int dir=NPC.spriteDirection<0?-1:1;
        var v=NPC.velocity;
        Rack.Update(dir,v.X,v.Y,true,InRite,NPC.width);
        SwordReturn=Countering||DrawSide!=0?0:Math.Min(12,SwordReturn+1);
        Articulate(dir,v);
        float target=Dash||Evading||Breaking?1f:Math.Clamp((Abs(v.X)-2)/16f,0f,1f);
        if(v.Y< -4&&Abs(v.Y)>Abs(v.X))target=0;
        stride+=Math.Clamp(target-stride,-.14f,.20f);
        LegPose=stride>(LegPose==2?.63f:.80f)?2:stride>(LegPose>0?.17f:.29f)?1:0;
    }
}
public sealed partial class CelestialArt {
    internal static Texture2D RackSheet(int key){
        if(key is >=5 and <=9)return TrialHorizon.Sheet;
        if(key==4)return TexturePages.Image("Art/EmpyreanWell");
        if(key==1)return halo.Value;
        if(key==2||key==3)return Material(key+1,"Arcs");
        bool small=key/10 is 2 or 4,lit=key>=30;
        int skin=EdgePose.Skin(key%10);
        if(skin==0)return small?(lit?compactReady:folded).Value:(lit?ready:pinion).Value;
        return Material(skin,small?(lit?"FoldedReady":"Folded"):(lit?"Ready":"Pinion"));
    }
}
internal static partial class RiteArt {
    private const float Figure=TrialSize.Authored;
    private static void Fabric(SpriteBatch b,int page,Vector2 pivot,Rectangle crop,Color hue,
        float rotation,Vector2 origin,Vector2 scale,SpriteEffects effect,
        List<DrawData> queue=null,Vector2? anchor=null){
        if(queue!=null){
            queue.Add(new DrawData(CelestialArt.RackSheet(page),Snap(pivot),crop,hue,rotation,origin,scale,effect,0));
            return;
        }
        pivot=page==9?StagePoint(pivot):PixelPoint(pivot,anchor);
        b.Draw(CelestialArt.RackSheet(page),pivot,crop,hue,rotation,origin,scale*Zoom,effect,0);
    }
    // Same projected ring and per-socket geometry as the hidden-apparition
    // player. Multiply local coordinates once, around the chest centre.
    internal static void Regalia(SpriteBatch b,int face,Vector2 p,float size,Color tint,float t,
        WingMotion m,bool ready=false,float emerge=1,int form=0,
        List<DrawData> queue=null,float wingOpacity=1,float ringOpacity=1){
        int rank=Suit(face),pairs=Ascent.PairCount(rank);
        if(pairs==0)return;
        float cast=ZenithMotion.Ease(m.Cast);
        Vector2 hub=CelestialRig.HaloCenter(m,t,0,cast,false);
        var compact=ZenithMotion.Compact(m,1);
        float blend=ZenithMotion.Ease((compact-.15f)/.70f);
        Span<WingBlade> rack=stackalloc WingBlade[6];
        ZenithMotion.Wings(rack,m,t,hub,1,pairs);
        int skin=EdgePose.Skin(face);
        foreach(var sword in rack){
            if(sword.Index%3>=pairs)continue;
            int shine=rank==2&&m.LiftAge is >0 and <=15?m.LiftAge:-1;
            Vector2 at=p+(hub+(sword.Grip-hub)*(.55f+.45f*emerge))*size;
            float opacity=sword.Light*wingOpacity;
            if(opacity<=0)continue;
            float lower=1-blend*opacity;
            if(blend<1)Pinion(b,face,skin,at,sword,size,tint*(opacity*(1-blend)/Max(.0001f,lower)),false,shine,queue);
            if(blend>0)Pinion(b,face,skin,at,sword,size,tint*(opacity*blend),true,shine,queue);
        }
        float open=ZenithMotion.Aperture(m);
        int step=Math.Clamp((int)Round(open*8),0,8);
        if(ringOpacity<=0||rank<3||rank==3&&step==0)return;
        float yaw=ZenithMotion.Side(m)*(1-open);
        int frame=ZenithMotion.HaloFrame(m),row=ready?1:0;
        float intensity=ready?.96f+.04f*Sin(t*4):.98f;
        if(rank<=4){
            int arc=rank==3||cast<=0?3:cast>=.75f*open?1:cast>.25f*open?0:3;
            row=4*step+arc;
            if(rank==4){
                float reveal=ZenithMotion.Ease(step/8f);
                float hi=MathHelper.Lerp(.63f,1,reveal),lo=MathHelper.Lerp(.38f,.90f,reveal);
                intensity*=MathHelper.Lerp(lo,hi,.5f-.5f*Cos(MathHelper.TwoPi*(Main.GameUpdateCount%30)/30f))/hi;
            }
        }
        var ratio=new Vector2(44f/52,48f/56)*((1-.12f*compact)*size);
        var page=rank>4?1:rank-1;
        var rect=new Rectangle(frame*52,row*56,52,56);
        if(form>0){
            if(rank>4)rect.Y+=(form-1)*112;
            else{
                rect.X+=(rank-3)*416;rect.Y+=576;
                tint=Color.Lerp(Forms[form],Color.White,.12f)*(tint.A/255f);
            }
            page+=4;
        }
        Fabric(b,page,p+hub*size,rect,tint*(intensity*ringOpacity),
            -.095f*yaw*m.Run,new Vector2(26,28),ratio,yaw>0?FlipHorizontally:None,queue);
    }
    private static void Pinion(SpriteBatch b,int face,int skin,Vector2 at,WingBlade blade,float size,
        Color tint,bool folded,int shine,List<DrawData> queue){
        bool padded=skin is 2 or 3 or 12;
        int span=folded?(padded?44:32):(padded?56:42);
        var mount=EdgePose.Pinion(skin,span,folded,blade.Angle,blade.Scale*size);
        int page=(folded?20:10)+face+(shine<0?0:20);
        Fabric(b,page,at,new Rectangle(Math.Max(0,shine)*span,0,span,span),tint,
            mount.angle,mount.pivot,new Vector2(mount.zoom),mount.flip,queue);
    }
    // Briefly project the *new* rack at the shoulders when the helmet
    // locks. No gear is equipped, and a plain Tier I has no sockets.
    internal static void Unfurl(List<DrawData> queue,int face,int direction,float time,
        Vector2 anchor,float seconds,float wingOpacity,float ringOpacity){
        float reveal=Ceremony.Step(.605f,.710f,time);
        float scale=Ceremony.Step(.58f,.75f,time);
        float leave=Ceremony.Step(.86f,.956f,time);
        float power=reveal*(1-leave);
        if(face is 5 or 6)ringOpacity*=Ceremony.Step(.685f,.795f,time);
        if(power<.002f||face==0)return;
        WingMotion rack=new(){Facing=direction,Air=scale,LiftAge=1+(int)Round(14*scale)};
        float weight=.78f+.22f*scale+.043f*Sin(PI*scale);
        Regalia(null,face,anchor,ProjectZenith.Common.Regalia.Size*weight,
            Color.White*power,seconds,rack,false,scale,0,queue,wingOpacity,ringOpacity);
    }
    private static void Harness(SpriteBatch b,TrialAvatar a,Vector2 p,float t,float fade=1,float unfold=1){
        Regalia(b,a.Face,p,Figure,Color.White*fade,t,a.Rack,a.Fourth,unfold,a.Form);
        TrialSeal(b,a,p,t,fade);
    }
    private static void Airframe(SpriteBatch b,TrialAvatar a,int body,Vector2 p,float opacity,bool left,bool jointed=false){
        FlightImage(b,a,body,p,Color.White*opacity,left,jointed);
    }
    // The departing image uses the same joints, without retaining an NPC
    // reference after the server has released its slot.
    internal readonly record struct RigPose(int Face,int LegPose,float TorsoLean,float HelmPitch,float LegTrail){
        internal static RigPose From(TrialAvatar a)=>new(a.Face,a.LegPose,a.TorsoLean,a.HelmPitch,a.LegTrail);
        internal Vector2 Socket(Vector2 p,float x,float y)=>p+new Vector2(x,y).RotatedBy(TorsoLean);
    }
    private static void FlightImage(SpriteBatch b,TrialAvatar a,int body,Vector2 p,Color tint,bool left,bool jointed=false,bool skipHelm=false,bool bothArms=false,SideSword? sword=null,bool ghost=false){
        float balance=0;
        if(jointed){
            float age=a.Countering?CounterBeat(TrialAvatar.Answer-a.CounterLeft):a.Tick-a.Warn;
            float press=S((age+21)/15f)*(1-S((age-6)/19f));
            balance=a.InRite?.14f+.06f*a.CastDir.Y:
                (a.Countering||a.DrawSide!=0)?.31f*press:
                a.Dash?.33f:.055f*Sin(a.Clock*.11f);
        }
        var source=jointed&&!ghost&&a.FuryLevel>0?a:null;
        FlightImage(b,RigPose.From(a),body,p,tint,left,balance,jointed,skipHelm,bothArms,sword,source);
    }
    private static void FlightImage(SpriteBatch b,RigPose a,int body,Vector2 p,Color tint,bool left,float balance,bool jointed=false,bool skipHelm=false,bool bothArms=false,SideSword? sword=null,TrialAvatar source=null,float goldExit=0){
        // Each piece has a physical joint. Both plates overlap at the neck
        // and belt. Only the shared root is snapped; do not round each layer.
        var at=Snap(p);
        var flip=left?FlipHorizontally:None;
        int id=Plate(body)-256,side=left?-1:1;
        // The native cyan / solar rows contain the complete jewel and lens shading.
        // Keep the attack row for arms, weapons, legs and their occlusion.
        int glass=source==null?id:source.Face+(source.FuryLevel==2?9:0);
        var sheet=Frame(256+id);
        // Route intact joint sprites around the intact armour. Splitting
        // the plate changes point-sampling ties at fractional actor scales.
        var near=sword?.Near??0;
        if(sword.HasValue&&near!=ArmParts.All)sword.Value.Draw(b,a,p,side,ArmParts.All^near);
        int boot=a.LegPose==0?256+id:336+a.Face+(a.LegPose-1)*9;
        var lower=Frame(boot);
        var breast=new Rectangle(1024+(id%8)*64,3200+(id/8)*64,64,64);
        Vector2 hip=at+new Vector2(0,23).RotatedBy(a.TorsoLean);
        b.Draw(Atlas,StagePoint(hip),new Rectangle(lower.X,lower.Y+85,128,43),tint,a.LegTrail,new Vector2(64,2),Zoom,flip,0);
        if(jointed){
            // The empty sleeve is cut from this exact suit and material.
            // Swing it from its pauldron so the withdrawing hand clears it.
            Vector2 joint=new(-15*side,-1.5f);
            if(!bothArms)b.Draw(Joints,StagePoint(at+joint.RotatedBy(a.TorsoLean)),new Rectangle(576+(id%9)*64,(id/9)*96,64,88),
                tint,a.TorsoLean+side*(balance+.29f*a.LegTrail*side),new Vector2(32,64)+joint,
                new Vector2(Zoom),flip,0);
            b.Draw(Joints,StagePoint(at),new Rectangle((glass%9)*64,(glass/9)*96,64,88),tint,a.TorsoLean,
                new Vector2(32,64),new Vector2(Zoom),flip,0);
            if(goldExit>0)b.Draw(Joints,StagePoint(at),new Rectangle(a.Face*64,96,64,88),tint*goldExit,
                a.TorsoLean,new Vector2(32,64),new Vector2(Zoom),flip,0);
        }else{
            b.Draw(Atlas,StagePoint(at),new Rectangle(sheet.X,sheet.Y+64,128,24),tint,a.TorsoLean,new Vector2(64,0),Zoom,flip,0);
            b.Draw(Atlas,StagePoint(at),breast,tint,a.TorsoLean,new Vector2(32,64),Zoom,flip,0);
        }
        if(!skipHelm){
            Helmet(b,a,glass,at,side,tint);
            if(goldExit>0)Helmet(b,a,9+a.Face,at,side,tint*goldExit);
            if(source!=null)TrialLights(b,source,a,at,hip,side,tint.A/255f);
        }
        if(near!=0)sword.Value.Draw(b,a,p,side,near);
    }
    // The single and twin 360-degree casts draw the helmet last, above the arms.
    private static void Helmet(SpriteBatch b,TrialAvatar a,int id,Vector2 at,int side,Color tint){
        var rig=RigPose.From(a);
        int level=a.FuryLevel;
        Helmet(b,rig,level==0?id:a.Face+(level==2?9:0),at,side,tint);
        if(level!=0)TrialLights(b,a,rig,at,rig.Socket(at,0,23),side,tint.A/255f);
    }
    private static void Helmet(SpriteBatch b,RigPose a,int id,Vector2 at,int side,Color tint){
        var helm=new Rectangle(1024+(id%8)*64,3648+(id/8)*64,64,64);
        var neck=new Vector2(side*4,-10);
        b.Draw(Atlas,StagePoint(at+neck.RotatedBy(a.TorsoLean)),helm,tint,a.HelmPitch,new Vector2(32,64)+neck,Zoom,side<0?FlipHorizontally:None,0);
    }
}
