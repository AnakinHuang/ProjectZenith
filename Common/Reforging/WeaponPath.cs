using System;
using Microsoft.Xna.Framework;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

// Supplement the two vanilla misses only. Terraria still owns damage,
// local immunity, penetration, NPC eligibility and all OnHit callbacks.
public sealed class WeaponPath : GlobalProjectile
{
    private enum Motion : byte { None, Whip, Travel, Flail, Thrust }
    private Motion motion;
    private Vector2 beforeThrust, previousAnchor;
    private bool started, launch;
    public override bool InstancePerEntity => true;

    internal static bool IsWhip(int type) =>
        (uint)type < ProjectileID.Sets.IsAWhip.Length && ProjectileID.Sets.IsAWhip[type];

    private static Motion Kind(Projectile p)
    {
        if (IsWhip(p.type)) return Motion.Whip;
        // Native movement contracts only. A custom flail, beam or yoyo may
        // deliberately reposition its hitbox without travelling between ends.
        if (p.aiStyle == 3 || p.type is ProjectileID.Daybreak or ProjectileID.TerraBlade2Shot)
            return Motion.Travel;
        if (p.aiStyle == 15) return Motion.Flail;
        if (p.aiStyle == 19) return Motion.Thrust;
        if (p.ModProjectile?.Mod.Name == "CalamityMod" &&
            p.ModProjectile.Name is "FallenPaladinsHammerProj" or "PwnagehammerProj" or "TriactisHammerProj")
            return Motion.Travel;
        return Motion.None;
    }

    public override bool AppliesToEntity(Projectile p, bool lateInstantiation) => Kind(p) != Motion.None;

    public override void OnSpawn(Projectile p, IEntitySource source)
    {
        if (source is not EntitySource_ItemUse use || use.Entity is not Player owner ||
            p.owner != owner.whoAmI || p.hostile || !p.friendly || p.damage <= 0 ||
            use.Item is not { } item || item.shoot != p.type || !ReferenceEquals(item, owner.HeldItem) ||
            item.damage <= 0 || item.pick > 0 || item.axe > 0 || item.hammer > 0 ||
            item.ammo != 0 || item.consumable) return;
        var config = ZenithPrefix.Settings;
        if (!config.ProtectMeleeTiming || !config.ProtectWeaponPaths) return;
        Motion kind = Kind(p);
        if (kind == Motion.None || kind != Motion.Whip && !item.CountsAsClass(DamageClass.Melee)) return;
        if (!config.GlobalMeleeTiming && !owner.GetModPlayer<ReforgePlayer>()
                .HasPathBonus(item, owner.GetModPlayer<ZenithPlayer>(), kind == Motion.Flail)) return;
        motion = kind;
    }

    public override bool PreAI(Projectile p)
    {
        // A spear computes the tip from the arm before oldPosition is set.
        // Never sweep a player teleport as part of a thrust.
        if (motion is Motion.None or Motion.Whip) return true;
        launch = !started || motion == Motion.Flail && p.ai[0] == 0f;
        if (motion == Motion.Thrust && (uint)p.owner < Main.maxPlayers) {
            Vector2 anchor = Main.player[p.owner].MountedCenter;
            beforeThrust = started && Vector2.DistanceSquared(anchor, previousAnchor) > 64f * 64f
                ? Vector2.Zero : p.Center - anchor;
            previousAnchor = anchor;
        }
        started = true;
        return true;
    }

    public override void PostAI(Projectile p)
    {
        // Vanilla spear AI places the tip, then HandleMovement adds velocity.
        // If a single step exceeds ownerHitCheckDistance, Terraria can reject
        // close targets before Colliding is even called. Keep that step just
        // inside its own check. Do not change velocity, reach settings or LOS.
        if (motion != Motion.Thrust || p.ModProjectile != null || !p.ownerHitCheck ||
            p.tileCollide || !Active(p) || p.ownerHitCheckDistance <= 1f) return;
        Vector2 start = Main.player[p.owner].MountedCenter + beforeThrust;
        Vector2 step = p.Center + p.velocity - start;
        float length2 = step.LengthSquared();
        float limit = p.ownerHitCheckDistance;
        if (length2 > limit * limit && float.IsFinite(length2))
            p.Center = start + step * ((limit - 1f) / MathF.Sqrt(length2)) - p.velocity;
    }

    public override void Load() => IL_Projectile.Colliding += Connect;
    public override void Unload() => IL_Projectile.Colliding -= Connect;

