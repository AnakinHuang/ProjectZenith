using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using static System.MathF;

namespace ProjectZenith.Common;

// One world-space impression, independent of the freed NPC and the death UI.
// The host sends it before SyncNPC removes the actor. Only the local bones
// are sampled from the slot, so a late packet can use a neutral pose.
public sealed class TrialRetreat : ModSystem {
    internal const int Length=132;
    internal readonly record struct Cue(int Slot,int Face,int Side,int Form,Vector2 Origin){
        internal void Write(BinaryWriter w){
            w.Write((byte)Slot);w.Write((byte)Face);w.Write((sbyte)Side);w.Write((byte)Form);
            w.Write(Origin.X);w.Write(Origin.Y);
        }
    }
    internal readonly record struct Pose(RiteArt.RigPose Bones,WingMotion Rack,int Side,int Form,
        Vector2 Speed,float Offset,float Clock,bool Armed);
    private static Pose pose;
    private static Vector2 source;
    private static bool placed,attended;
    private static int remaining;
    internal static int Age=>Length-remaining;
    internal static void Stop(){remaining=0;pose=default;source=default;placed=attended=false;}
    public override void OnWorldUnload()=>Stop();
    public override void ClearWorld()=>Stop();
    public override void Unload()=>Stop();
    internal static void Send(TrialAvatar boss){
        if(!SoulWorld.Host)return;
        var n=boss.NPC;
        var cue=new Cue(n.whoAmI,boss.Face,n.spriteDirection<0?-1:1,boss.Form,n.Center);
        if(Main.netMode==NetmodeID.Server){
            var msg=SoulWire.Packet(SoulAction.Retreat);
            cue.Write(msg);msg.Send();
        }else Show(cue);
    }
    internal static void Read(BinaryReader r)=>Show(new(r.ReadByte(),r.ReadByte(),r.ReadSByte(),r.ReadByte(),
        new Vector2(r.ReadSingle(),r.ReadSingle())));
    internal static void Show(Cue cue){
        if((uint)cue.Slot>=Main.maxNPCs||(uint)cue.Face>8||(uint)cue.Form>5||Abs(cue.Side)!=1||
            !float.IsFinite(cue.Origin.LengthSquared()))return;
        int d=cue.Side;
        source=cue.Origin;
        if(Main.npc[cue.Slot] is {active:true,ModNPC:TrialAvatar a} && a.Face==cue.Face &&
            a.NPC.DistanceSQ(source)<256*256){
            source+=a.FloatOffset*TrialSize.Growth;
            pose=new(RiteArt.RigPose.From(a),a.Rack,d,cue.Form,a.NPC.velocity,a.ArmLead,a.Clock/60f,
                a.Clock>=78&&!a.InRite&&a.Form==0);
        }else{
            pose=new(new(cue.Face,0,0,0,0),new WingMotion{Facing=d,Air=1,LiftAge=16},d,
                cue.Form,Vector2.Zero,0,0,false);
        }
        attended=DuelField.LocalEntrant;
        remaining=Length;placed=false;
        if(attended&&DuelField.Stage is >=1 and <=7)
            TrialHerald.Cue(TrialMoment.Defeat,DuelField.Stage,Length);
    }
    // Use the actual world position where visible. For a distant final hit
    // only, bring the farewell inside the fallen player's view once. Never
    // attach it to the camera, the mouse or a subsequent respawn.
    internal static Vector2 Place(Vector2 delta,Vector2 half,bool fallen){
        if(!fallen||delta.LengthSquared()>4200f*4200)return delta;
        Vector2 limit=Vector2.Max(new Vector2(64,44),half-new Vector2(110,122));
        float factor=Max(1,Max(Abs(delta.X)/limit.X,Abs(delta.Y)/limit.Y));
        return delta/factor;
    }
    public override void PostUpdateEverything(){
        if(remaining>0&&--remaining==0)Stop();
    }
    public override void ModifyScreenPosition(){
        if(!attended||!placed||remaining<=0||Main.dedServ||Main.gameMenu||Main.mapFullscreen||
           !DuelField.Closing||DuelField.Stage==8)return;
        float center=Main.screenPosition.X+Main.screenWidth*.5f;
        if(MathF.Abs(center-source.X)>4200)return;
        float amount=MathHelper.SmoothStep(0,1,Math.Clamp(Math.Min(Age,remaining)/20f,0,1));
        float focus=DuelMember.FrameX(center,source.X,195);
        Main.screenPosition.X=Round(MathHelper.Lerp(center,focus,amount)-Main.screenWidth*.5f);
    }
    public override void PostDrawTiles(){
        if(remaining<=0||Main.dedServ||Main.gameMenu||Main.mapFullscreen)return;
        var p=Main.LocalPlayer;
        var half=new Vector2(Main.screenWidth,Main.screenHeight)*.5f;
        var center=half+Main.screenPosition;
        var visible=half/Main.GameViewMatrix.Zoom;
        if(!placed){
            source=center+Place(source-center,visible,attended&&p.active&&(p.dead||p.ghost));
            placed=true;
        }
        if(Abs(source.X-center.X)>visible.X+260||Abs(source.Y-center.Y)>visible.Y+360)return;
        var b=Main.spriteBatch;
        b.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,
            DepthStencilState.None,RasterizerState.CullNone,null,Main.GameViewMatrix.TransformationMatrix);
        try{RiteArt.Withdraw(b,source-Main.screenPosition,pose,Age);}
        finally{b.End();}
    }
}

