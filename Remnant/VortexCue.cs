using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
namespace ProjectZenith.Common;

public sealed partial class ZenithGod {
    // The attack clock can pause during a dodge, or resume after a veil.
    // Its four actual releases drive the tell on every client.
    internal float VortexCue {
        get {
            if(Move!=GodMove.Vortex||Curtain||Evade>0)return 0;
            foreach(int release in VolleyTicks){
                int delta=Time-release;
                if(delta<=-14)return 0;
                if(delta<=0)return MathHelper.SmoothStep(0,1,(delta+14)/14f);
                if(delta<9)return MathHelper.SmoothStep(1,0,(delta-1)/8f);
            }
            return 0;
        }
    }
}

public sealed partial class FurySheet {
    internal static Asset<Texture2D> Pulse;
    internal static byte[] Patches;
    private const int PoseCount=192,Stride=8,Parts=3;
    internal const int PatchBytes=PoseCount*Parts*Stride;
    // The streamer, inlays and greaves share the 2x point grid used by Paste.
    // The same patches cover normal and gilded glass. They never tint the UI.
    internal static void Glass(SpriteBatch b,Vector2 p,int slot,int side,float amount){
        if(amount<1f/255||(uint)slot>=PoseCount)return;
        int k=slot*Parts*Stride;
        var data=Patches;
        for(int i=0;i<Parts;i++,k+=Stride){
            int x=unchecked((sbyte)data[k]),y=unchecked((sbyte)data[k+1]);
            var src=new Rectangle(data[k+2]|data[k+3]<<8,data[k+4]|data[k+5]<<8,data[k+6],data[k+7]);
            var offset=new Vector2(2*(side<0?-x-src.Width:x),2*y);
            b.Draw(Pulse.Value,p+offset,src,Color.White*amount,0,Vector2.Zero,2,
                side<0?SpriteEffects.FlipHorizontally:SpriteEffects.None,0);
        }
    }
}
