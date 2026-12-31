using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;
using ReLogic.Content;
using static System.MathF;

namespace ProjectZenith.Common;

internal static partial class RiteArt {
    private static Texture2D Joints=>ModContent.Request<Texture2D>("ProjectZenith/Remnant/TrialJoints",AssetRequestMode.ImmediateLoad).Value;

    // Express the belt draw in torso coordinates. As the wrist crosses
    // the body, the projected upper arm folds in and the elbow rises.
    // Other casts, the retreat salute and the far sleeve stay independent.
    internal static Vector2 DrawElbow(RigPose a,Vector2 p,Vector2 hand,int d,float press){
        var wrist=(hand-p).RotatedBy(-a.TorsoLean);
        float fold=Math.Clamp(press,0,1)*S((20-d*wrist.X)/17);
        return a.Socket(p,d*(18-4*fold),10-.75f*fold);
    }

    [Flags]
    private enum ArmParts { Upper=1,Elbow=2,Forearm=4,All=Upper|Elbow|Forearm }
    // The shoulder owns the first segment, the hand owns the distal cuff.
    // Keep the width of both lames in screen space as the elbow turns.
    private static void Sleeve(SpriteBatch b,TrialAvatar a,Vector2 p,Vector2 hand,int d,
        float alpha=1,float bend=0,float casting=0,float? side=null,bool paired=false,bool drawing=false)=>
        Sleeve(b,RigPose.From(a),p,hand,d,alpha,bend,casting,side,paired,drawing);
    private static void Sleeve(SpriteBatch b,RigPose a,Vector2 p,Vector2 hand,int d,
        float alpha=1,float bend=0,float casting=0,float? side=null,bool paired=false,bool drawing=false,Color? dye=null,ArmParts parts=ArmParts.All){
        float lead=side??d;
        var shoulder=a.Socket(p,lead*13,-1.5f);
        if(paired)shoulder.Y+=Math.Clamp((hand.Y-p.Y)*.16f,-5,5)*casting;
        Vector2 span=hand-shoulder;
        Vector2 guide=span.SafeNormalize(new Vector2(d,0));
        Vector2 normal=new(-guide.Y*lead,guide.X*lead);
        float fold=S((24-span.Length())/18);
        var elbow=Vector2.Lerp(shoulder,hand,.48f)+normal*(4+5*fold);
        // The withdrawing hand crosses the belt. Do not solve the elbow on
        // the other side of the chest at the reversal of the wrist.
        var low=drawing?DrawElbow(a,p,hand,d,bend):a.Socket(p,(paired?lead:d)*(18+3*bend),10+3*bend);
        elbow=Vector2.Lerp(elbow,low,Math.Clamp(1-casting,0,1));
        Color tint=(dye??Color.White)*alpha;
        void Joint(Vector2 from,Vector2 to,int x,int width,int origin,float thickness){
            Vector2 axis=to-from;
            float angle=axis.LengthSquared()<.04f?0:axis.ToRotation();
            // Cover the full span during a high cast or a cross-body draw.
            // The shared elbow and fist hide the 3/4 texel end overlaps.
            var sx=MathF.Max(axis.Length()/(width-7),.58f);
            b.Draw(Joints,StagePoint(from),new Rectangle(64*a.Face+x,576,width,12),tint,angle,
                new Vector2(origin,6),new Vector2(sx,thickness)*Zoom,d<0?SpriteEffects.FlipVertically:SpriteEffects.None,0);
        }
        if((parts&ArmParts.Upper)!=0)Joint(shoulder,elbow,0,19,3,1);
        if((parts&ArmParts.Elbow)!=0)
            b.Draw(Joints,StagePoint(elbow),new Rectangle(a.Face*64+45,576,15,11),tint,a.TorsoLean,
                new Vector2(7,5),new Vector2(.83f*Zoom),d==1?SpriteEffects.None:SpriteEffects.FlipHorizontally,0);
        if((parts&ArmParts.Forearm)!=0)Joint(elbow,hand,23,19,3,1);
    }

