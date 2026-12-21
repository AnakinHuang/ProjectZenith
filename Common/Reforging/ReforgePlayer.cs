using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

public sealed class ReforgePlayer : ModPlayer
{
    private float life, mana, acceleration, jump, flight, ammo, critPower, velocity, whip;
    public override void ResetEffects()
    {
        life = mana = acceleration = jump = flight = ammo = critPower = velocity = whip = 0;
    }

    internal void Wear(in ArmorPrefix.Stats s)
    {
        Player.GetDamage(DamageClass.Melee) += s.Melee / 100f;
        Player.GetAttackSpeed(DamageClass.Melee) += s.MeleeSpeed / 100f;
        Player.statDefense += s.Defense;
        Player.endurance += s.Reduction / 100f;
        Player.statLifeMax2 += s.Life;
        Player.lifeRegen += s.Regen;
        life += s.LifePercent;
        Player.GetDamage(DamageClass.Ranged) += s.Ranged / 100f;
        Player.moveSpeed += s.Stride / 100f;
        acceleration += s.Acceleration;
        jump += s.Jump;
        flight += s.Flight;
        ammo += s.Ammo;
        Player.GetCritChance(DamageClass.Generic) += s.Crit;
        critPower += s.CritPower;
        Player.GetDamage(DamageClass.Magic) += s.Magic / 100f;
        Player.statManaMax2 += s.Mana;
        mana += s.ManaPercent;
        Player.manaRegenBonus += s.ManaRegen;
        Player.manaCost -= s.ManaCost / 100f;
        Player.GetDamage(DamageClass.Summon) += s.Summon / 100f;
        Player.maxMinions += s.Minions;
        Player.maxTurrets += s.Sentries;
        Player.whipRangeMultiplier += s.Reach / 100f;
        whip += s.WhipSpeed;
        if (Empyrean.Available && (s.Rogue > 0 || s.Stealth > 0 || s.Recovery > 0)) {
            Player.GetDamage(Empyrean.Rogue) += s.Rogue / 100f;
            Empyrean.ReforgeStealth(Player, s.Stealth, s.Recovery);
        }
        Player.GetArmorPenetration(DamageClass.Generic) += s.Pierce;
        velocity += s.Velocity;
    }

    public override void PostUpdateEquips()
    {
        // Add each percentage only once, against permanent health and mana.
        Player.statLifeMax2 += ZenithPrefix.Round(Player.statLifeMax * life / 100f);
        Player.statManaMax2 += ZenithPrefix.Round(Player.statManaMax * mana / 100f);
        if (flight > 0 && Player.wingTimeMax > 0)
            Player.wingTimeMax += ZenithPrefix.Round(Player.wingTimeMax * flight / 100f);
    }

    public override void PostUpdateRunSpeeds()
    {
        if (acceleration > 0) Player.runAcceleration *= 1f + acceleration / 100f;
        if (jump > 0) Player.jumpSpeedBoost += Player.jumpSpeed * jump / 100f;
    }

    public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
    {
        if (critPower > 0) modifiers.CritDamage += critPower / 100f;
    }

    public override bool CanConsumeAmmo(Item weapon, Item ammoItem) =>
        ammo <= 0 || Main.rand.NextFloat() >= Math.Min(1f, ammo / 100f);

    public override float UseSpeedMultiplier(Item item) =>
        whip > 0 && (uint)item.shoot < ProjectileID.Sets.IsAWhip.Length && ProjectileID.Sets.IsAWhip[item.shoot]
            ? 1f + whip / 100f : 1f;

    public override void ModifyShootStats(Item item, ref Vector2 position, ref Vector2 speed,
        ref int type, ref int damage, ref float knockback)
    {
        if (velocity > 0 && ZenithStrike.Classify(item) != EchoSource.None)
            speed *= 1f + velocity / 100f;
    }
}
