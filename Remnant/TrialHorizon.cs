using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;
using static System.MathF;
namespace ProjectZenith.Common;

// The far half goes into the world pass behind NPCs, even when the origin
// is off camera. The near half belongs to the actual damaging projectile.
public sealed class TrialHorizon : ModSystem {
    private static ReLogic.Content.Asset<Texture2D> focus;
    internal static Texture2D Sheet=>(focus??=ModContent.Request<Texture2D>("ProjectZenith/Remnant/TrialFocus",
        ReLogic.Content.AssetRequestMode.ImmediateLoad)).Value;
    public override void Unload()=>focus=null;
    public override void PostDrawTiles(){
        if(Main.dedServ||Main.gameMenu||Main.mapFullscreen||!TrialFight.Active)return;
        var b=Main.spriteBatch;
        bool begun=false;
        foreach(var q in Main.ActiveProjectiles){
            if(q.ModProjectile is not TrialBlade||TrialShot.Kind(q)!=TrialShot.DrawCut)continue;
            int id=(int)q.ai[0];
            if((uint)id>=Main.maxNPCs||Main.npc[id] is not {active:true,ModNPC:TrialAvatar a})continue;
            if(RiteCanvas.SampledCut(q,a))continue;
            if(!begun){
                b.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,
                    DepthStencilState.None,RasterizerState.CullNone,null,Main.GameViewMatrix.TransformationMatrix);
                begun=true;
            }
            RiteArt.Ribbon(b,q,a,true);
        }
        if(begun)b.End();
    }
}