    // The guard, grip and tip are three projections of the same blade.
    // These are wrist coordinates in the original 150% torso space. Leave
    // the shoulder and elbow sockets alone. The forearm swings OUT on the
    // way up, so the glove never cuts back through the elbow.
    internal const float CarryPitch=.66f,ReadyPitch=-.40f;
    internal static float FacingPitch(int d,float pitch)=>d>0?pitch:PI-pitch;
    internal static Vector2 CarryHand(RigPose rig,Vector2 p,int d,float lead,float low,float raisedY=10){
        float sweep=4*low*(1-low);
        float x=MathHelper.Lerp(22+lead,11.5f+.3f*lead,low)+3*sweep;
        float y=MathHelper.Lerp(raisedY,20.5f,low)+1.5f*sweep;
        return rig.Socket(p,d*x,y);
    }
    // The original draw occupies [-22,35]. Fit the lift into even the
    // shortest tell and settle after the last 3D row, without retiming it.
    internal static (float low,float pitch) DrawCarry(float age){
        float hand=age<0?1-S((age+34)/9f):S((age-35)/12f);
        float tip=age<0?1-S((age+33)/8f):S((age-35)/11f);
        return (hand,MathHelper.Lerp(ReadyPitch,CarryPitch,tip));
    }
    // An instant counter has no advance tell. Its first four ticks lift
    // the blade. The same old draw curve then reaches full extension at
    // tick 15, one tick before the projectile starts dealing damage.
    internal static float CounterBeat(float tick)=>tick<=9?tick-4:
        tick<=15?5+(tick-9)*(7f/6):12+(tick-15)*(7f/4);
    internal static float LiftAge(float beat,bool answer)=>answer?-34+(beat+4)*2.25f:beat;
    // Raising the weapon does not bring the far hand through the waist.
    // Only the turn into the cut takes it around the flank. The projected
    // wrist leads the draw and goes back behind the belt during recovery.
    private readonly record struct SideSword(Vector2 Hand,float Turn,float Front=0,
        float Opacity=1,float Swing=0,float Light=0,Color? Dye=null,
        DrawPose? Arc=null,float Trail=0,Color? Tone=null){
        internal ArmParts Near=>Front>=.78f?ArmParts.All:
            Front>=.44f?ArmParts.Forearm|ArmParts.Elbow:Front>=.12f?ArmParts.Forearm:0;
        internal static SideSword Crossing(DrawPose pose,float trail=0,Color? tone=null){
            float front=S(pose.Gather/.56f)*(1-S(pose.Settle));
            return new(pose.Hand,pose.Angle,front,Arc:pose,Trail:trail,Tone:tone);
        }
        internal void Draw(SpriteBatch b,RigPose rig,Vector2 p,int d,ArmParts parts){
            if(Arc is DrawPose pose){
                DrawCrossing(b,rig,p,d,pose,Trail,Tone,parts);
                return;
            }
            Sleeve(b,rig,p,Hand,d,Opacity,dye:Dye,parts:parts);
            if((parts&ArmParts.Forearm)!=0)DrawSteel(b,rig.Face,Hand,d,Turn,Opacity,Swing,Light,Dye);
        }
    }
    private static SideSword Carry(RigPose rig,Vector2 p,int d,float lead,float age){
        var (low,pitch)=DrawCarry(age);
        return new(CarryHand(rig,p,d,lead,low),FacingPitch(d,pitch));
    }

    // Rejoin the current action from the raised pose. Recover on the
    // visual tick clock only, with no input to AI, collision or networking.
    internal static (Vector2 hand,float angle) SwordStance(RigPose rig,Vector2 p,int d,
        float lead,float low,float raisedY,float angle,int resume,Vector2 offset=default){
        float arm=S(resume/12f),blade=S(resume/11f);
        var hand=CarryHand(rig,p,d,lead,low*arm,MathHelper.Lerp(10,raisedY,arm))+offset*arm;
        float ready=FacingPitch(d,ReadyPitch);
        return (hand,resume>=11?angle:ready+MathHelper.WrapAngle(angle-ready)*blade);
    }
    private static void Strike(SpriteBatch b,TrialAvatar a,Vector2 p,int d,float low,float raisedY,
        float angle,float alpha,float swing,float light,Vector2 offset=default){
        var (hand,turn)=SwordStance(RigPose.From(a),p,d,a.ArmLead,low,raisedY,angle,a.SwordReturn,offset);
        swing*=S(a.SwordReturn/6f);
        var sword=new SideSword(hand,turn,S(swing*3),alpha,swing,light);
        FlightImage(b,a,a.SuitTile,p,Color.White*alpha,d<0,true,sword:sword);
    }

