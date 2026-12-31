using System;
using Terraria;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
namespace ProjectZenith.Common;

public sealed partial class CelestialRig
{
    // During a parry or a cast a separate limb takes over the lash.
    private void CastArm(Vector2 at, int dir, int g, int tier, float run, StarSwing pose, float alpha) {
        if(alpha<=.01f)return;
        int facing=pose.Side(dir);
        var flip=(facing<0?SpriteEffects.FlipHorizontally:SpriteEffects.None) |
            (g<0?SpriteEffects.FlipVertically:SpriteEffects.None);
        var start=at+StarSwing.Shoulder(pose.Axis,dir,g);
        var fist=Mount(pose.Hand(at,dir,g,run),g);
        var elbow=Elbow(start,fist,-facing*g);
        var tint=new Color(149,232,255)*alpha;
        void Bone(int t,Vector2 a,Vector2 b) {
            var d=b-a;
            Parts.Add(new Piece(t,a,new Vector2(Math.Max(.08f,d.Length()/14f),1f),
                (d*V(Vector2.One,facing,g)).ToRotation()*facing*g,flip,tint));
        }
        Bone(17,start,elbow);Bone(12+tier,elbow,fist);
        Parts.Add(new Piece(facing==dir?28:16,fist,Vector2.One,(fist-elbow).ToRotation()-(facing<0?MathHelper.Pi:0)-MathHelper.PiOver2*facing*g,
            flip^SpriteEffects.FlipHorizontally,tint));
    }

    private void Lash(Vector2 at, int dir, int g, int tier, float run, StarSwing pose, bool separate) {
        float light=pose.Fade;
        float speed=MathF.Sin(MathHelper.Pi*pose.Release);
        // Two short arm impressions on the draw and the return only.
        if (pose.Phase>.085f && pose.Phase<.95f)
            CastArm(at,dir,g,tier,run,pose with {Phase=pose.Phase-.075f},(.14f+.26f*speed)*light);
        if (separate) CastArm(at,dir,g,tier,run,pose,NativeLash.Opacity*light);
    }
}
