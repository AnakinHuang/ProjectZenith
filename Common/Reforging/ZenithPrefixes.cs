using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

// Use tML's Custom category for explicit selection and reforging, keeping
// natural acquisition separate. Persistence uses the stable mod/name pair.
public abstract class ZenithPrefix : ModPrefix
{
    public sealed override PrefixCategory Category => PrefixCategory.Custom;
    internal static ReforgeSettings Settings => ModContent.GetInstance<ReforgeSettings>();
    internal static int Stage => NPC.downedMoonlord ? 2 : Main.hardMode ? 1 : 0;
    internal static int Strength => Stage switch { 0 => Settings.Early, 1 => Settings.Hard, _ => Settings.Moon };
    internal static int Round(float value) => (int)MathF.Round(value, MidpointRounding.AwayFromZero);

    // Keep the original default sell value independent of the displayed tier.
    public sealed override void ModifyValue(ref float valueMult) => valueMult *= 1.21f;

    protected TooltipLine Text(string key, params object[] args) =>
        new(Mod, "Zenith" + key, Language.GetTextValue("Mods.ProjectZenith.Reforging." + key, args)) {
            IsModifier = true
        };

    protected TooltipLine Progress() {
        string stage = Language.GetTextValue("Mods.ProjectZenith.Reforging.Stage" + Stage);
        var line = Text("Progress", stage, Strength);
        line.OverrideColor = new Color(227, 201, 137);
        return line;
    }
}

public sealed class SolarPrefix : ArmorPrefix { internal override ArmorForm Path => ArmorForm.Solar; }
public sealed class VortexPrefix : ArmorPrefix { internal override ArmorForm Path => ArmorForm.Vortex; }
public sealed class NebulaPrefix : ArmorPrefix { internal override ArmorForm Path => ArmorForm.Nebula; }
public sealed class StardustPrefix : ArmorPrefix { internal override ArmorForm Path => ArmorForm.Stardust; }
public sealed class EmpyreanPrefix : ArmorPrefix { internal override ArmorForm Path => ArmorForm.Empyrean; }
public sealed class UnboundArmor : ArmorPrefix { internal override ArmorForm Path => ArmorForm.Zenith; }

public abstract class ArmorPrefix : ZenithPrefix
{
    private const int MinionThreshold = 50, SentryThreshold = 100;
    internal abstract ArmorForm Path { get; }
    public override bool CanRoll(Item item) => ReforgePool.Armor(item);
    internal bool Has(ArmorForm form) => Path == ArmorForm.Zenith || Path == form;

    // Use the same resolved stats for the tooltip and equipment hooks.
    internal readonly struct Stats
    {
        public readonly float Melee, Reduction, LifePercent, MeleeSpeed, Ranged, Stride, Acceleration, Jump,
            Flight, Ammo, Crit, CritPower, Magic, ManaCost, ManaPercent, Summon, Reach, WhipSpeed,
            Rogue, Recovery, Stealth, Velocity;
        public readonly int Life, Regen, Defense, Mana, ManaRegen, Minions, Sentries, Pierce;
        public Stats(Item item, ArmorPrefix prefix) {
            var s = Settings;
            int stage = Strength;
            float power = stage / 100f * (prefix.Path == ArmorForm.Zenith ? s.Union / 100f : 1f);
            float Scale(int v) => MathF.Round(v * power, 1);
            int Flat(int v) => Round(v * power);
            if (prefix.Has(ArmorForm.Solar)) {
                Melee = Scale(s.Melee);
                Reduction = Scale(s.Reduction) / 10f;
                Life = Flat(s.Life);
                LifePercent = Scale(s.LifePercent);
                Regen = Flat(s.Regen);
                int defense = item.ModItem switch {
                    Items.ZenithHelm => Tuning.Gear.HelmArmor,
                    Items.ZenithPlate => Tuning.Gear.PlateArmor,
                    Items.ZenithGreaves => Tuning.Gear.LegArmor,
                    _ => Math.Max(0, item.defense)
                };
                Defense = Round(defense * Scale(s.Defense) / 100f);
                MeleeSpeed = Scale(s.MeleeSpeed);
            }
            if (prefix.Has(ArmorForm.Vortex)) {
                Ranged = Scale(s.Ranged);
                Stride = Scale(s.Stride);
                Acceleration = Scale(s.Acceleration);
                Jump = Scale(s.Jump);
                Flight = Scale(s.Flight);
                Ammo = Scale(s.Ammo);
                Crit = Scale(s.Crit);
                CritPower = Scale(s.CritPower);
            }
            if (prefix.Has(ArmorForm.Nebula)) {
                Magic = Scale(s.Magic);
                ManaRegen = Flat(s.ManaRegen);
                ManaCost = Scale(s.ManaCost);
                Mana = Flat(s.Mana);
                ManaPercent = Scale(s.ManaPercent);
            }
            if (prefix.Has(ArmorForm.Stardust)) {
                Summon = Scale(s.Summon);
                Minions = stage >= MinionThreshold && power > 0 ? s.Minions : 0;
                Sentries = stage >= SentryThreshold && power > 0 ? s.Sentries : 0;
                Reach = Scale(s.Reach);
                WhipSpeed = Scale(s.WhipSpeed);
            }
            if (prefix.Has(ArmorForm.Empyrean)) {
                Rogue = Scale(s.Rogue);
                Recovery = Scale(s.Recovery);
                Stealth = Scale(s.Stealth);
                Pierce = Flat(s.Pierce);
                Velocity = Scale(s.Velocity);
            }
        }
    }

