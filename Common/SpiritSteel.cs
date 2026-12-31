using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
namespace ProjectZenith.Common;

// All 39 crops are complete swords. Project the same local socket whether the
// blade is displayed by the menu, a player layer, a parry or a detached echo.
internal static partial class SpiritSteel {
    internal static readonly Vector2 Grip=new(32,24);
    internal static bool IsSword(int tile)=>tile is CelestialRig.Fractal or CelestialRig.Unbound ||
        tile>=CelestialRig.SweepFrame && tile<CelestialRig.SkyFractal;
    internal static Rectangle Cell(int skin,int tile,bool single=false){
        int id=skin switch {
            1=>0,2=>1,12=>2,3=>3,4=>4,5=>5,13=>6,6=>7,
            _=>tile==CelestialRig.Fractal?8:tile==CelestialRig.Unbound?30:
                9+Math.Clamp(tile-CelestialRig.SweepFrame,0,ZenithMotion.BladeTicks-2)
        };
        if(single && id<8)id+=32;
        return new Rectangle((id%8)*128,(id/8)*48,128,48);
    }
    internal static SpriteEffects Facing(int skin,float angle,SpriteEffects flip,int brace) =>
        (skin==0||EdgePose.Curved(skin) ? EdgePose.TurnOver(angle,brace) :
          (flip&SpriteEffects.FlipVertically)!=0) ? SpriteEffects.FlipVertically : SpriteEffects.None;
    // The A31 rig already supplies the length for each gesture. The atlas
    // wraps behind the wrist have no influence on the blade or the tip.
    internal static float Scale(Piece piece)=>piece.Scale.X*56f/Reach;
}