// A salute for a fallen challenger. No energy is returned to a player,
// and the loss title sits above the death message.
internal static partial class RiteArt {
    internal static void Withdraw(SpriteBatch b,Vector2 from,TrialRetreat.Pose last,int age){
        if(age<0||age>=TrialRetreat.Length)return;
        using var pass=new ActorSpace(from);
        int face=last.Bones.Face,d=last.Side;
        float t=age/60f;
        float settle=S(age/16f),lower=S((age-4)/25f),nod=S((age-19)/17f)*(1-S((age-44)/17f));
        float gather=S((age-36)/29f),rise=Math.Clamp((age-60)/36f,0,1);
        float shine=S((age-11)/21f)*(1-S((age-71)/28f)),fade=1-S((age-70)/24f);
        // Arrest the old dash tangent, let the helm dip after the wrist,
        // then push off with the legs a few frames behind the cuirass.
        var residual=Vector2.Clamp(last.Speed,new Vector2(-9,-6),new Vector2(9,6));
        var root=from+residual*(1.9f*(1-Pow(1-settle,.65f)))-new Vector2(d*11*lower,0);
        var p=root+new Vector2(0,6*nod+8*gather-166*rise*rise);
        var glint=new Color(255,215,137);
        var ice=Color.Lerp(Hue(Suit(face)),new Color(102,237,255),.65f);
        if(face==6||face==1)ice=Color.Lerp(ice,new Color(194,155,255),.50f);
        var seal=root+new Vector2(0,47);
        // A foreshortened double orbit below the boots. The stars turn
        // inward as the feathers close, then depart along the same axis.
        float radius=(32+44*S((age-13)/24f))*(1-S((age-57)/27f));
        if(shine>.002f&&radius>0){
            for(int k=0;k<2;k++){
                float r=radius*(1-.20f*k);
                var hue=k==0?ice:glint;
                float spin=t*(k==0?.83f:-1.22f);
                for(int j=0;j<48;j++){
                    float angle=j*PI/24+spin;
                    var a=seal+new Vector2(Cos(angle)*r,Sin(angle)*r*.205f);
                    var z=seal+new Vector2(Cos(angle+PI/24)*r,Sin(angle+PI/24)*r*.205f);
                    if(j%8<6)Beam(b,a,z,hue*(shine*(k==0?.65f:.42f)),k==0?1.6f:1);
                    if(k==0&&j%8==0)Stamp(b,24,a,angle,.25f,hue*shine);
                }
            }
        }
        var beacon=root-new Vector2(0,109);
        float line=S((age-38)/21f)*(1-S((age-79)/31f));
        if(line>.001f){
            var trace=Vector2.Lerp(seal,beacon,S((age-33)/34f));
            var bottom=Vector2.Lerp(seal,beacon,S((age-75)/29f));
            Beam(b,bottom,trace,ice*(line*.26f),7);
            Beam(b,bottom,trace,Color.LightCyan*(line*.86f),1.6f);
            Shimmer(b,trace,1.5f,glint,line);
        }
        // Pixels follow two rising helices. Keep them behind the armour
        // until only the crest remains.
        for(int i=0;i<44;i++){
            float u=(age-18-i*11%59)/52f;
            if(u<=0||u>=1)continue;
            float a=i*2.399963f+d*(u*4.8f),power=Sin(PI*u);
            float r=(29+i%11*4.7f)*(1-u*u);
            var q=Vector2.Lerp(seal,beacon,S(u))+new Vector2(Cos(a)*r,Sin(a)*r*.23f-7*power);
            Color hue=i%3==0?glint:ice;
            if(i%7==0)Shimmer(b,q,.70f,hue,power);
            else if(i%3==0)Beam(b,q,q+new Vector2(0,2+power*6),hue*(power*.87f),2);
            else Stamp(b,24,q,a,.13f+.15f*power,hue*power);
        }
        if(fade>0){
            var rack=last.Rack;
            rack.Run*=1-settle;
            rack.Facing=MathHelper.Lerp(rack.Facing,d,settle);
            rack.Cast=MathHelper.Lerp(rack.Cast,1,S(age/20f))*(1-gather);
            rack.Air=MathHelper.Lerp(rack.Air,1,settle);
            float wings=1-S((age-51)/23f);
            if(wings>0)Regalia(b,face,p,Figure,Color.White*wings,t+last.Clock,rack,
                false,1-gather,last.Form);
            bool cooling=FurySheet.Ending(face,0,age,out var embers);
            if(cooling)TrialSeal(b,embers,face,rack,p,t+last.Clock);
            var rig=new RigPose(face,age<6?last.Bones.LegPose:0,
                last.Bones.TorsoLean*(1-settle)+d*(.115f*nod-.055f*rise),
                last.Bones.HelmPitch*(1-settle)+d*(.32f*nod-.24f*gather),
                last.Bones.LegTrail*(1-settle)-d*.21f*rise);
            int suit=last.Form==0?face:96+(last.Form-1)*9+face;
            var hand=rig.Socket(p,d*(22+last.Offset*(1-settle)-3*lower),9+5*lower-3*nod);
            var tint=Color.Lerp(Color.White,Color.LightCyan,rise)*fade;
            Sleeve(b,rig,p,hand,d,fade,.38f*nod);
            float tilt=1.93f*(1-lower)-.095f*Sin(PI*lower);
            float angle=PI/2-d*tilt;
            float metal=(last.Armed?1:S(age/12f))*(1-S((age-47)/19f));
            if(metal>0)DrawSteel(b,face,hand,d,angle,metal,0,.19f+.72f*nod);
            if(metal<1)Grip(b,hand,face,d,fade*(1-metal));
            FlightImage(b,rig,suit,p,tint,d<0,.065f*nod-.24f*rise,true,goldExit:cooling?embers.GoldExit:0);
            if(cooling)TrialLights(b,embers,rig,Snap(p),rig.Socket(Snap(p),0,23),d);
            if(age is >=28 and <=64){
                var point=hand+Polar(angle,(Hilt(face)+WeaponScale*Tip(face))*(1-S((age-41)/23f)));
                Shimmer(b,point,1.16f,glint,Sin((age-28)*PI/36));
            }
        }
        float star=S((age-60)/25f)*(1-S((age-90)/42f));
        if(star>.001f){
            Shimmer(b,beacon,2.15f,ice,star);
            Shimmer(b,beacon,.94f,glint,star);
            var span=Vector2.UnitX*(36*star);
            Beam(b,beacon-span,beacon+span,Color.Ivory*(.76f*star),1.4f);
        }
    }
}