    // Yaw through the camera is continuous. Keep the wrist end covered,
    // and let the blade pass across the belt before the draw.
    internal readonly record struct DrawPose(Vector2 Hand,Vector2 Guard,Vector2 Tip,
        float Angle,Vector2 Scale,float Depth,float Bind,float Pull,float Settle,float Gather,int Row);
    internal static DrawPose DrawGeometry(TrialAvatar a,Vector2 p,int d,float age,bool answer){
        if(!answer)age=StrokeClock(age);
        float gather=answer?S(age/4):S((age+22)/17);
        float pull=answer?S((age-5)/7):S((age-3)/10);
        float settle=answer?S((age-13)/6):S((age-20)/15);
        float bind=answer?S((age-3)/7):S((age-1)/9);
        float tuck=Sin(PI*gather),snap=Sin(PI*pull),recoil=Sin(PI*settle);
        float gx=MathHelper.Lerp(22+a.ArmLead,-2,gather);
        float gy=MathHelper.Lerp(10,13,gather)+4*tuck;
        gx=MathHelper.Lerp(gx,33,bind);
        gy=MathHelper.Lerp(gy,3,bind)+5*snap;
        gx=MathHelper.Lerp(gx,22+a.ArmLead,settle)-3*recoil;
        gy=MathHelper.Lerp(gy,10,settle)-3*recoil;
        var hand=a.Socket(p,d*gx,gy);
        // Sample the same perspective camera that baked the 3D mesh. Select
        // the visual stroke clock, preserving the original counter and release tick.
        float g=Math.Clamp(answer?age/4:(age+22)/17,0,1);
        float o=Math.Clamp(answer?(age-5)/7:(age-3)/10,0,1);
        float r=Math.Clamp(answer?(age-13)/6:(age-20)/15,0,1);
        int row=(int)Round(17*g+10*o+15*r);
        var axis=BladeViews.Axis[row];
        var hilt=Hilt(a.Face);
        var guard=hand+Lens(axis,d,hilt);
        var tip=hand+Lens(axis,d,hilt+WeaponScale*Tip(a.Face));
        return new(hand,guard,tip,(guard-hand).ToRotation(),
            new Vector2(WeaponScale*(guard-hand).Length()/hilt,WeaponScale),axis.Z,bind,pull,settle,gather,row);
    }
    private static Vector2 Lens(Vector3 axis,int direction,float distance)=>
        new Vector2(axis.X*direction,axis.Y)*(distance*BladeViews.Lens/(BladeViews.Lens-axis.Z*distance));

    private static void DrawArmourBlade(SpriteBatch b,int face,DrawPose pose,int d){
        Color tint=Color.Lerp(Color.White,new Color(180,173,224),.30f*Max(0,-pose.Depth));
        View(b,face,pose.Hand,d,pose.Row,0,tint);
    }
    private static Texture2D ViewAtlas=>ModContent.Request<Texture2D>("ProjectZenith/Remnant/BladeViews",AssetRequestMode.ImmediateLoad).Value;
    // The title player retains the original complete Zenith inlay.
    private static Texture2D ReleasedEdge=>ModContent.Request<Texture2D>("ProjectZenith/Art/ZenithHeld",AssetRequestMode.ImmediateLoad).Value;
    private static Texture2D OrdinaryEdge=>ModContent.Request<Texture2D>("ProjectZenith/Remnant/HandSteel",AssetRequestMode.ImmediateLoad).Value;
    private static void View(SpriteBatch b,int face,Vector2 hand,int d,int row,float angle,Color tint){
        const int w=BladeViews.Width,h=BladeViews.Height,c=BladeViews.Columns;
        int tile=face*BladeViews.Frames+row;
        var frame=new Rectangle(tile%c*w,tile/c*h,w,h);
        b.Draw(ViewAtlas,StagePoint(hand),frame,tint,angle,new Vector2(w*.5f,h*.5f),BladeViews.Pitch*Zoom,
            d<0?SpriteEffects.FlipHorizontally:SpriteEffects.None,0);
    }
    // Both actors keep the same hand anchor. Only the trial uses the larger blade.
    private static Texture2D TrialEdge=>ModContent.Request<Texture2D>("ProjectZenith/Remnant/BossSteel",AssetRequestMode.ImmediateLoad).Value;
    private static SpriteEffects SwordFlip(int face,int d,float angle)=>
        (face==8?d<0:EdgePose.FlipTile(Steel(face),angle))?SpriteEffects.FlipVertically:SpriteEffects.None;
    private static void TrialSword(SpriteBatch b,int face,Vector2 hand,int d,float angle,float size,Color tint){
        Rectangle cell=new((face%3)*128,(face/3)*48,128,48);
        b.Draw(TrialEdge,StagePoint(hand),cell,tint,angle,SpiritSteel.Grip,size*Zoom,SwordFlip(face,d,angle),0);
    }
    // Only an eligible Keeper can select the 16 inlaid frames.
    internal static void HeldBlade(SpriteBatch b,int face,Vector2 hand,int d,float angle,float size,Color tint,
        bool released=false,uint time=0){
        int id=face==8&&released?9+(int)(time%64)/4:face;
        Rectangle cell=new((id%8)*128,(id/8)*48,128,48);
        var flip=SwordFlip(face,d,angle);
        b.Draw(OrdinaryEdge,StagePoint(hand),cell,tint,angle,SpiritSteel.Grip,size*Zoom,flip,0);
    }
    internal static void TitleSword(SpriteBatch b,Vector2 hand,float angle,float size,Color tint,uint time){
        b.Draw(ReleasedEdge,StagePoint(hand),SwordAspect.Frame(13+(int)(time%64)),tint,
            angle+MathHelper.PiOver4,new Vector2(8,48),size*Zoom,SpriteEffects.None,0);
    }
}
