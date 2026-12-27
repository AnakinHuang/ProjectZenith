using System;
using System.ComponentModel;
using System.Reflection;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;

namespace ProjectZenith.Common;

// Numeric values preserve the previous 0/1/2 configuration key.
public enum RarityPolicy { Original, Relative, Zenith }

// World-wide reforge rules are independent of the four armor stat presets.
[BackgroundColor(27, 52, 70, 216)]
public sealed class ReforgeSettings : ModConfig
{
    public override ConfigScope Mode => ConfigScope.ServerSide;

    public override bool AcceptClientChanges(ModConfig pending, int who, ref NetworkText message) =>
        ZenithBalance.CanEdit(who, ref message) && base.AcceptClientChanges(pending, who, ref message);

    public override void OnChanged()
    {
        if (!Enum.IsDefined(RarityBoost)) RarityBoost = RarityPolicy.Zenith;
        // Treat files and network updates just like the integer editor.
        foreach (var field in typeof(ReforgeSettings).GetFields(BindingFlags.Public | BindingFlags.Instance))
            if (field.GetCustomAttribute<RangeAttribute>() is { Min: int min, Max: int max } &&
                field.GetValue(this) is int value)
                field.SetValue(this, Math.Clamp(value, min, max));
        ArmorBaseCost = UI.IntegerPrecisionPolicy.Normalize(ArmorBaseCost, 0, 300, 10);
        MiscCost = UI.IntegerPrecisionPolicy.Normalize(MiscCost, 0, 300, 10);
    }

    [Header("ArmorReforge")]
    [DefaultValue(true), BackgroundColor(87, 72, 62, 224)]
    public bool ArmorEnabled = true;

    [DefaultValue(true), BackgroundColor(87, 72, 62, 224)]
    public bool ArmorModdedPrefixes = true;

