using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
namespace ProjectZenith.Common;

// Every single-edged master is sharpened clockwise from its guard-to-tip
// axis. Mirror about that axis, keeping the socket and the point invariant.
internal static class EdgePose {
    internal static int Skin(int face)=>face switch{
        0=>1,1=>2,2=>12,3=>3,4=>4,5=>5,6=>13,7=>6,_=>0
    };
    internal static bool Curved(int skin)=>skin is 3 or 6 or 12 or 13;
    internal static bool TurnOver(float theta,int reference=0){
        float x=MathF.Cos(theta);
        return MathF.Abs(x)<.0001f?reference<0:x<0;
    }
    internal static bool Invert(int skin,float theta,int reference=0)=>
        Curved(skin)&&TurnOver(theta,reference);
    internal static bool FlipTile(int tile,float theta)=>tile is 11 or 12 or 15 or 16 or 17 && TurnOver(theta);

    // A diagonal master is reflected before the axis is aligned. Measuring
    // from the same guard in both directions keeps the world-space tip fixed.
    internal static (int x,int y,int tx,int ty,int reach) Profile(int skin)=>skin switch {
        0=>(10,54,58,0,56),1=>(5,26,30,1,26),2=>(10,39,48,1,39),12=>(11,47,43,2,40),
        3=>(8,46,48,2,41),4=>(10,54,58,0,42),5=>(9,42,50,3,43),
        13=>(8,48,46,2,44),_=>(8,47,44,1,46)
    };
    internal static (Vector2 pivot,float angle,float zoom,SpriteEffects flip,Vector2 shift) Held(
        int skin,int height,float theta,bool board,SpriteEffects input,int reference){
        var (x,y,tx,ty,reach)=Profile(skin);
        if(board&&(input&SpriteEffects.FlipHorizontally)!=0)theta+=MathF.PI;
        bool inverse=skin==0||Curved(skin)?TurnOver(theta,reference):(input&SpriteEffects.FlipVertically)!=0;
        Vector2 axis=new(tx-x,ty-y);
        float rot=theta+(inverse?1:-1)*axis.ToRotation();
        return(new Vector2(x,inverse?height-y:y),rot,(board?62:reach)/axis.Length(),
            inverse?SpriteEffects.FlipVertically:SpriteEffects.None,board?-24*theta.ToRotationVector2():Vector2.Zero);
    }

    // Relative to the actual unpadded player socket, in physical texels.
    internal static (Vector2 pivot,float angle,float zoom,SpriteEffects flip) Pinion(
        int skin,int span,bool folded,float angle,float zoom) {
        int side=folded?32:42;
        float ratio=side/56f;
        Vector2 grip=new Vector2(9,47)*ratio+new Vector2((span-side)*.5f);
        bool inverse=Invert(skin,angle);
        if(inverse)grip.Y=span-grip.Y;
        return(grip,angle+(inverse?-1:1)*MathHelper.PiOver4,zoom*40f/(MathF.Sqrt(2)*47*ratio),
            inverse?SpriteEffects.FlipVertically:SpriteEffects.None);
    }
}
