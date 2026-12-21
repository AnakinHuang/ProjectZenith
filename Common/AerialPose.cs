using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
using ProjectZenith.Items;

namespace ProjectZenith.Common;

// One visual state per wearer. No item, projectile, damage or motion writes.
// Reversing either input reverses the current interpolation, never restarts it.
public struct AerialPose
{
    public const int RideLength = 16, ClimbLength = 10;
    public int RideTicks { get; private set; }
    public int ClimbTicks { get; private set; }
    public float Ride => ZenithMotion.Ease(RideTicks / (float)RideLength);
    public float Climb => ZenithMotion.Ease(ClimbTicks / (float)ClimbLength);
    // The glide uses the existing ten-tick feathering clock. A small
    // negative lift moves the plume and visor together about the neck.
    public float Feather { get; private set; }
    public float HeadLift => Climb - .20f * Feather;
    public bool Active => RideTicks > 0 || ClimbTicks > 0 || Feather > 0;
    public float Bank { get; private set; }
    // Shared across modes, so switching Down to Up while aloft never
    // plays the jumping arm animation between the two poses.
    private int settle;
    public int Frame => settle < 4 ? 4 : settle < 7 ? 5 : ClimbTicks >= 8 ? 3 : ClimbTicks >= 5 ? 2 : ClimbTicks >= 2 ? 1 : 0;
    public bool Plant => (RideTicks > 0 || ClimbTicks > 0) && settle >= 2;

    public void Step(Player p, bool worn, int descentTicks = 0)
    {
        bool accepted = worn && ZenithFlight.AcceptedHover(p);
        if (!worn || !p.active || (!accepted && !ZenithFlight.Available(p, afterDrowning: true))) {
            this = default;
            return;
        }
        bool flying = p.controlJump && p.wingTime > 0;
        bool hover = accepted || (flying && p.TryingToHoverDown);
        bool rise = flying && !hover && p.TryingToHoverUp;
        settle = Math.Clamp(settle + (hover || rise ? 1 : -2), 0, 9);
        RideTicks = Math.Clamp(RideTicks + (hover ? 1 : -2), 0, RideLength);
        ClimbTicks = Math.Clamp(ClimbTicks + (rise ? 1 : -2), 0, ClimbLength);
        Feather = ZenithMotion.Ease(descentTicks / 10f) * (1f - Math.Max(Ride, Climb));
        float speed = Math.Clamp(p.velocity.X * p.direction / 20f, -1, 1);
        Bank = MathHelper.Lerp(Bank, hover ? speed : 0f, .25f);
    }
    public bool RestArms(Player p) => Plant && p.itemAnimation == 0 && !p.channel &&
        p.heldProj < 0 && !p.compositeFrontArm.enabled && !p.compositeBackArm.enabled;
}

public sealed partial class CelestialRig
{
    // Horizontal, independently pixel-fitted projections. No shared ID with
    // an attacking First Fractal, a wing pinion or the moving blade overlay.
    public const int SkyFractal = SweepFrame + ZenithMotion.BladeTicks - 1, SkyZenith = SkyFractal + 1;
    public const int SkyWidth = 80, SkyHeight = 28;

    private void SkyBlade(WingMotion m, int dir, int g, float carry, Vector2 torso)
    {
        AerialPose pose = m.Aerial;
        if (pose.RideTicks == 0) return;
        float r = pose.Ride;
        // Materialise at the second grip, swing clear of the hip, then seat
        // the flats just below both soles. A hidden carrier uses the belt.
        Vector2 from = Vector2.Lerp(new Vector2(-6 * dir, 1), torso + new Vector2(-3 * dir, -2.4f), carry);
        Vector2 seat = new(-2 * dir, 28f);
        float arc = 4 * r * (1 - r);
        // Lerp(a,b,1) can be just below b. The render queue floors at the
        // last step, so keep the boot contact pixel exact once deployed.
        Vector2 pivot = r == 1 ? seat : Vector2.Lerp(from, seat, r) + new Vector2(-20f * dir, 6f) * arc;
        float pitch = (.84f + .48f * carry) * (1 - r) - .033f * pose.Bank * r;
        float size = .33f + .67f * r;
        float opacity = ZenithMotion.Ease(pose.RideTicks / 6f);
        float theta = pitch * dir * g;
        var flip = (dir < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None) |
                   (g < 0 ? SpriteEffects.FlipVertically : SpriteEffects.None);
        var axis = theta.ToRotationVector2() * dir;
        var at = V(pivot, 1, g);
        var sweep = at + axis * (size * MathHelper.Lerp(-27, 34, r));
        float speed = Math.Abs(pose.Bank);
        if (speed > .06f) {
            Vector2 start = at - axis * (size * 31 * Math.Sign(pose.Bank));
            float length = 26 * speed * r;
            if (length > 1f)
                Ray(start - axis * (.5f * length * Math.Sign(pose.Bank)), axis, length, 1.3f,
                    new Color(97, 233, 247) * (.49f * speed * opacity));
        }
        // Both forms share the exact same pivot and boot contact. Compensate
        // the lower sprite's blend when /pz hide changes during a glide.
        float lower = opacity * (1 - carry) / Math.Max(.0001f, 1f - opacity * carry);
        if (lower > 0) Add(SkyZenith, at, size, theta, lower, flip);
        if (carry > 0) Add(SkyFractal, at, size, theta, opacity * carry, flip);
        if (arc > .01f) {
            Add(30, sweep, .88f * arc, 0, opacity * arc);
            Ray(sweep, axis, 12f * arc, 1f, new Color(192, 255, 255) * (.92f * opacity * arc));
        }
    }
}