    private void Connect(ILContext il)
    {
        // Both sites are downstream of ProjectileLoader.Colliding. Explicit
        // true AND false answers from other mods bypass both additions.
        var c = new ILCursor(il);
        if (!c.TryGotoNext(MoveType.After, i => i.MatchCall<Projectile>(nameof(Projectile.FillWhipControlPoints))) ||
            !c.TryGotoNext(i => i.MatchLdcI4(0), i => i.MatchRet())) {
            Mod.Logger.Warn("Whip collision loop unavailable. Keeping native collision.");
            return;
        }
        c.Index++;
        c.Emit(OpCodes.Ldarg_0);
        c.Emit(OpCodes.Ldarg_1);
        c.Emit(OpCodes.Ldarg_2);
        c.EmitDelegate<Func<bool, Projectile, Rectangle, Rectangle, bool>>(WhipGap);
        if (!c.TryGotoNext(i => i.MatchLdarga(1), i => i.MatchLdarg(2),
                i => i.MatchCall<Rectangle>(nameof(Rectangle.Intersects)),
                i => i.MatchBrfalse(out _), i => i.MatchLdcI4(1), i => i.MatchRet())) {
            Mod.Logger.Warn("Melee hitbox test unavailable. Keeping native collision.");
            return;
        }
        c.Index += 3;
        c.Emit(OpCodes.Ldarg_0);
        c.Emit(OpCodes.Ldarg_1);
        c.Emit(OpCodes.Ldarg_2);
        c.EmitDelegate<Func<bool, Projectile, Rectangle, Rectangle, bool>>(TravelGap);
    }

    private static bool Active(Projectile p) =>
        p.active && p.friendly && !p.hostile && p.damage > 0 && (uint)p.owner < Main.maxPlayers &&
        ZenithPrefix.Settings.ProtectMeleeTiming && ZenithPrefix.Settings.ProtectWeaponPaths;

    private static bool WhipGap(bool hit, Projectile p, Rectangle box, Rectangle target)
    {
        if (hit || !p.TryGetGlobalProjectile<WeaponPath>(out var path) || path.motion != Motion.Whip ||
            !Active(p) || NativeLash.Own(p)) return hit;
        // The original loop tested each point already. Join only adjacent
        // points of this frame's drawn whip, not the whole arc or its chord.
        var points = p.WhipPointsForCollision;
        for (int i = 1; i < points.Count; i++)
            if (Crosses(points[i - 1], points[i], box, target)) return true;
        return false;
    }

    private static bool TravelGap(bool hit, Projectile p, Rectangle box, Rectangle target)
    {
        if (hit || !p.TryGetGlobalProjectile<WeaponPath>(out var path) ||
            path.motion is Motion.None or Motion.Whip || !Active(p)) return hit;
        if (path.motion == Motion.Flail && p.ai[0] == 0f || p.type == ProjectileID.Daybreak && p.ai[0] != 0f)
            return false;
        if (path.motion != Motion.Thrust) {
            // A mod may teleport a shot or call Damage before the first
            // movement pass. Don't connect an untravelled map-wide segment.
            float actual = Vector2.DistanceSquared(p.position, p.oldPosition);
            float expected = Math.Max(p.velocity.LengthSquared(), p.oldVelocity.LengthSquared());
            if (!float.IsFinite(actual + expected) || actual > expected + 1f + expected * .001f)
                return false;
        }
        Vector2 end = box.Center.ToVector2();
        Vector2 start = path.motion == Motion.Thrust
            ? Main.player[p.owner].MountedCenter + path.beforeThrust
            : end - (p.position.ToPoint() - p.oldPosition.ToPoint()).ToVector2();
        // A spawn or fresh release has no previous collision pass. The
        // initial hitbox might be touching a nearby target before movement.
        if (!Crosses(start, end, box, target, path.launch)) return false;
        // A tile collision can reverse or truncate a launch. Never use
        // nominal velocity to infer travel beyond the end of that step.
        return Collision.CanHitLine(start, 1, 1, target.TopLeft(), target.Width, target.Height);
    }

    // Segment against the Minkowski sum of the target and the projectile's
    // centred damage rectangle. A stationary or overlapping pair has no gap.
    internal static bool Crosses(Vector2 a, Vector2 b, Rectangle box, Rectangle target, bool launch = false)
    {
        Vector2 step = b - a;
        if (Math.Abs(step.X) <= box.Width && Math.Abs(step.Y) <= box.Height ||
            !float.IsFinite(step.LengthSquared()) || box.Width <= 0 || box.Height <= 0) return false;
        float left = target.Left - (box.Width - box.Width / 2);
        float right = target.Right + box.Width / 2;
        float top = target.Top - (box.Height - box.Height / 2);
        float bottom = target.Bottom + box.Height / 2;
        if (!launch && a.X > left && a.X < right && a.Y > top && a.Y < bottom ||
            b.X > left && b.X < right && b.Y > top && b.Y < bottom) return false;
        float enter = 0, exit = 1;
        return Clip(a.X, step.X, left, right, ref enter, ref exit) &&
               Clip(a.Y, step.Y, top, bottom, ref enter, ref exit);
    }

    private static bool Clip(float origin, float d, float min, float max, ref float enter, ref float exit)
    {
        if (d == 0f) return origin > min && origin < max;
        float a = (min - origin) / d, b = (max - origin) / d;
        enter = Math.Max(enter, Math.Min(a, b));
        exit = Math.Min(exit, Math.Max(a, b));
        return enter < exit;
    }
}
