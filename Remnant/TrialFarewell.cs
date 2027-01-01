using System;
using Terraria;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static System.MathF;
using static Microsoft.Xna.Framework.Graphics.SpriteEffects;

namespace ProjectZenith.Common;

internal static partial class RiteArt {
    internal static void Shimmer(SpriteBatch b,Vector2 at,float z,Color hue,float opacity){
        if(opacity<=.002f)return;
        Stamp(b,Bloom,at,0,z*.56f,hue*(opacity*.42f));
        Stamp(b,Spark,at,0,z*.42f,Color.Lerp(hue,Color.White,.65f)*opacity);
    }
    // An afterimage, not another NPC. The player is already free to leave.
    internal static void Farewell(SpriteBatch b,Vector2 from,Vector2 player,int rank,int face,int d,int age){
        if(age<0||age>=118)return;
        using var space=new ActorSpace(from);
        float t=age/60f;
        float bow=S(age/25f),fold=S((age-13)/28f),lift=S((age-27)/42f);
        float shine=S(age/8f)*(1-S((age-32)/32f));
        Vector2 p=from+new Vector2(-d*9*bow,10*bow-45*lift);
        var gold=new Color(255,211,126);
        var cool=Color.Lerp(Hue(rank),new Color(102,248,255),.52f);
        var core=p-new Vector2(0,6);
        if(shine>0){
            Stamp(b,Bloom,core,0,2.25f,cool*(.32f*shine));
            Stamp(b,Dial,core,t*.52f,1.46f-.57f*fold,gold*(.65f*shine));
            Ring(b,core,68+13*bow-51*fold,cool*(.56f*shine),-.9f*t,6);
            for(int i=0;i<6;i++){
                float angle=i*PI/3-t*.9f;
                var u=Polar(angle,68+13*bow-51*fold);
                Stamp(b,209,core+u,angle+PI/2,.59f,(i%2==0?gold:cool)*shine);
            }
        }
        bool cooling=FurySheet.Ending(face,0,age,out var embers);
        if(fold<1){
            var rack=new WingMotion{Facing=d,Air=1,LiftAge=16,LiftSign=-1};
            Regalia(b,face,p,Figure,Color.White*(1-fold),t,rack,true,1-fold);
            if(cooling)TrialSeal(b,embers,face,rack,p,t);
        }
        if(lift<1){
            // The raised sword tips back to the same vertical pose as the
            // merchant. A rising edge removes pixels from greaves to crest.
            var frame=Frame(Plate(face));
            int height=Math.Clamp((int)Round(118-106*lift),1,128);
            frame.Height=height;
            var flip=d<0?FlipHorizontally:None;
            float tilt=d*.105f*bow;
            float lower=S((age-3)/25f);
            float angle=PI/2+d*(-1.92f*(1-lower));
            var hand=p+new Vector2(d*17,8).RotatedBy(tilt);
            float steel=1-S((age-22)/17f);
            if(steel>0)DrawSteel(b,face,hand,d,angle,steel,0,.45f+lower*.55f);
            b.Draw(Atlas,Snap(StagePoint(p)),frame,Color.Lerp(Color.White,Color.LightCyan,lift)*(1-lift*.43f),
                tilt,new Vector2(64),Zoom,flip,0);
            if(cooling){
                if(embers.GoldExit>0){
                    var goldFrame=Frame(Plate(96+face));
                    goldFrame.Height=height;
                    b.Draw(Atlas,Snap(StagePoint(p)),goldFrame,Color.White*embers.GoldExit,
                        tilt,new Vector2(64),Zoom,flip,0);
                }
                var rig=new RigPose(face,0,tilt,tilt,tilt);
                var center=Local(Snap(StagePoint(p)));
                TrialLights(b,embers,rig,center,rig.Socket(center,0,23),d);
            }
            float edge=Sin(PI*lift);
            if(edge>.01f){
                var cut=p+new Vector2(0,height-64).RotatedBy(tilt);
                var axis=Polar(tilt,22*edge);
                Beam(b,cut-axis,cut+axis,Color.LightCyan*(edge*.86f),1.5f);
                Shimmer(b,cut,1.6f,cool,edge);
            }
        }
        // Each lost tier gem and fragment rises before turning to the
        // player. Stagger the trajectories so there is no single fade cut.
        Vector2 home=Local(player);
        for(int i=0;i<36;i++){
            float u=(age-23-(i*17%39))/44f;
            if(u<0||u>=1)continue;
            float a=i*2.39996f;
            float weight=Sin(u*PI);
            Vector2 v=from+new Vector2(Cos(a)*(9+i%15),53-(i*17%39)*2.72f);
            var q=Vector2.Lerp(v,home,S(u))+new Vector2(52*Sin(a),-72-44*Cos(a))*weight;
            Color spark=i%3==0?gold:cool;
            if(i%6==0)Shimmer(b,q,1.05f,spark,weight);
            else Stamp(b,24,q,a+u,.15f+.19f*weight,spark*weight);
        }
        float halo=S((age-68)/30f);
        if(halo>0){
            float fade=1-S((age-97)/20f);
            Ring(b,home,14+25*halo,gold*(halo*fade),t,4);
            Shimmer(b,home,1.6f,new Color(114,253,248),halo*fade);
        }
    }
}