    [DefaultValue(100), Range(0, 300), Increment(10), SliderColor(240, 202, 115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    public int ArmorBaseCost = 100;

    [DefaultValue(false), BackgroundColor(87, 72, 62, 224)]
    public bool ArmorLegacyPricing;

    [Header("MiscReforge")]
    [DefaultValue(true), BackgroundColor(87, 72, 62, 224)]
    public bool MiscEnabled = true;

    [DefaultValue(true), BackgroundColor(87, 72, 62, 224)]
    public bool MiscModdedPrefixes = true;

    [DefaultValue(100), Range(0, 300), Increment(10), SliderColor(240, 202, 115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    public int MiscCost = 100;

    [DefaultValue(false), BackgroundColor(87, 72, 62, 224)]
    public bool MiscLegacyPricing;

    [Header("Goblin")]
    [DefaultValue(5), Range(0, 100), Increment(1), SliderColor(240, 202, 115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    public int FullChance = 5;

    [DefaultValue(20), Range(0, 100), Increment(1), SliderColor(240, 202, 115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    public int ClassChance = 20;

    [DefaultValue(5), Range(0, 100), Increment(1), SliderColor(240, 202, 115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    public int WeaponChance = 5;

    [DefaultValue(8), Range(0, 100), Increment(1), SliderColor(240, 202, 115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    public int AccessoryChance = 8;

    [DefaultValue(125), Range(100, 300), Increment(1), SliderColor(240, 202, 115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    public int ZenithBaseCost = 125;

    [DefaultValue(500), Range(100, 2000), Increment(1), SliderColor(240, 202, 115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    public int ArmorCost = 500;

    [DefaultValue(300), Range(100, 2000), Increment(1), SliderColor(240, 202, 115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    public int WeaponCost = 300;

    [DefaultValue(300), Range(100, 2000), Increment(1), SliderColor(240, 202, 115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    public int AccessoryCost = 300;

    [DefaultValue(RarityPolicy.Zenith), BackgroundColor(87, 72, 62, 224)]
    public RarityPolicy RarityBoost = RarityPolicy.Zenith;

    [Header("SwingTiming")]
    [DefaultValue(true), BackgroundColor(91, 60, 55, 224)]
    public bool ProtectMeleeTiming = true;

    [DefaultValue(false), BackgroundColor(91, 60, 55, 224)]
    public bool GlobalMeleeTiming;

    [DefaultValue(7), Range(1, 30), Increment(1), SliderColor(243, 156, 88)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(91, 60, 55, 224)]
    public int HoldoutTicks = 7;

    [DefaultValue(3), Range(1, 30), Increment(1), SliderColor(243, 156, 88)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(91, 60, 55, 224)]
    public int SwingTicks = 3;

    [DefaultValue(true), BackgroundColor(91, 60, 55, 224)]
    public bool ProtectWeaponPaths = true;

    [DefaultValue(4), Range(1, 30), Increment(1), SliderColor(243, 156, 88)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(91, 60, 55, 224)]
    public int WhipTicks = 4;

    [DefaultValue(3), Range(1, 30), Increment(1), SliderColor(243, 156, 88)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(91, 60, 55, 224)]
    public int SpearTicks = 3;

    [Header("Growth")]
    [DefaultValue(33), Range(0, 100), Increment(1), SliderColor(131, 229, 229)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(43, 80, 94, 224)]
    public int Early = 33;

    [DefaultValue(67), Range(0, 100), Increment(1), SliderColor(131, 229, 229)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(43, 80, 94, 224)]
    public int Hard = 67;

    [DefaultValue(100), Range(0, 100), Increment(1), SliderColor(131, 229, 229)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(43, 80, 94, 224)]
    public int Moon = 100;

    [DefaultValue(120), Range(0, 200), Increment(1), SliderColor(131, 229, 229)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(43, 80, 94, 224)]
    public int Union = 120;

    [Header("Solar")]
    [DefaultValue(5), Range(0, 40), Increment(1), SliderColor(243, 156, 88)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(91, 60, 55, 224)]
    public int Melee = 5;

    [DefaultValue(15), Range(0, 100), Increment(1), SliderColor(243, 156, 88)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(91, 60, 55, 224)]
    public int Reduction = 15;

    [DefaultValue(3), Range(0, 100), Increment(1), SliderColor(243, 156, 88)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(91, 60, 55, 224)]
    public int Life = 3;

    [DefaultValue(4), Range(0, 30), Increment(1), SliderColor(243, 156, 88)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(91, 60, 55, 224)]
    public int LifePercent = 4;

    [DefaultValue(2), Range(0, 30), Increment(1), SliderColor(243, 156, 88)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(91, 60, 55, 224)]
    public int Regen = 2;

    [DefaultValue(8), Range(0, 50), Increment(1), SliderColor(243, 156, 88)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(91, 60, 55, 224)]
    public int Defense = 8;

    [DefaultValue(5), Range(0, 50), Increment(1), SliderColor(243, 156, 88)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(91, 60, 55, 224)]
    public int MeleeSpeed = 5;

    [Header("Vortex")]
    [DefaultValue(5), Range(0, 50), Increment(1), SliderColor(97, 227, 192)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(38, 78, 82, 224)]
    public int Ranged = 5;

    [DefaultValue(5), Range(0, 50), Increment(1), SliderColor(97, 227, 192)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(38, 78, 82, 224)]
    public int Stride = 5;

    [DefaultValue(5), Range(0, 50), Increment(1), SliderColor(97, 227, 192)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(38, 78, 82, 224)]
    public int Acceleration = 5;

    [DefaultValue(5), Range(0, 50), Increment(1), SliderColor(97, 227, 192)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(38, 78, 82, 224)]
    public int Jump = 5;

    [DefaultValue(5), Range(0, 50), Increment(1), SliderColor(97, 227, 192)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(38, 78, 82, 224)]
    public int Flight = 5;

    [DefaultValue(6), Range(0, 50), Increment(1), SliderColor(97, 227, 192)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(38, 78, 82, 224)]
    public int Ammo = 6;

    [DefaultValue(3), Range(0, 50), Increment(1), SliderColor(97, 227, 192)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(38, 78, 82, 224)]
    public int Crit = 3;

    [DefaultValue(5), Range(0, 50), Increment(1), SliderColor(97, 227, 192)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(38, 78, 82, 224)]
    public int CritPower = 5;

    [Header("Nebula")]
    [DefaultValue(5), Range(0, 40), Increment(1), SliderColor(211, 153, 248)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(73, 57, 99, 224)]
    public int Magic = 5;

    [DefaultValue(10), Range(0, 100), Increment(1), SliderColor(211, 153, 248)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(73, 57, 99, 224)]
    public int ManaRegen = 10;

    [DefaultValue(5), Range(0, 30), Increment(1), SliderColor(211, 153, 248)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(73, 57, 99, 224)]
    public int ManaCost = 5;

    [DefaultValue(10), Range(0, 200), Increment(1), SliderColor(211, 153, 248)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(73, 57, 99, 224)]
    public int Mana = 10;

    [DefaultValue(5), Range(0, 40), Increment(1), SliderColor(211, 153, 248)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(73, 57, 99, 224)]
    public int ManaPercent = 5;

    [Header("Stardust")]
    [DefaultValue(5), Range(0, 40), Increment(1), SliderColor(128, 201, 255)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(45, 70, 105, 224)]
    public int Summon = 5;

    [DefaultValue(1), Range(0, 5), Increment(1), SliderColor(128, 201, 255)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(45, 70, 105, 224)]
    public int Minions = 1;

    [DefaultValue(1), Range(0, 5), Increment(1), SliderColor(128, 201, 255)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(45, 70, 105, 224)]
    public int Sentries = 1;

    [DefaultValue(5), Range(0, 60), Increment(1), SliderColor(128, 201, 255)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(45, 70, 105, 224)]
    public int Reach = 5;

    [DefaultValue(5), Range(0, 60), Increment(1), SliderColor(128, 201, 255)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(45, 70, 105, 224)]
    public int WhipSpeed = 5;

    [Header("Empyrean")]
    [DefaultValue(5), Range(0, 40), Increment(1), SliderColor(237, 110, 128)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(92, 49, 68, 224)]
    public int Rogue = 5;

    [DefaultValue(8), Range(0, 100), Increment(1), SliderColor(237, 110, 128)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(92, 49, 68, 224)]
    public int Recovery = 8;

    [DefaultValue(5), Range(0, 100), Increment(1), SliderColor(237, 110, 128)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(92, 49, 68, 224)]
    public int Stealth = 5;

    [DefaultValue(3), Range(0, 60), Increment(1), SliderColor(237, 110, 128)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(92, 49, 68, 224)]
    public int Pierce = 3;

    [DefaultValue(5), Range(0, 60), Increment(1), SliderColor(237, 110, 128)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(92, 49, 68, 224)]
    public int Velocity = 5;

    [Header("Charm")]
    [DefaultValue(4), Range(0, 30), Increment(1), SliderColor(240, 202, 115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    public int CharmDamage = 4;

    [DefaultValue(4), Range(0, 30), Increment(1), SliderColor(240, 202, 115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    public int CharmMeleeSpeed = 4;

    [DefaultValue(4), Range(0, 30), Increment(1), SliderColor(240, 202, 115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    public int CharmCrit = 4;

    [DefaultValue(4), Range(0, 30), Increment(1), SliderColor(240, 202, 115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    public int CharmArmor = 4;

    [DefaultValue(8), Range(0, 100), Increment(1), SliderColor(240, 202, 115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    public int CharmRecovery = 8;

    [DefaultValue(20), Range(0, 100), Increment(1), SliderColor(240, 202, 115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    public int CharmMana = 20;

    [DefaultValue(2), Range(0, 30), Increment(1), SliderColor(240, 202, 115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    public int CharmMagic = 2;

    [DefaultValue(2), Range(0, 30), Increment(1), SliderColor(240, 202, 115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    public int CharmCost = 2;

    [DefaultValue(3), Range(0, 40), Increment(1), SliderColor(240, 202, 115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    public int CharmPierce = 3;

    [Header("Legendary")]
    [DefaultValue(17), Range(0, 50), Increment(1), SliderColor(240, 202, 115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    public int LegendaryDamage = 17;

    [DefaultValue(12), Range(0, 50), Increment(1), SliderColor(240, 202, 115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    public int LegendarySpeed = 12;

    [DefaultValue(6), Range(0, 50), Increment(1), SliderColor(240, 202, 115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    public int LegendaryCrit = 6;

    [DefaultValue(12), Range(0, 50), Increment(1), SliderColor(240, 202, 115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    public int LegendarySize = 12;

    [DefaultValue(17), Range(0, 50), Increment(1), SliderColor(240, 202, 115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    public int LegendaryKnockback = 17;

    [Header("Unreal")]
    [DefaultValue(17), Range(0, 50), Increment(1), SliderColor(240, 202, 115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    public int UnrealDamage = 17;

    [DefaultValue(12), Range(0, 50), Increment(1), SliderColor(240, 202, 115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    public int UnrealSpeed = 12;

    [DefaultValue(6), Range(0, 50), Increment(1), SliderColor(240, 202, 115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    public int UnrealCrit = 6;

    [DefaultValue(12), Range(0, 50), Increment(1), SliderColor(240, 202, 115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    public int UnrealVelocity = 12;

    [DefaultValue(17), Range(0, 50), Increment(1), SliderColor(240, 202, 115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    public int UnrealKnockback = 17;

    [Header("Mythical")]
    [DefaultValue(17), Range(0, 50), Increment(1), SliderColor(240, 202, 115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    public int MythicalDamage = 17;

    [DefaultValue(12), Range(0, 50), Increment(1), SliderColor(240, 202, 115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    public int MythicalSpeed = 12;

    [DefaultValue(6), Range(0, 50), Increment(1), SliderColor(240, 202, 115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    public int MythicalCrit = 6;

    [DefaultValue(12), Range(0, 50), Increment(1), SliderColor(240, 202, 115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    public int MythicalMana = 12;

    [DefaultValue(17), Range(0, 50), Increment(1), SliderColor(240, 202, 115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    public int MythicalKnockback = 17;

    [Header("Godly")]
    [DefaultValue(17), Range(0, 50), Increment(1), SliderColor(240, 202, 115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    public int GodlyDamage = 17;

    [DefaultValue(6), Range(0, 50), Increment(1), SliderColor(240, 202, 115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    public int GodlyCrit = 6;

    [DefaultValue(17), Range(0, 50), Increment(1), SliderColor(240, 202, 115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    public int GodlyKnockback = 17;

    [Header("Demonic")]
    [DefaultValue(17), Range(0, 50), Increment(1), SliderColor(240, 202, 115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    public int DemonicDamage = 17;

    [DefaultValue(6), Range(0, 50), Increment(1), SliderColor(240, 202, 115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    public int DemonicCrit = 6;

    [Header("Ruthless")]
    [DefaultValue(20), Range(0, 50), Increment(1), SliderColor(240, 202, 115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    public int RuthlessDamage = 20;

    [DefaultValue(8), Range(0, 50), Increment(1), SliderColor(240, 202, 115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    public int RuthlessPenalty = 8;

    [Header("Flawless")]
    [DefaultValue(17), Range(0, 50), Increment(1), SliderColor(240, 202, 115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    public int FlawlessDamage = 17;

    [DefaultValue(12), Range(0, 50), Increment(1), SliderColor(240, 202, 115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    public int FlawlessSpeed = 12;

    [DefaultValue(6), Range(0, 50), Increment(1), SliderColor(240, 202, 115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    public int FlawlessCrit = 6;

    [DefaultValue(12), Range(0, 50), Increment(1), SliderColor(240, 202, 115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    public int FlawlessVelocity = 12;

    [DefaultValue(17), Range(0, 50), Increment(1), SliderColor(240, 202, 115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    public int FlawlessStrike = 17;
}
