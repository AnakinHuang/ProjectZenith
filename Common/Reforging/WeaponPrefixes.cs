using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using static Terraria.ModLoader.ModContent;

namespace ProjectZenith.Common;

public abstract class WeaponPrefix : ZenithPrefix
{
    internal readonly record struct Stats(float Damage, float Speed = 0, float Crit = 0, float Knockback = 0,
        float Size = 0, float Velocity = 0, float Mana = 0, float Strike = 0);

    internal abstract Stats Current { get; }
    protected static float Boost(int original, int target) => target <= original ? target :
        original + MathF.Round((target - original) * Strength / 100f, 1);

    // Ask tML about the original modifier on this exact item, including mod
    // vetoes and rounded-stat checks. Damage and echo classes do not determine
    // reforge eligibility. This also covers tools and hybrid weapons.
    public sealed override bool CanRoll(Item item)
    {
        if (!ReforgePool.Weapon(item)) return false;
        return this switch {
            UnboundLegendary => item.CanApplyPrefix(PrefixID.Legendary) ||
                item.CanApplyPrefix(PrefixID.Legendary2),
            UnboundUnreal => item.CanApplyPrefix(PrefixID.Unreal),
            UnboundMythical => item.CanApplyPrefix(PrefixID.Mythical),
            UnboundRuthless => item.CanApplyPrefix(PrefixID.Ruthless),
            UnboundGodly => item.CanApplyPrefix(PrefixID.Godly),
            UnboundDemonic => item.CanApplyPrefix(PrefixID.Demonic),
            UnboundFlawless => ModContent.TryFind<ModPrefix>("CalamityMod", "Flawless", out var flawless)
                && item.CanApplyPrefix(flawless.Type),
            _ => false
        };
    }

    // One shared roll. Ruthless keeps its specialty weight on summons and
    // joins the general group elsewhere. Both groups use the same eligibility.
    internal static int Choose(Item item, bool random = true)
    {
        Span<int> ids = stackalloc int[] {
            PrefixType<UnboundLegendary>(), PrefixType<UnboundUnreal>(), PrefixType<UnboundMythical>(),
            PrefixType<UnboundFlawless>(), PrefixType<UnboundRuthless>(),
            PrefixType<UnboundGodly>(), PrefixType<UnboundDemonic>()
        };
        int split = item.CountsAsClass(DamageClass.Summon) ? 5 : 4;
        int count = 0, specialties = 0;
        for (int i = 0; i < ids.Length; i++) {
            int id = ids[i];
            if (!item.CanApplyPrefix(id)) continue;
            if (!random) return id;
            if (i < split) specialties++;
            ids[count++] = id;
        }
        if (count == 0) return 0;
        if (specialties == 0 || specialties == count) return ids[Main.rand.Next(count)];
        return Main.rand.Next(100) < 70 ? ids[Main.rand.Next(specialties)] :
            ids[Main.rand.Next(specialties, count)];
    }

    public override IEnumerable<TooltipLine> GetTooltipLines(Item item)
    {
        var w = Current;
        yield return Text("WeaponStage", Terraria.Localization.Language.GetTextValue("Mods.ProjectZenith.Reforging.Stage" + Stage), Strength);
        yield return w.Crit == 0 ? Text("NoCrit", w.Damage, w.Knockback) :
            w.Knockback == 0 ? Text("NoKnockback", w.Damage, w.Crit) : Text("Weapon", w.Damage, w.Crit, w.Knockback);
        if (w.Speed != 0) yield return Text("Speed", w.Speed);
        if (w.Size != 0) yield return Text("Size", w.Size);
        if (w.Velocity != 0) yield return Text("Velocity", w.Velocity);
        if (w.Mana != 0) yield return Text("Cost", w.Mana);
        if (w.Strike != 0) yield return Text("Strike", w.Strike);
    }
}

public sealed class UnboundLegendary : WeaponPrefix
{
    internal override Stats Current => new(Boost(15, Settings.LegendaryDamage), Boost(10, Settings.LegendarySpeed),
        Boost(5, Settings.LegendaryCrit), Boost(15, Settings.LegendaryKnockback), Size: Boost(10, Settings.LegendarySize));
}
public sealed class UnboundUnreal : WeaponPrefix
{
    internal override Stats Current => new(Boost(15, Settings.UnrealDamage), Boost(10, Settings.UnrealSpeed),
        Boost(5, Settings.UnrealCrit), Boost(15, Settings.UnrealKnockback), Velocity: Boost(10, Settings.UnrealVelocity));
}
public sealed class UnboundMythical : WeaponPrefix
{
    internal override Stats Current => new(Boost(15, Settings.MythicalDamage), Boost(10, Settings.MythicalSpeed),
        Boost(5, Settings.MythicalCrit), Boost(15, Settings.MythicalKnockback), Mana: Boost(10, Settings.MythicalMana));
}
public sealed class UnboundGodly : WeaponPrefix
{
    internal override Stats Current => new(Boost(15, Settings.GodlyDamage), Crit: Boost(5, Settings.GodlyCrit),
        Knockback: Boost(15, Settings.GodlyKnockback));
}
public sealed class UnboundDemonic : WeaponPrefix
{
    internal override Stats Current => new(Boost(15, Settings.DemonicDamage), Crit: Boost(5, Settings.DemonicCrit));
}
public sealed class UnboundRuthless : WeaponPrefix
{
    internal override Stats Current => new(Boost(18, Settings.RuthlessDamage), Knockback: Boost(-10, -Settings.RuthlessPenalty));
}
public sealed class UnboundFlawless : WeaponPrefix
{
    internal override Stats Current => new(Boost(15, Settings.FlawlessDamage), Boost(10, Settings.FlawlessSpeed),
        Boost(5, Settings.FlawlessCrit), Velocity: Boost(10, Settings.FlawlessVelocity), Strike: Boost(15, Settings.FlawlessStrike));
}

// Evaluate live. Baking the current world's stage into Item.SetStats would
// leave stale damage, use time and mana after a boss kill or world transfer.
public sealed class ReforgedWeapon : GlobalItem
{
    private static WeaponPrefix.Stats Read(Item item) =>
        item.prefix >= PrefixID.Count && PrefixLoader.GetPrefix(item.prefix) is WeaponPrefix w ? w.Current : default;

    public override void ModifyWeaponDamage(Item item, Player player, ref StatModifier damage)
    {
        var w = Read(item);
        damage *= 1f + w.Damage / 100f;
        if (w.Strike != 0 && Empyrean.Ready(player)) damage *= 1f + w.Strike / 100f;
    }

    internal static bool AddsVelocity(Item item) => Read(item).Velocity > 0;
    internal static float SpeedFactor(Item item) => 1f / (1f - Read(item).Speed / 100f);
    public override float UseSpeedMultiplier(Item item, Player player) => SpeedFactor(item);
    public override void ModifyWeaponCrit(Item item, Player player, ref float crit) => crit += Read(item).Crit;
    public override void ModifyWeaponKnockback(Item item, Player player, ref StatModifier knockback) =>
        knockback *= 1f + Read(item).Knockback / 100f;
    public override void ModifyItemScale(Item item, Player player, ref float scale) => scale *= 1f + Read(item).Size / 100f;
    public override void ModifyManaCost(Item item, Player player, ref float reduce, ref float mult) =>
        mult *= 1f - Read(item).Mana / 100f;
    public override void ModifyShootStats(Item item, Player player, ref Vector2 position, ref Vector2 velocity,
        ref int type, ref int damage, ref float knockback) => velocity *= 1f + Read(item).Velocity / 100f;
}
