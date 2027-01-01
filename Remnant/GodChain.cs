using System;
using Terraria;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria.ModLoader;
using ReLogic.Content;

namespace ProjectZenith.Common;

public sealed partial class GodStrike {
    // The physical polyline is invisible. Align articulated plates with each link,
    // preserving the grip as the attack folds and the tip changes direction.
    private void DrawChain(SpriteBatch b,Vector2 screen,bool live,bool quiet){
        if(shape.Count==0)return;
        Plates(b,screen,System.Runtime.InteropServices.CollectionsMarshal.AsSpan(shape),live,quiet,1,true,Age<28?Age:-1);
    }

    internal static void Plates(SpriteBatch b,Vector2 screen,ReadOnlySpan<LitEdge> chain,
        bool live,bool quiet,float scale,bool jewel,int warning=-1){
        if(chain.Length==0)return;
        var sheet=ModContent.Request<Texture2D>("ProjectZenith/Remnant/Sanctum/Chain",AssetRequestMode.ImmediateLoad).Value;
        Color ink=Color.White*(live?1:.58f);
        void Put(int row,int h,Vector2 at,float angle,float x,float y,Color? tint=null){
            b.Draw(sheet,GodArt.Snap(at),new Rectangle(0,row,16,h),tint??ink,angle,
                new Vector2(8,h*.5f),new Vector2(x,y)*scale,SpriteEffects.None,0);
        }
        var head=chain[^1];
        var tip=head.B-screen;
        float r=(head.B-head.A).ToRotation();
        if(warning>=0){
            // Broken sights mark the full reach. Never draw a solid tether during aim.
            for(int i=1;i<chain.Length;i+=2){
                var e=chain[i];
                Put(35,5,(e.A+e.B)*.5f-screen,(e.B-e.A).ToRotation(),1.6f,1.4f,
                    Color.White*(.40f+.46f*Math.Clamp((warning-i)/7f,0,1)));
            }
            Put(24,11,tip,r,2,2,Color.White*.86f);
            TrialGuide.Head(b,tip,r.ToRotationVector2(),Gold*.96f,0);
            return;
        }
        int last=-1;
        Vector2 prev=chain[0].A;
        for(int i=0;i<chain.Length;i++){
            var e=chain[i];
            if(i!=chain.Length-1&&Vector2.DistanceSquared(prev,e.B)<225*scale*scale)continue;
            var delta=e.B-prev;
            float len=delta.Length();
            if(len<1)continue;
            var mid=(prev+e.B)*.5f-screen;
            float angle=delta.ToRotation();
            // A short dark joint underneath each gold or violet plate fills the bend.
            GodArt.Bar(b,prev-screen,e.B-screen,6*scale,new Color(26,19,46)*(live?1:.45f));
            bool turn=(++last&1)!=0;
            Put(turn?7:0,turn?9:7,mid,angle,Math.Clamp((len/scale+5)/15,1,3),2);
            if(!quiet&&last%4==1)
                Put(16,8,e.B-screen,angle+((last&4)==0?-.42f:.42f),2,2);
            prev=e.B;
        }
        if(jewel){
            var cap=chain[^1];
            Put(24,11,cap.B-screen,(cap.B-cap.A).ToRotation(),2.2f,2);
        }
    }

    private void DrawEchoCut(SpriteBatch b,Vector2 p,bool live,bool quiet){
        Vector2 aim=EchoAxis,side=new(-aim.Y,aim.X);
        if(!live){
            if(After>=0)return;
            float open=Math.Clamp(-After,0,30);
            for(int sign=-1;sign<=1;sign+=2){
                var point=p+aim*sign*(65+open);
                TrialGuide.Head(b,point,-aim*sign,Violet*.91f);
            }
            GodArt.Ring(b,p,8+open*1.2f,2,Violet*.72f,0,8);
            return;
        }
        // A tapered, slightly curved flash within the four-tick danger strip.
        var edge=EchoWeapon==OrbitDeck.Fractal?Cyan:Violet;
        Vector2 prev=p-aim*80;
        for(int i=1;i<=16;i++){
            float s=i/8f-1,amount=1-s*s;
            var to=p+aim*(80*s)+side*(amount*(After-1.5f)*2);
            var width=1+12*(1-MathF.Abs(s-.0625f));
            GodArt.Bar(b,prev,to,width,edge*.91f);
            if(!quiet&&width>5)GodArt.Bar(b,prev,to,width*.44f,Color.White*.98f);
            prev=to;
        }
    }
}

