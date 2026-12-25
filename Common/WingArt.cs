using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace ProjectZenith.Common;

public sealed partial class CelestialRig
{
    private void DrawPinion(Vector2 grip, float size, float angle, float opacity, int shine) =>
        Parts.Add(new Piece(Zenith, grip, new Vector2(size), angle, SpriteEffects.None,
            Color.White * Math.Clamp(opacity, 0, 1), shine, Wing:true));

    // The unequipped amplifier uses the very same light cones as the
    // sockets left behind by the six airborne blades.
    private void VacantSocket(WingBlade blade, Vector2 grip, Vector2 axis, float away, float hue)
    {
        var normal = new Vector2(-axis.Y, axis.X);
        var tip = grip + axis * (39f * blade.Scale);
        for (int side = -1; side <= 1; side += 2) {
            var start = grip + axis * 6 + normal * (2.4f * side * blade.Scale);
            Ray((start + tip) * .5f, tip - start, Vector2.Distance(start, tip), 1f,
                NebulaLight.Dye(new Color(109,227,255),new Color(226,123,255),hue) * (.46f * away));
        }
        Ray(grip + axis * 5, normal, 7f * blade.Scale, 1.4f, new Color(255, 214, 117) * (.74f * away));
    }

    // Sword opacity and the optional lens cone are independent. Removing
    // the cone must not fade a departing or returning blade.
    private void FlyingBlade(WingBlade blade, WingFlight flight, int t, int gravity, bool visibleRack, int shine, float conePower, float hue, bool plain=false)
    {
        int i = blade.Index;
        var grip = V(blade.Grip, 1, gravity);
        var axis = (blade.Angle * gravity).ToRotationVector2();

        float launch = ZenithMotion.Ease((flight.Age - 1f) / WingFlight.Rise);
        float back = ZenithMotion.Ease((t - 18f) / 18f);
        float away = launch * (1 - back);
        var rest = grip + axis * (20f * blade.Scale);
        if (conePower > 0 && away > 0) VacantSocket(blade,grip,axis,conePower * away,hue);
        var poise = flight.Poise(i);
        var course = (flight.Focus-poise).SafeNormalize(Vector2.UnitX);
        var perp = new Vector2(-course.Y, course.X) * WingFlight.Bank(i);
        Vector2 at, heading;
        if (t <= 0) {
            // Draw from the real socket, lift into an aimed fan, then hold.
            // The six-tick pause has neither a damaging trace nor a trail.
            float lift = MathF.Sin(MathHelper.Pi * launch);
            at = Vector2.Lerp(rest, Mount(poise,gravity), launch) - Vector2.UnitY * (gravity * 13f * lift);
            float start = blade.Angle * gravity;
            float turn = MathHelper.WrapAngle(course.ToRotation() - start);
            heading = (start + turn * launch - .32f * gravity * MathF.Sign(course.X) * lift).ToRotationVector2();
        } else if (t <= 18) {
            at = Mount(flight.Sample(poise,course,t),gravity);
            heading = course;
        } else {
            var far = Mount(flight.Sample(poise,course,18),gravity);
            var bend = perp * (43f + 9f * (i % 3)) + course * 36f;
            at = Vector2.Lerp(far, rest, back) + bend * (4f * back * (1 - back));
            float turn = ZenithMotion.Ease((t - 18f) / 7f);
            float pitch = course.ToRotation() + WingFlight.Bank(i) * MathHelper.Pi * turn;
            heading = (pitch + MathHelper.WrapAngle(axis.ToRotation() - pitch) * ZenithMotion.Ease((t - 25f) / 11f)).ToRotationVector2();
        }
        float scale = MathHelper.Lerp(blade.Scale, 1.06f, away);
        Vector2 handle = at - heading * (20f * scale);
        float strength = visibleRack ? MathHelper.Lerp(blade.Light, 1, away) : away;
        if (plain) {
            DrawPinion(handle,scale,heading.ToRotation(),strength,shine);
            return;
        }
        int from=Parts.Count;
        if (t >= 4 && t <= 18) {
            float streak = Math.Clamp(Vector2.Distance(flight.Sample(poise,course,t-2), flight.Sample(poise,course,t)), 8, 43);
            Thread(handle - heading * streak, handle, .72f * away, false);
        }
        DrawPinion(handle, scale, heading.ToRotation(), strength, t <= 18 ? shine : -1);
        if (t >= 12 && t <= 16) {
            float flare = 1f - Math.Abs(t - 14) * .29f;
            Add(30, at + heading * 17, flare * .86f, 0f, flare);
        }
        if (t > 18) {
            var amber = new Color(255, 212, 97) * (.96f * away);
            Ray(at, heading, 24f * away, 1.7f, amber);
            Add(30, at + heading * 9f, .65f * away, 0f, away);
        }
        MarkWing(from);
    }
}
