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

    public sealed override bool CanRoll(Item item)
    {
        if (!ReforgePool.Weapon(item)) return false;
        return this switch {
            UnboundGodly => item.CanApplyPrefix(PrefixID.Godly),
            UnboundDemonic => item.CanApplyPrefix(PrefixID.Demonic),
            _ => Specialty(item) == Type
        };
    }

    private static int Specialty(Item item)
    {
        if (Empyrean.Weapon(item)) return PrefixType<UnboundFlawless>();
        var kind = ZenithStrike.Classify(item);
        if (kind == EchoSource.Summon && (uint)item.shoot < ProjectileID.Sets.IsAWhip.Length &&
            ProjectileID.Sets.IsAWhip[item.shoot]) kind = EchoSource.Blade;
        return kind switch {
            EchoSource.Blade or EchoSource.Zenith when item.CanApplyPrefix(PrefixID.Legendary) ||
                item.CanApplyPrefix(PrefixID.Legendary2) => PrefixType<UnboundLegendary>(),
            EchoSource.Ranged when item.CanApplyPrefix(PrefixID.Unreal) => PrefixType<UnboundUnreal>(),
            EchoSource.Magic when item.CanApplyPrefix(PrefixID.Mythical) => PrefixType<UnboundMythical>(),
            EchoSource.Summon when item.CanApplyPrefix(PrefixID.Ruthless) => PrefixType<UnboundRuthless>(),
            _ => 0
        };
    }

    // One shared roll. Respect weapons that forbid a particular modifier.
    internal static int Choose(Item item, bool random = true)
    {
        int main = Specialty(item);
        if (main != 0 && !item.CanApplyPrefix(main)) main = 0;
        if (main != 0 && (!random || Main.rand.Next(100) < 70)) return main;
        int godly = PrefixType<UnboundGodly>(), demonic = PrefixType<UnboundDemonic>();
        bool first = item.CanApplyPrefix(godly), second = item.CanApplyPrefix(demonic);
        if (first && second) return !random || Main.rand.NextBool() ? godly : demonic;
        return first ? godly : second ? demonic : main;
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

    public override float UseSpeedMultiplier(Item item, Player player) => 1f / (1f - Read(item).Speed / 100f);
    public override void ModifyWeaponCrit(Item item, Player player, ref float crit) => crit += Read(item).Crit;
    public override void ModifyWeaponKnockback(Item item, Player player, ref StatModifier knockback) =>
        knockback *= 1f + Read(item).Knockback / 100f;
    public override void ModifyItemScale(Item item, Player player, ref float scale) => scale *= 1f + Read(item).Size / 100f;
    public override void ModifyManaCost(Item item, Player player, ref float reduce, ref float mult) =>
        mult *= 1f - Read(item).Mana / 100f;
    public override void ModifyShootStats(Item item, Player player, ref Vector2 position, ref Vector2 velocity,
        ref int type, ref int damage, ref float knockback) => velocity *= 1f + Read(item).Velocity / 100f;
}
