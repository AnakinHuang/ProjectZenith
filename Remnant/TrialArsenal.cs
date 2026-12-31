using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;
namespace ProjectZenith.Common;

// One deck per encounter. Only the authority draws, independently of
// Main.rand, so a cosmetic shuffle cannot change combat AI or loot.
internal sealed class OrbitDeck {
    internal const int Zenith=11,Fractal=12;
    private readonly byte[] order=[1,2,3,4,5,6,7,8,9,10];
    private readonly Random random=new();
    private int index=10;
    internal byte Peek(){
        if(index==order.Length){
            byte prior=order[^1];
            for(int i=order.Length-1;i>0;i--){
                int j=random.Next(i+1);
                (order[i],order[j])=(order[j],order[i]);
            }
            if(order[0]==prior){
                int j=random.Next(1,order.Length);
                (order[0],order[j])=(order[j],order[0]);
            }
            index=0;
        }
        return order[index];
    }
    internal void Advance()=>index++;
    internal static int EchoTile(int weapon,int pose)=>(weapon==Fractal?148:149)+9*pose;
}

internal static partial class RiteArt {
    private static Texture2D VolleySheet=>ModContent.Request<Texture2D>("ProjectZenith/Remnant/OrbitVolley",AssetRequestMode.ImmediateLoad).Value;
    // All ten tips share a socket. The coloured trail and grip have no hit test.
    internal static void FlyingSword(SpriteBatch b,int id,Vector2 at,Vector2 u,Color ink,float scale){
        if(id is <1 or >10)return;
        int i=id-1;
        b.Draw(VolleySheet,GodArt.Snap(at),new Rectangle(i%5*160,i/5*80,160,80),ink,
            u.ToRotation(),new Vector2(108,40),scale,SpriteEffects.None,0);
    }
    internal static void EchoShade(SpriteBatch b,int weapon,Vector2 at,Vector2 axis,int after,bool quiet){
        if(weapon is not (OrbitDeck.Zenith or OrbitDeck.Fractal))return;
        // The same four authored poses as VII. The hand approaches from outside
        // the danger segment. Only the overlaid stroke is live, never the clone.
        int pose=after < -6?0:after<0?1:after<4?2:3;
        float alpha=Math.Clamp((after+14)/8f,0,1)*Math.Clamp((10-after)/6f,0,1);
        if(alpha<=0)return;
        bool left=axis.Y<0||axis.Y==0&&weapon==OrbitDeck.Fractal;
        if(left)axis=-axis;
        float angle=MathHelper.WrapAngle(axis.ToRotation()-(left?MathHelper.Pi:0));
        Vector2 body=at-axis*(after<0?128+Math.Min(-after,10)*2:128-2*Math.Min(6,after));
        var ink=Color.White*(alpha*(quiet?.55f:.87f));
        b.Draw(Atlas,GodArt.Snap(body),Frame(OrbitDeck.EchoTile(weapon,pose)),ink,angle,
            new Vector2(64),1.65f,left?SpriteEffects.FlipHorizontally:SpriteEffects.None,0);
    }
}
