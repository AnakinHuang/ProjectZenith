using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

// A form selects PZ mechanics, never a replacement for the weapon's damage class.
// Keep the class-only part separate: two weapons of a hybrid class can use
// different resources, and mods may change DamageType on a live item.
internal enum Affinity : byte { Unknown, Solar, Vortex, Nebula, Stardust, Empyrean }

public sealed class CombatAffinity : ModSystem
{
    private static readonly Dictionary<DamageClass,Affinity> classes = new();

    public override void PostSetupContent()
    {
        classes.Clear();
        foreach (var type in ModContent.GetContent<DamageClass>()) {
            try { classes[type] = Identify(type); }
            catch (Exception e) {
                // A broken optional inheritance callback must not prevent loading.
                Mod.Logger.Warn($"Cannot inspect {type.FullName} ({e.GetType().Name}), using weapon traits.");
                classes[type] = Affinity.Unknown;
            }
        }
    }
    public override void Unload() => classes.Clear();

    internal static Affinity Of(DamageClass type)
    {
        if (type == null || type == DamageClass.Default || type == DamageClass.Generic) return Affinity.Unknown;
        if (type == DamageClass.Summon || type == DamageClass.SummonMeleeSpeed) return Affinity.Stardust;
        if (type == DamageClass.Melee || type == DamageClass.MeleeNoSpeed) return Affinity.Solar;
        if (type == DamageClass.Magic) return Affinity.Nebula;
        if (type == DamageClass.Ranged) return Affinity.Vortex;
        if (type == DamageClass.Throwing) return Affinity.Empyrean;
        return classes.TryGetValue(type,out var form) ? form : Affinity.Unknown;
    }

    private static Affinity Identify(DamageClass type)
    {
        switch (type.FullName) {
            case "CalamityMod/TrueMeleeDamageClass":
            case "CalamityMod/TrueMeleeNoSpeedDamageClass": return Affinity.Solar;
            case "CalamityMod/RogueDamageClass":
            case "CalamityMod/StealthDamageClass": return Affinity.Empyrean;
            case "ThoriumMod/HealerDamage":
            case "ThoriumMod/HealerToolDamageHybrid":
            case "ThoriumMod/HealerTool":
            case "ThoriumMod/BardDamage": return Affinity.Nebula;
            case "CalamityMod/AllClassDamageClass":
            case "CalamityMod/AverageDamageClass":
            case "ThoriumMod/TrueDamage": return Affinity.Unknown;
        }
        // Third-party classes may implement an optional profession without
        // exposing it in their name. These lookups run only during setup.
        bool Inherits(string mod,string name) =>
            ModContent.TryFind<DamageClass>(mod,name,out var basis) && type.CountsAsClass(basis);
        if (Inherits("CalamityMod","RogueDamageClass")) return Affinity.Empyrean;
        if (Inherits("ThoriumMod","HealerDamage") || Inherits("ThoriumMod","BardDamage")) return Affinity.Nebula;
        // Whips have melee speed but are still summons. A class that explicitly
        // inherits throwing gets its own form before ranged inheritance.
        if (type.CountsAsClass(DamageClass.Summon) || type.CountsAsClass(DamageClass.SummonMeleeSpeed))
            return Affinity.Stardust;
        if (type.CountsAsClass(DamageClass.Throwing)) return Affinity.Empyrean;
        // A custom throwing class can also inherit ranged effects. Recognize
        // class identity before the ranged fallback without catching flamethrowers.
        if (type.Name.StartsWith("Throwing",StringComparison.OrdinalIgnoreCase) ||
            type.Name.StartsWith("Thrower",StringComparison.OrdinalIgnoreCase) ||
            type.Name.StartsWith("Rogue",StringComparison.OrdinalIgnoreCase))return Affinity.Empyrean;
        if (type.CountsAsClass(DamageClass.Melee)) return Affinity.Solar;
        if (type.CountsAsClass(DamageClass.Ranged)) return Affinity.Vortex;
        if (type.CountsAsClass(DamageClass.Magic)) return Affinity.Nebula;

        // Only an unambiguous, positive damage inheritance wins. Do not
        // interpret attack speed, universal bonuses, or a tie as a profession.
        float best = 0;
        Affinity pick = Affinity.Unknown;
        void Consider(DamageClass basis, Affinity candidate)
        {
            float value = type.GetModifierInheritance(basis).damageInheritance;
            if (!float.IsFinite(value) || value <= 0 || value < best) return;
            pick = value == best ? Affinity.Unknown : candidate;
            best = value;
        }
        Consider(DamageClass.Melee, Affinity.Solar);
        Consider(DamageClass.Ranged, Affinity.Vortex);
        Consider(DamageClass.Magic, Affinity.Nebula);
        Consider(DamageClass.Summon, Affinity.Stardust);
        Consider(DamageClass.Throwing, Affinity.Empyrean);
        if (pick != Affinity.Unknown) return pick;
        // Last resort for independent classes. No translated display text.
        string name = type.Name;
        bool Has(string token) => name.Contains(token,StringComparison.OrdinalIgnoreCase);
        if (Has("Throwing") || Has("Rogue") || Has("Thrower") && !Has("Flamethrower")) return Affinity.Empyrean;
        if (Has("Bard") || Has("Healer") || Has("Support") || Has("Magic") || Has("Sorcer") || Has("Radiant"))
            return Affinity.Nebula;
        if (Has("Summon") || Has("Minion") || Has("Sentry")) return Affinity.Stardust;
        if (Has("Melee")) return Affinity.Solar;
        if (Has("Ranged")) return Affinity.Vortex;
        return Affinity.Unknown;
    }