public static class FlightArmor
{
    public const float Pitch = .81f;
    public const int RowPitch = 64;
    public static int LegHeight(int pose) => pose >= 1 && pose <= 3 ? RowPitch : 56;

    // Keep the ordinary composite shoulder cells when tML would otherwise
    // place the arms over the head for a normal jump. Never take control of
    // a weapon, channel, grapple or another mod's composite arm.
    public static void Prepare(ref PlayerDrawSet draw, AerialPose pose)
    {
        var p = draw.drawPlayer;
        if (!pose.Plant || !pose.RestArms(p) ||
            p.body != ModContent.GetInstance<ZenithPlate>().Item.bodySlot) return;
        draw.hideCompositeShoulders = false;
        draw.compShoulderOverFrontArm = true;
        draw.compTorsoFrame.X = 0;
        draw.compFrontArmFrame = new Rectangle(80, 0, 40, 56);
        draw.compBackArmFrame = new Rectangle(80, 112, 40, 56);
    }

    // Operate only on already queued PZ pieces. Preserve all dyes, color
    // fades, render order and combat arm animation, including heldProj.
    public static void Apply(List<DrawData> cache, AerialPose pose, bool idle, Texture2D helm,
        Texture2D chest, Texture2D legs, Texture2D board)
    {
        if (cache == null || !pose.Active || board == null) return;
        int row = pose.Frame * RowPitch;
        float up = pose.HeadLift;
        for (int i = 0; i < cache.Count; i++) {
            DrawData d = cache[i];
            if (d.texture == null || d.sourceRect is not Rectangle src || src.Width != 40) continue;
            // DrawPlayer_21_Head crops four rows off the ordinary body
            // frame. Other render paths can retain the entire 56 rows.
            if (d.texture == helm && up != 0 && src.Height is 52 or 56) {
                float fx = (d.effect & SpriteEffects.FlipHorizontally) == 0 ? 1 : -1;
                float fy = (d.effect & SpriteEffects.FlipVertically) == 0 ? 1 : -1;
                // Turn about the neck. Rotating around the vanilla origin
                // would shift the visor across the breastplate.
                float angle = -Pitch * up * fx * fy;
                float neckY = 23 - src.Y % 56;
                var pivot = (new Vector2(20, fy > 0 ? neckY : src.Height - neckY) - d.origin) * d.scale;
                d.position += (pivot - pivot.RotatedBy(angle)).RotatedBy(d.rotation);
                d.rotation += angle;
            }
            else if (pose.Plant && d.texture == legs && src.Height == 56) {
                // Extra canvas below the boots belongs only to the climb.
                // Keep the hip locked to the original sprite under gravity inversion.
                int height = LegHeight(pose.Frame);
                if ((d.effect & SpriteEffects.FlipVertically) != 0) d.origin.Y += height - src.Height;
                d.texture = board;
                d.sourceRect = new Rectangle(0, row, 40, height);
            }
            else if (idle && pose.Plant && d.texture == chest && src.Height == 56 && src.X >= 80) {
                d.texture = board;
                d.sourceRect = new Rectangle(src.Y < 112 ? 40 : 80, row, 40, 56);
            }
            else continue;
            cache[i] = d;
        }
    }
}