internal static partial class RiteArt {
    private static void Footwork(SpriteBatch b,TrialAvatar a,Vector2 p,int sign){
        if(a.Countering){
            float beat=1-a.CounterLeft/(float)TrialAvatar.Answer;
            Stamp(b,SweepArc,p,sign>0?-.9f:2.27f,1.39f,Color.Wheat*(1-S(beat*1.8f)));
            for(int j=0;j<8;j++){
                float t=j*PI/4+sign*beat;
                var q=p+Polar(t,66);
                TrialGuide.Head(b,StagePoint(q),-t.ToRotationVector2(),Color.LightGoldenrodYellow*(1-beat),0);
            }
            return;
        }
        var v=a.Route.SafeNormalize(new Vector2(sign,0));
        var normal=new Vector2(-v.Y,v.X);
        float u=Min(1,a.StepLeft/5f);
        Color lamp=a.Form>0?Forms[a.Form]:Shade(a);
        for(int j=-1;j<2;j++){
            Vector2 foot=p+normal*(14*j)+new Vector2(0,18);
            float length=a.Breaking?64:28;
            Beam(b,foot-v*12,foot-v*(length-6*j),lamp*(u*.6f),j==0?3:1);
            if(a.Breaking)Stamp(b,Spark,foot-v*(34+j*5),v.ToRotation(),.48f,lamp*u);
        }
    }
    internal static void Ribbon(SpriteBatch b,Projectile q,TrialAvatar a,bool far){
        int age=(int)q.ai[1],stage=a.Stage,face=TrialShot.SourceFace(q,a);
        int hand=q.velocity.X<0?-1:1;
        int style=stage switch{7=>4,6=>3,5=>face==5?1:6,4=>7,3=>2,2=>face==2?5:6,_=>7};
        int live=age-TrialImpact.Tell;
        float radius=TrialImpact.Reach(stage,age);
        float depart=1-S((live-TrialImpact.Travel(stage))/(float)TrialImpact.FadeArc);
        var hue=Danger(stage==5?(face==5?Color.Wheat:Color.Plum):Hue(stage));
        float gather=S((age+2f)/TrialImpact.Tell);
        bool casting=live<0;
        float gain=casting?.43f+.44f*gather:depart;
        var centre=q.Center;Vector2 at=centre-Main.screenPosition;
        if(casting){
            radius=58+24*gather;
            if(!far){
                for(int j=-1;j<=1;j+=2){
                    var start=at+new Vector2(j*radius,0);
                    for(int k=0;k<3;k++){
                        var pt=start+new Vector2(j*(19+21*k+gather*16),0);
                        if(!DuelField.Inside(pt+Main.screenPosition))break;
                        TrialGuide.Head(b,pt,Vector2.UnitX*j,hue*(gain*(1-.21f*k)),k==0?1:0);
                    }
                }
                Stamp(b,Spark,at+hand*Vector2.UnitX*radius,0,.64f+gather*.35f,Color.Ivory*gain);
                if(TrialShot.Counter(q)&&age<=6)Stamp(b,Dial,at,age*.17f,1.31f,Color.Gold*(1-age/9f));
            }
        }
        float rim=TrialImpact.Opening(TrialImpact.Depth(radius));
        int begin=far?0:TrialImpact.Sectors/2,end=far?TrialImpact.Sectors/2:TrialImpact.Sectors;
        var prev=TrialImpact.Point(centre,hand,radius,TrialImpact.Axis(begin,rim));
        var rect=new Rectangle(544+32*style,0,32,64);
        // In screen coordinates the local positive Y axis of a tangent
        // points inwards on the right-handed ellipse. Reverse both the
        // gradient and its pivot on a mirrored cast.
        Vector2 origin=new(16,hand>0?17:47);
        SpriteEffects flip=hand>0?SpriteEffects.None:SpriteEffects.FlipVertically;
        for(int i=begin+1;i<=end;i++){
            Vector2 u=TrialImpact.Axis(i,rim);
            var next=TrialImpact.Point(centre,hand,radius,u);
            Vector2 x=prev,z=next;prev=next;
            if(!TrialImpact.Clip(ref x,ref z))continue;
            x-=Main.screenPosition;z-=Main.screenPosition;
            Vector2 delta=z-x,mid=(x+z)*.5f;
            float length=delta.Length();if(length<.003f)continue;
            float distance=Abs(2f*(i-.5f)/TrialImpact.Sectors-1);
            float tip=Pow(Max(0,u.X),4);
            float near=.5f+.5f*u.Y;
            float tail=1-S((distance-.65f)/.37f);
            float taper=.08f+.92f*tail;
            float mass=(.43f+.73f*near+.83f*tip)*taper;
            float width=(casting?14f:25f+10*S(radius/500))*mass;
            float opacity=gain*(.69f+.31f*near)*(.57f+.43f*tail);
            if(casting&&i%4==0)opacity*=.22f;
            // Overlap smooth, tapered texels at constant energy. Do not snap
            // each tangent separately: it makes visible rungs on the ribbon.
            var tint=new Color(255,169,159,89)*(.67f*opacity);
            float half=length*2;
            if(DuelField.Bounded){
                Vector2 tangent=delta/length;
                Vector2 world=mid+Main.screenPosition;
                half=Min(half,Min(DuelField.Limit(world,tangent,half),DuelField.Limit(world,-tangent,half)));
            }
            if(half>.001f)Fabric(b,9,mid,rect,tint,delta.ToRotation(),origin,
                new Vector2(half/16f,width/64f),flip);
            if(!casting){
                if(i%23>4&&i%23<19&&distance<.8f){
                    var inward=new Vector2(-delta.Y,delta.X)*(hand/length);
                    // Feather each short strand into the original cloth gradient.
                    float plume=S(Min(i%23-4,19-i%23)/5f);
                    var inside=inward*(width*(.48f+.16f*plume));
                    Beam(b,x+inside,z+inside,hue*(opacity*.66f*plume*tail),2);
                }
                if((i+age/2)%21==0&&distance<.85f){
                    Stamp(b,Spark,mid,delta.ToRotation(),.19f+.19f*tip,Color.Ivory*opacity);
                }
            }
        }
    }
}