    public override IEnumerable<TooltipLine> GetTooltipLines(Item item)
    {
        if (Path == ArmorForm.Zenith && Settings.Union == 0) {
            yield return Text("ArmorOff");
            yield break;
        }
        var a = new Stats(item, this);
        yield return Progress();
        if (Has(ArmorForm.Solar)) {
            yield return Text("Solar", a.Melee, a.MeleeSpeed, a.Defense, a.Reduction);
            yield return Text("Life", a.Life, a.LifePercent, a.Regen * .5f);
        }
        if (Has(ArmorForm.Vortex)) {
            yield return Text("Vortex", a.Ranged, a.Crit, a.CritPower, a.Ammo);
            yield return Text("Motion", a.Stride, a.Acceleration, a.Jump, a.Flight);
        }
        if (Has(ArmorForm.Nebula)) {
            yield return Text("Nebula", a.Magic, a.ManaCost, a.ManaRegen);
            yield return Text("Mana", a.Mana, a.ManaPercent);
        }
        if (Has(ArmorForm.Stardust)) {
            yield return Text("Stardust", a.Summon, a.Reach, a.WhipSpeed);
            if (Settings.Minions > 0 || Settings.Sentries > 0) {
                static string Slot(int amount, int configured, int threshold) =>
                    configured == 0 ? GearText.Text("Disabled") :
                    amount > 0 ? "+" + amount : GearText.Text("Reforging.SlotsLocked", threshold);
                yield return Text("Slots", Slot(a.Minions, Settings.Minions, MinionThreshold),
                    Slot(a.Sentries, Settings.Sentries, SentryThreshold));
            }
        }
        if (Has(ArmorForm.Empyrean)) {
            if (Empyrean.Available) yield return Text("Empyrean", a.Rogue, a.Stealth, a.Recovery);
            yield return Text("Projectiles", a.Pierce, a.Velocity);
        }
    }
}

public sealed class UnboundAccessory : ZenithPrefix
{
    public override bool CanRoll(Item item) => ReforgePool.Accessory(item);
    private static int Pierce => Round(Settings.CharmPierce * Strength / 100f);

    public override void ApplyAccessoryEffects(Player player)
    {
        var s = Settings;
        player.GetDamage(DamageClass.Generic) += s.CharmDamage / 100f;
        var wearer = player.GetModPlayer<ReforgePlayer>();
        wearer.AddUnboundSpeed(s.CharmMeleeSpeed);
        player.GetCritChance(DamageClass.Generic) += s.CharmCrit;
        player.statManaMax2 += s.CharmMana;
        player.statDefense += s.CharmArmor;
        player.GetArmorPenetration(DamageClass.Generic) += Pierce;
        if (!Empyrean.Available) return;
        player.GetDamage(DamageClass.Magic) += s.CharmMagic / 100f;
        wearer.ReduceUnboundCost(s.CharmCost);
        Empyrean.ReforgeStealth(player, 0, s.CharmRecovery);
    }

    public override IEnumerable<TooltipLine> GetTooltipLines(Item item)
    {
        var s = Settings;
        yield return Text("Charm", s.CharmDamage, s.CharmArmor, s.CharmMana);
        if (s.CharmMeleeSpeed > 0) yield return Text("CharmMeleeSpeed", s.CharmMeleeSpeed);
        if (s.CharmCrit > 0) yield return Text("CharmCrit", s.CharmCrit);
        if (Empyrean.Available) {
            yield return Text("CharmCal", s.CharmRecovery);
            yield return Text("CharmMagic", s.CharmMagic, s.CharmCost);
        }
        yield return Text("Penetration", Language.GetTextValue("Mods.ProjectZenith.Reforging.Stage" + Stage), Pierce);
    }
}
