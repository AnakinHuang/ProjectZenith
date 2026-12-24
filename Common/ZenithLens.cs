using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using ProjectZenith.Projectiles;

namespace ProjectZenith.Common;

// Damage is resolved from the actual class on hit (including beams). Geometry
// is opt-in for conventional bolts only, independent of casting animations.
public sealed class ZenithLens : GlobalProjectile
{

    internal static bool MagicHit(Player owner, Projectile p) =>
        owner.active && !owner.dead && p.owner == owner.whoAmI && p.active &&
        p.friendly && !p.hostile && !p.npcProj && !p.trap && p.damage > 0 &&
        p.ModProjectile is not FractalEcho && p.CountsAsClass(DamageClass.Magic) &&
        !p.CountsAsClass(DamageClass.Summon) && !ZenithStrike.Companion(p);

    public override bool InstancePerEntity => true;
    private float savedScale;

    // tML builds this filter once per projectile type at load. Leave beam,
    // held, custom-drawn, and nonrectangular shapes to the owning mod.
    public override bool AppliesToEntity(Projectile p, bool lateInstantiation)
    {
        if (!lateInstantiation || !p.CountsAsClass(DamageClass.Magic)) return false;
        if (p.type == ProjectileID.LastPrismLaser) return true;
        if (p.type == ProjectileID.LastPrism ||
            p.aiStyle is ProjAIStyleID.HeldProjectile or ProjAIStyleID.ThickLaser or
            ProjAIStyleID.HorizontalRay or ProjAIStyleID.MedusaRay or ProjAIStyleID.MartianDeathRay)
            return false;
        if (p.ModProjectile == null) return true;
        Type type = p.ModProjectile.GetType();
        bool Standard(string name, params Type[] args) =>
            type.GetMethod(name, args)?.DeclaringType == typeof(ModProjectile);
        return Standard(nameof(ModProjectile.Colliding), typeof(Rectangle), typeof(Rectangle)) &&
            Standard(nameof(ModProjectile.ModifyDamageHitbox), typeof(Rectangle).MakeByRefType()) &&
            Standard(nameof(ModProjectile.ShouldUpdatePosition)) &&
            Standard(nameof(ModProjectile.PreDraw), typeof(Color).MakeByRefType()) &&
            Standard(nameof(ModProjectile.PostDraw), typeof(Color));
    }

    // Shared by the actual draw pass and the line/magic hitbox paths.
    public static float Factor(Projectile p)
    {
        if ((uint)p.owner >= Main.maxPlayers || p.hide || p.width is < 2 or > 96 ||
            p.height is < 2 or > 96 || !float.IsFinite(p.scale) || p.scale <= 0f) return 1f;
        var owner = Main.player[p.owner];
        if (owner == null || !MagicHit(owner, p) || owner.heldProj >= 0 && owner.heldProj == p.whoAmI) return 1f;
        if (p.type == ProjectileID.LastPrismLaser && !PrismWidth.Installed) return 1f;
        var state = owner.GetModPlayer<ZenithPlayer>();
        return state.Full ? NebulaCharge.SizeAt(state.LensStage) : 1f;
    }

    public override bool? Colliding(Projectile p, Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (p.type != ProjectileID.LastPrismLaser || p.localAI[1] <= 0) return null;
        float factor = Factor(p);
        if (factor <= 1f || !float.IsFinite(p.localAI[1])) return null;
        // Native Last Prism collision is a 22 * scale line along velocity.
        // Add its extended fringe only, defer all other results to the game.
        float hit = 0;
        return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(),targetHitbox.Size(),p.Center,
            p.Center + p.velocity * p.localAI[1],22f * p.scale * factor,ref hit) ? true : null;
    }

    public override void ModifyDamageHitbox(Projectile projectile, ref Rectangle hitbox)
    {
        if (projectile.type == ProjectileID.LastPrismLaser) return;
        float factor = Factor(projectile);
        if (factor <= 1f) return;
        int Pad(int n) => (int)MathF.Round(n * ((factor - 1f) * .5f), MidpointRounding.AwayFromZero);
        hitbox.Inflate(Pad(hitbox.Width), Pad(hitbox.Height));
    }

    public override bool PreDraw(Projectile projectile, ref Color lightColor)
    {
        if (projectile.type == ProjectileID.LastPrismLaser || savedScale != 0f) return true;
        float factor = Factor(projectile);
        if (factor > 1f) {
            savedScale = projectile.scale;
            projectile.scale *= factor;
            if (VortexDisplay.CurrentDetail==EffectDetail.Full) CelestialArt.BoltGlow(projectile, lightColor);
        }
        return true;
    }

    public override void PostDraw(Projectile projectile, Color lightColor)
    {
        // tML calls PostDraw even if another PreDraw cancels drawing.
        if (projectile.type == ProjectileID.LastPrismLaser) {
            if (!Main.dedServ && projectile.ai[0] == 0f && VortexDisplay.CurrentDetail==EffectDetail.Full)
                CelestialArt.LensPulse(projectile,Factor(projectile));
            return;
        }
        if (savedScale == 0f) return;
        float factor = projectile.scale / savedScale;
        projectile.scale = savedScale;
        savedScale = 0f;
        if (VortexDisplay.CurrentDetail==EffectDetail.Full) CelestialArt.LensPulse(projectile,factor);
    }
}
