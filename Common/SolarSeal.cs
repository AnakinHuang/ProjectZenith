using System;
using Terraria;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectZenith.Common;

public sealed partial class CelestialRig
{
    public const int SolarSeal = ArmorFlare + 1;
    private const int SealBank = 112;

    // Cross-fade the engraving alone during a mixed-class parry.
    // The carrier, outer bevel and readouts retain their own draw order.
    private void FadeMotif(int from, float power)
    {
        for (int i=from; i<Parts.Count; ++i)
            Parts[i] = Parts[i] with { Tint = Parts[i].Tint * (1-power) };
    }

    // A single projected face for both sockets. In profile the plume on
    // the helmet covers the exact center. Raise the eclipse alone into
    // the visible arch. The prominence layer stays seated on the gold rim.
    private void Eclipse(Piece ring, int guardTicks, RushPose dash, float power,float centerInk)
    {
        float open = ((ring.Tile-Halo)%8)/7f;
        float side = (ring.Flip & SpriteEffects.FlipHorizontally)!=0 ? -1 : 1;
        float gravity = (ring.Flip & SpriteEffects.FlipVertically)!=0 ? -1 : 1;
        Vector2 Seat(float y) => ring.At + (new Vector2(2*side*(1-open),y*gravity) *
            ring.Scale).RotatedBy(ring.Angle);
        var flip = ring.Flip;
        int frame;
        if (guardTicks > 0) {
            frame = Math.Clamp(ZenithMotion.ParryTicks-guardTicks,0,ZenithMotion.ParryTicks-1);
        } else {
            // The direction of travel need not match the apparition's target.
            flip &= ~SpriteEffects.FlipHorizontally;
            if (dash.Side < 0) flip |= SpriteEffects.FlipHorizontally;
            int tick = dash.Moving ? dash.Tick : RushPose.SolarTime + dash.Tick-dash.End;
            frame = ZenithMotion.ParryTicks + Math.Clamp(tick,0,
                RushPose.SolarTime+RushPose.HeatHold+RushPose.CoolDown-1);
        }
        var ink = Color.White*Math.Min(power,ring.Tint.A/255f);
        var rim = ring.Scale*new Vector2(.50f+.50f*open,.94f);
        var core = ring.Scale*new Vector2(.71f+.29f*open,.74f+.26f*open);
        Parts.Add(new Piece(SolarSeal,Seat(0),rim,ring.Angle,flip,ink,frame));
        Parts.Add(new Piece(SolarSeal,Seat(-8.55f*(1-open)),core,ring.Angle,flip,ink*centerInk,frame+SealBank));
    }
}
