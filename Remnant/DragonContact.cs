using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

internal enum DragonPart:byte { None, Body, Tail }

// Only the displayed segments can hurt. There is still just one killable
// NPC per dragon and one shared boss hurt cooldown per player.
internal static class DragonContact {
    internal const int Warmup=30;
    internal const float Scale=1.75f;
    internal static float Size(int index,int length)=>Scale*(1.02f+.44f*(1-index/(float)length));

    // Raw defDamage, classic / expert / master / FTW. V is the Destroyer.
    // VI also considers the Phantasm Dragon. VII and VIII use the DoG and
    // Thanatos under Calamity 2.2.4 (Primordial Wyrm has zero body contact).
    private static readonly int[,] Body={
        {55,93,140,249},{50,75,112,199},{120,240,360,640},{150,300,450,800}
    };
    private static readonly int[,] Tail={
        {40,68,102,181},{50,75,112,199},{100,200,300,533},{120,240,360,640}
    };
    internal static int Power(int stage,int tier,int mode,int head,DragonPart part){
        if(stage<5||stage>8||part==DragonPart.None||head<=0)return 0;
        bool tail=part==DragonPart.Tail;
        if(mode==0&&stage>=7)return (int)MathF.Round(head*(tail?.50f:.60f));
        int row=stage-5,col=Math.Clamp(tier,0,3);
        var data=tail?Tail:Body;
        int sample=data[row,col];
        // The Cultist's dragon has lower contact than the Destroyer.
        // Preserve the step up without overtaking the existing charge.
        if(stage==6)sample=Math.Max(sample,data[0,col]);
        int raised=(sample*(stage==6?120:110)+50)/100;
        return Math.Max(1,Math.Min(raised,head*(tail?70:84)/100));
    }

    private static bool Core(Vector2 center,float radius,Rectangle box){
        float dx=Math.Clamp(center.X,box.Left,box.Right)-center.X;
        float dy=Math.Clamp(center.Y,box.Top,box.Bottom)-center.Y;
        return dx*dx+dy*dy<radius*radius;
    }
    internal static DragonPart Touch(Vector2 jaw,Vector2[] points,Rectangle box){
        if(points==null)return DragonPart.None;
        var prior=jaw;
        for(int j=0;j<points.Length;j++){
            Vector2 at=points[j];
            bool tail=j==points.Length-1;
            float radius=tail?56:24;
            if(at.X+radius>=box.Left&&at.X-radius<=box.Right&&at.Y+radius>=box.Top&&at.Y-radius<=box.Bottom){
                float size=Size(j,points.Length);
                if(Core(at,(tail?6.5f:8.5f)*size,box))return tail?DragonPart.Tail:DragonPart.Body;
                if(tail){
                    // Frame 37 has a thin barb behind the joint, down to
                    // x=-29 source pixels. Follow its actual rotation.
                    var axis=(prior-at).SafeNormalize(Vector2.UnitX);
                    if(new LitEdge(at-axis*4*size,at-axis*17*size,6*size).Hit(box)||
                       new LitEdge(at-axis*17*size,at-axis*27*size,2*size).Hit(box))return DragonPart.Tail;
                }
            }
            prior=at;
        }
        return DragonPart.None;
    }

    internal static bool Resolve(DragonPart part,int stage,int tier,int mode,int baseHead,
        int actualHead,float fury,Rectangle victim,ref int channel,ref MultipliableFloat factor,ref Rectangle hit){
        hit=Rectangle.Empty;
        if(part==DragonPart.None||actualHead<=0)return false;
        int raw=Power(stage,tier,mode,baseHead,part);
        if(raw<=0)return false;
        channel=ImmunityCooldownID.Bosses;
        factor*=Math.Max(1,(int)MathF.Round(raw*fury))/(float)actualHead;
        // The narrow-phase test already ran for this victim. A union of
        // the entire trail would also strike players inside an empty loop.
        hit=victim;
        return false;
    }
}
