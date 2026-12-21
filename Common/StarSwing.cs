using System;
using Microsoft.Xna.Framework;
using Terraria;

namespace ProjectZenith.Common;

// Only the articulated shoulder and fist are posed here. Terraria supplies
// all whip control points, animation, segments and tip sprites.
public readonly record struct StarSwing(int Type, float Phase, Vector2 Axis)
{
    // A single downward sweep follows gravity on both entry and exit.
    public static float Reveal(float phase,float y) {
        float band=.18f*Math.Clamp((y+42f)/86f,0f,1f);
        return ZenithMotion.Ease((phase-band)/.17f)*(1-ZenithMotion.Ease((phase-.65f-band)/.17f));
    }
    public const float Extension = 27f;
    public bool Active => Type != 0 && Phase > 0f && Phase < 1f;
    public float Fade => ZenithMotion.Ease(Math.Min(Phase * 6f, (1f-Phase)*5f));
    public float Release => ZenithMotion.Ease((Phase-.025f)/.22f)*ZenithMotion.Ease((1f-Phase)/.24f);
    public int Side(int facing) => Math.Abs(Axis.X)<.08f ? facing : Math.Sign(Axis.X);
    internal static Vector2 Anchor(Player p) {
        var motion=p.GetModPlayer<ZenithPlayer>().Motion;
        var at=motion.Follow;
        if (at==Vector2.Zero) at=new Vector2(-p.direction*(5+p.width/2),-25);
        at.Y=(at.Y+1.25f*MathF.Sin(Main.GlobalTimeWrappedHourly*3f))*p.gravDir;
        return at;
    }
    internal static Vector2 Shoulder(Vector2 axis,int dir,float g) =>
        new Vector2(11*(Math.Abs(axis.X)<.08f?dir:Math.Sign(axis.X)),-12*g)*CelestialRig.ApparitionScale;
    public Vector2 Hand(Vector2 body,int dir,int g,float run) {
        int side=Side(dir);
        Vector2 rest=new Vector2(-2.05f,-12.55f).RotatedBy(.045f*run)*new Vector2(dir,g)*CelestialRig.ApparitionScale;
        var shoulder=Shoulder(Axis,dir,g);
        float snap=ZenithMotion.Ease((Phase-.18f)/.39f);
        float release=ZenithMotion.Ease((Phase-.68f)/.22f);
        var raised=Axis.RotatedBy(side*g*(-2.15f*(1-snap)+.95f*release));
        var fist=shoulder+raised*(Extension-7f*(1-snap)-6f*release);
        return body+Vector2.Lerp(rest,fist,Release);
    }
}