    internal static bool Attack(Item item) => item != null && !item.IsAir && item.damage > 0 &&
        item.pick <= 0 && item.axe <= 0 && item.hammer <= 0 && item.createTile < 0 && item.createWall < 0 &&
        // Thorium's Pill is both independently usable and ammunition.
        // Only the held use animation is a cast. Loose ammo never is.
        (item.ammo == 0 || item.useStyle > 0 && item.useAnimation > 0 && item.shoot > 0) &&
        !item.accessory && item.healLife <= 0 && item.healMana <= 0;

    internal static bool HealingCast(Item item) => item != null && !item.IsAir && item.useStyle>0 &&
        item.damage==0 && item.DamageType?.FullName=="ThoriumMod/HealerTool";

    // Some modded hand throws use Default / Ranged for their actual damage.
    // Require an unambiguous hand launch. Do not reinterpret vanilla ranged
    // items, return hammers, controllers, ammunition or thrown melee blades.
    private static bool HandThrow(Item item)
    {
        if (item.ModItem==null || item.useAmmo!=0 || item.ammo!=0 || !item.noMelee ||
            item.useStyle!=ItemUseStyleID.Swing || item.shoot<=0 || item.shootSpeed<=0 ||
            item.channel || item.mana>0 || item.sentry || item.useAnimation<=0 ||
            item.DamageType!=DamageClass.Default && item.DamageType!=DamageClass.Ranged &&
            item.DamageType!=DamageClass.Generic) return false;
        if(!ContentSamples.ProjectilesByType.TryGetValue(item.shoot,out var p) ||
            !p.friendly || p.hostile || p.minion || p.sentry || p.npcProj || p.trap ||
            ProjectileID.Sets.MinionShot[p.type] || ProjectileID.Sets.SentryShot[p.type])return false;
        // Arrow-like javelins and hand-thrown stars/knives. Never use a
        // substring of the translated name or classify a whole mod at once.
        return p.aiStyle is 1 or 2 && !p.arrow || Of(p.DamageType)==Affinity.Empyrean;
    }

    internal static Affinity Weapon(Item item)
    {
        if (!Attack(item)) return Affinity.Unknown;
        if(HandThrow(item))return Affinity.Empyrean;
        var form = Of(item.DamageType);
        if (form != Affinity.Unknown) return form;
        if (item.sentry) return Affinity.Stardust;
        if (item.shoot > 0 && ContentSamples.ProjectilesByType.TryGetValue(item.shoot,out var shot) &&
            !shot.hostile && !shot.trap && !shot.npcProj) {
            if (shot.minion || shot.sentry) return Affinity.Stardust;
            var fromShot = Of(shot.DamageType);
            if (fromShot != Affinity.Unknown) return fromShot;
        }
        if (item.useAmmo > 0) return Affinity.Vortex;
        if (item.mana > 0 || item.channel && item.shoot > 0) return Affinity.Nebula;
        if (!item.noMelee && item.useStyle == ItemUseStyleID.Swing) return Affinity.Solar;
        if (item.shoot > 0 && item.useStyle > 0) return Affinity.Vortex;
        return Affinity.Unknown;
    }

    internal static Affinity Shot(Projectile shot)
    {
        if (shot.minion || shot.sentry || (uint)shot.type < ProjectileID.Sets.MinionShot.Length &&
            (ProjectileID.Sets.MinionShot[shot.type] || ProjectileID.Sets.SentryShot[shot.type]))
            return Affinity.Stardust;
        var form = Of(shot.DamageType);
        if (form != Affinity.Unknown) return form;
        if (shot.TryGetGlobalProjectile<WeaponOrigin>(out var source) && source.Weapon > 0 &&
            ContentSamples.ItemsByType.TryGetValue(source.Weapon, out var weapon)) return Weapon(weapon);
        return shot.arrow ? Affinity.Vortex : Affinity.Unknown;
    }

    // ai[2] is a single-precision integer. Preserve the six original codes
    // and pack custom class and swing separately, including the return blade.
    internal static int Encode(EchoSource kind, DamageClass type)
    {
        var standard = kind switch {
            EchoSource.Ranged => DamageClass.Ranged, EchoSource.Magic => DamageClass.Magic,
            EchoSource.Summon => DamageClass.Summon, _ => DamageClass.Melee
        };
        if (kind != EchoSource.Other && type == standard) return (int)kind;
        if (type == null || (uint)type.Type >= 32767) type = DamageClass.Generic;
        return (type.Type + 1) * 8 + (int)kind;
    }
    internal static DamageClass Decode(int code) => code >= 8
        ? DamageClassLoader.GetDamageClass(code / 8 - 1) ?? DamageClass.Generic
        : (EchoSource)code switch {
            EchoSource.Ranged => DamageClass.Ranged, EchoSource.Magic => DamageClass.Magic,
            EchoSource.Summon => DamageClass.Summon, _ => DamageClass.Melee
        };
}
