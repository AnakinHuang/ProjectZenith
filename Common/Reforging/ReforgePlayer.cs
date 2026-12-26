using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

public sealed class ReforgePlayer : ModPlayer
{
    private float life, mana, acceleration, jump, flight, ammo, critPower, velocity, whip;
    private float requestedSpeed, grantedSpeed, manaSaved;

    public override void ResetEffects()
    {
        life = mana = acceleration = jump = flight = ammo = critPower = velocity = whip = 0;
        requestedSpeed = grantedSpeed = manaSaved = 0;
    }

    // One curve for all Unbound slots. Apply the difference so hooks that run
    // between two slots see the correct bonus and their own edits survive.
    internal void AddUnboundSpeed(float points)
    {
        if (points <= 0) return;
        requestedSpeed += points;
        float excess = Math.Max(0, requestedSpeed - 60f);
        float next = excess == 0 ? requestedSpeed / 100f : .6f + .4f * (excess / (40f + excess));
        Player.GetAttackSpeed(DamageClass.Melee) += next - grantedSpeed;
        grantedSpeed = next;
    }

    internal void ReduceUnboundCost(float points)
    {
        if (points <= 0 || Player.manaCost <= 0) return;
        float saving = Math.Min(Player.manaCost, points / 100f);
        Player.manaCost -= saving;
        manaSaved += saving;
    }

    // Some spells use CheckMana(int) directly. A negative cost pays the caster.
    // If later equipment crosses zero, refund at most our own reduction.
    private void CheckManaFloor()
    {
        if (manaSaved <= 0 || Player.manaCost >= 0) return;
        float refund = Math.Min(-Player.manaCost, manaSaved);
        Player.manaCost += refund;
        manaSaved -= refund;
    }

    public override void PostUpdateMiscEffects() => CheckManaFloor();

    internal void Wear(in ArmorPrefix.Stats s, bool unbound)
    {
        Player.GetDamage(DamageClass.Melee) += s.Melee / 100f;
        if (unbound) AddUnboundSpeed(s.MeleeSpeed);
        else Player.GetAttackSpeed(DamageClass.Melee) += s.MeleeSpeed / 100f;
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
        if (unbound) ReduceUnboundCost(s.ManaCost);
        else Player.manaCost -= s.ManaCost / 100f;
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
        CheckManaFloor();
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

    public override float UseSpeedMultiplier(Item item)
    {
        if ((uint)item.shoot < ProjectileID.Sets.IsAWhip.Length && ProjectileID.Sets.IsAWhip[item.shoot])
            return 1f + whip / 100f;
        if (item.useAnimation <= 0 || item.damage <= 0 || (grantedSpeed <= 0 && item.prefix < PrefixID.Count))
            return 1f;

        float inheritance = item.DamageType == DamageClass.Melee ? 1f :
            item.DamageType.GetModifierInheritance(DamageClass.Melee).attackSpeedInheritance;
        float weight = inheritance * ItemID.Sets.BonusAttackSpeedMultiplier[item.type];
        if (weight <= 0) return 1f;
        float weapon = ReforgedWeapon.SpeedFactor(item);
        if (grantedSpeed <= 0 && weapon <= 1f) return 1f;

        // This limit applies only to Unbound bonuses. MeleeTiming checks final ticks separately.
        // Compare only our factors, without re-entering CombinedHooks or
        // slowing the weapon below its rate without Unbound prefixes.
        const float limit = 5f;
        float rate = Player.GetWeaponAttackSpeed(item);
        var suit = Player.GetModPlayer<ZenithPlayer>();
        float gear = suit.Released(item) ? ZenithPlayer.WeaponFactor(item) : 1f;
        float desired = rate * weapon * gear;
        if (desired <= limit) return 1f;
        float baseline = (rate - grantedSpeed * weight) * gear;
        return Math.Min(1f, Math.Max(limit, baseline) / desired);
    }

    public override void ModifyShootStats(Item item, ref Vector2 position, ref Vector2 speed,
        ref int type, ref int damage, ref float knockback)
    {
        if (velocity > 0 && ZenithStrike.Classify(item) != EchoSource.None)
            speed *= 1f + velocity / 100f;
    }
}
