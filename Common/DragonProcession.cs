using System;
using Microsoft.Xna.Framework;
using Terraria;
using ProjectZenith.Projectiles;

namespace ProjectZenith.Common;

// RC2's entrance is an arc-length animation. Sample it once in the frame of
// the seal. A moving or turning player cannot shear one link off the next.
internal static class DragonProcession
{
    internal const int Transfer=8; // Same .125/tick transfer as WingMotion.Cast.
    internal const int Released=ZenithDragon.TailStart+ZenithDragon.FadeIn;
    internal static Vector2 Dock(int side,int age)
    {
        float t=age>=0 ? 6+age/60f : 20-age/60f;
        return new Vector2(-55*side,-79+1.6f*MathF.Sin(t*2.35f));
    }
    internal static Vector2 Gate(Player p,int side,int age)
    {
        int g=(int)p.gravDir;
        var pt=Dock(side,age);
        return p.Center+Regalia.World(new Vector2(pt.X,pt.Y*g),g);
    }

    internal readonly record struct Node(Vector2 Offset,Vector2 Tangent,bool AtMouth);
    private static readonly Node[,] entrance=Build();
    internal static Node Sample(int age,int index) => entrance[age-ZenithDragon.Birth,index];

    private static Node[,] Build()
    {
        const int duration=Released-ZenithDragon.Birth;
        const float step=94f/60f;
        var frames=new Node[duration+1,ZenithDragon.Tail+1];
        int count=(int)MathF.Ceiling(duration*step)+8;
        var line=new Vector2[count];
        var arc=new float[count];
        for(int x=1;x<count;x++){
            float y=-43*MathF.Sin(x*.025f)*MathF.Exp(-x/90f)
                -37*MathF.Sin(x*.024f-2.1f)*ZenithMotion.Ease(x/125f)-10*MathF.Sin(x*.043f);
            line[x]=new Vector2(x,y);
            arc[x]=arc[x-1]+Vector2.Distance(line[x-1],line[x]);
        }
        Vector2 Point(float s){
            if(s<=0)return Vector2.Zero;
            int l=0,r=count-1;
            while(l+1<r){
                int m=(l+r)/2;
                if(arc[m]<s)l=m;else r=m;
            }
            return Vector2.Lerp(line[l],line[r],(s-arc[l])/(arc[r]-arc[l]));
        }
        for(int frame=0;frame<=duration;frame++){
            float s=frame*step;
            for(int i=0;i<=ZenithDragon.Tail;i++){
                if(i>0){
                    float limit=Spacing(i);
                    var previous=frames[frame,i-1].Offset;
                    if(s<58 && previous.LengthSquared()<=limit*limit)s=0;
                    else{
                        float lo=Math.Max(0,s-58),hi=s;
                        // Subpixel precision also keeps the collision chain taut.
                        for(int k=0;k<18;k++){
                            float mid=(lo+hi)*.5f;
                            if(Vector2.DistanceSquared(previous,Point(mid))>limit*limit)lo=mid;
                            else hi=mid;
                        }
                        s=(lo+hi)*.5f;
                    }
                }
                frames[frame,i]=new Node(Point(s),Vector2.Normalize(Point(s+6)-Point(s-5)),s<17);
            }
        }
        return frames;
    }
    internal static int Spacing(int i)=>i==1 ? 22 : i==ZenithDragon.Tail ? 21 : 18;
}
