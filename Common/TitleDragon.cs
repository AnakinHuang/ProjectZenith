using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static System.MathF;
using static Microsoft.Xna.Framework.Graphics.SpriteEffects;

namespace ProjectZenith.Common;

internal sealed partial class TitleScene {
    // A continuous inclined coil. Equal distance in space, not equal
    // angle, keeps the seven links connected at the ends of the turn.
    private const int BodyLinks=7,Last=BodyLinks+1,Samples=768;
    private static readonly float[] distances=Measure();
    internal static Vector3 Coil(float u){
        float depth=Cos(2*u),x=Sin(2*u);
        return new Vector3(-70*x,58*Sin(u)+36*depth+11*x,55*depth);
    }
    private static float[] Measure(){
        float[] table=new float[Samples+1];
        Vector3 prior=Coil(0);
        for(int i=1;i<=Samples;i++){
            var p=Coil(i*Pi2/Samples);
            table[i]=table[i-1]+Vector3.Distance(prior,p);
            prior=p;
        }
        return table;
    }
    private static Vector3 Travel(float span){
        span-=Floor(span/distances[Samples])*distances[Samples];
        int lo=0,hi=Samples;
        while(hi-lo>1){
            int k=(lo+hi)/2;
            if(distances[k]<span)lo=k;else hi=k;
        }
        float w=(span-distances[lo])/(distances[hi]-distances[lo]);
        return Coil((lo+w)*Pi2/Samples);
    }
    internal static void Chain(Span<Vector3> nodes,float seconds){
        // Two complete turns every ten seconds. Never reset on the
        // half-stage switch, suit advance or alternative world palette.
        float position=Frac(seconds*.1f+.105f)*distances[Samples];
        for(int i=0;i<=Last;i++){
            if(i>0)position-=DragonProcession.Spacing(i)*.96f;
            nodes[i]=Travel(position);
        }
    }
    // Measured crown to hem, excluding the sword, dragon and sacred gems.
    internal const float KeeperScale=IconScale*(85f*1.5f/98f);
    private void Passage(Vector2 origin){
        float k=s*(KeeperScale/1.44f);
        Span<Vector3> path=stackalloc Vector3[Last+1];
        Span<Vector2> points=stackalloc Vector2[Last+1];
        Chain(path,t);
        for(int i=0;i<=Last;i++){
            var q=path[i];
            points[i]=origin+new Vector2(q.X,q.Y)*(k*(1+q.Z*.0020f));
        }
        for(int layer=0;layer<2;layer++){
            if(layer==1){
                float scale=1.44f*k;
                var core=origin-new Vector2(0,6*k);
                Color lens=cue.Released?new Color(255,202,94):new Color(116,214,255);
                Haze(core,174*k,211*k,lens,.10f);
                AscentKeeper.RenderFigure(b,cue.Face,tick,core,58,scale,Color.White,-1,cue.Released);
                if(cue.Rank==7){
                    var glint=Max(0,1-Abs(cue.Phase-300)/22f);
                    Vector2 grip=AscentKeeper.HandPoses[tick/5%32]-new Vector2(64,58);
                    grip.X=-grip.X;
                    SuitGlint(core,core+grip*scale+Vector2.UnitY*14*k,scale,3,new Color(252,213,134),glint);
                }
            }
            for(int i=Last;i>0;i--){
                if((path[i].Z+path[i-1].Z>=0)!=(layer==1))continue;
                Vector2 p=points[i],q=points[i-1];
                Stroke(p,q,8*k,new Color(16,13,49));
                Stroke(p,q,5*k,new Color(56,109,168));
                Stroke(p,q,1.7f*k,new Color(125,239,235));
            }
            for(int i=Last;i>=0;i--){
                var pos=points[i];
                float depth=path[i].Z/55;
                if((depth>=0)!=(layer==1))continue;
                Vector2 delta=points[Math.Max(0,i-1)]-points[Math.Min(Last,i+1)];
                float heading=Atan2(delta.Y,delta.X);
                int row=i==0?0:i==Last?2:1;
                float size=k*(.94f+.14f*depth);
                var tone=Color.Lerp(new Color(142,151,211),Color.White,.5f+depth*.5f);
                var source=new Rectangle(64*((int)(tick/7)+i&3),64*row,64,64);
                if(i==0||i==Last)Haze(pos,72*size,72*size,new Color(101,225,255),.29f);
                b.Draw(dragon,pos,source,tone,heading,new Vector2(32),size,None,0);
                if(i%3==0)Star(pos+Polar(heading-1.1f,9*size),3.3f*size,
                    new Color(150,248,255),.61f+.35f*Sin(5*t+i));
            }
        }
    }
}
