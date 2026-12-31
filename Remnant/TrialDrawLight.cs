using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria.ModLoader;
using System;

namespace ProjectZenith.Common;

internal static partial class RiteArt {
    // The 1-7 trial uses the same flash for every skin. This changes only
    // presentation. TrialFight still emits the single cut at Warn + 13.
    private static Texture2D DrawLight=>ModContent.Request<Texture2D>("ProjectZenith/Remnant/TrialCharge",AssetRequestMode.ImmediateLoad).Value;
    private static float StrokeClock(float age){
        if(age<=3f||age>=13f)return age;
        float t=(age-3f)*.1f;
        return 3f+10f*t*(.36f+.64f*t);
    }
    private static void ChargeLight(SpriteBatch b,TrialAvatar a,Vector2 p,int d,float age,DrawPose pose){
        if(b==null||age< -22||age>10)return;
        int frame=(int)MathF.Round(age)+22;
        // A flash stays at its point of release, never on the traveling tip.
        var lockPose=age<=2?pose:DrawGeometry(a,p,d,2,false);
        var socket=Vector2.Lerp(lockPose.Guard,lockPose.Tip,.12f);
        var cell=new Rectangle(frame%6*128,frame/6*128,128,128);
        b.Draw(DrawLight,PixelPoint(socket,p),cell,Color.White,0f,
            new Vector2(64),Zoom,d<0?SpriteEffects.FlipHorizontally:SpriteEffects.None,0f);
    }
}
