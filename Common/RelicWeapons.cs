using System;
using System.Collections.Generic;
using System.Linq;
using Terraria.GameInput;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

// A vanilla thrown knife is ranged in 1.4.4. Keep the actual DamageClass
// intact for ammo, prefixes and other mods. Only resolve its accessory here.
internal static class RelicWeapons
{
    private static bool Thrown(int type) => type is ItemID.Shuriken or ItemID.ThrowingKnife
        or ItemID.PoisonedKnife or ItemID.SpikyBall or ItemID.Snowball or ItemID.Javelin
        or ItemID.BoneJavelin or ItemID.BoneDagger or ItemID.FrostDaggerfish or ItemID.StarAnise
        or ItemID.RottenEgg or ItemID.PaperAirplaneA or ItemID.PaperAirplaneB
        or ItemID.Grenade or ItemID.StickyGrenade or ItemID.BouncyGrenade or ItemID.PartyGirlGrenade
        or ItemID.MolotovCocktail or ItemID.Beenade or ItemID.Bone;

    internal static Affinity Form(Item item) =>
        item!=null && Thrown(item.type) && CombatAffinity.Attack(item)
            ? Affinity.Empyrean : CombatAffinity.Weapon(item);

    internal static Affinity Form(Projectile shot)
    {
        if (shot.minion || shot.sentry || ProjectileID.Sets.MinionShot[shot.type] ||
            ProjectileID.Sets.SentryShot[shot.type]) return Affinity.Stardust;
        if (shot.TryGetGlobalProjectile<WeaponOrigin>(out var origin) && origin.Weapon>0 &&
            ContentSamples.ItemsByType.TryGetValue(origin.Weapon,out Item source) && Form(source)==Affinity.Empyrean)
            return Affinity.Empyrean;
        return CombatAffinity.Shot(shot);
    }

    // Nanotech already grants +15% to the native Throwing class. Count
    // only the part a given modded weapon did not inherit from that class.
    internal static float ThrowingShare(Item item)
    {
        if (item.DamageType==DamageClass.Throwing) return 1;
        if (item.DamageType==DamageClass.Ranged || item.DamageType==DamageClass.Default ||
            item.DamageType==DamageClass.Generic) return 0;
        float inherited=item.DamageType.GetModifierInheritance(DamageClass.Throwing).damageInheritance;
        return float.IsFinite(inherited) ? Math.Clamp(inherited,0,1) : 0;
    }
}

// Nucleogenesis owns minion slots, explosion, immunities and knockback.
// Its DOT flags are separate. Restore only those flags to the values
// preceding THIS grant, retaining effects from independent equipment.
internal static class CalamityRelics
{
    private static ModPlayer role;
    private static System.Reflection.FieldInfo shadow, electric, astral, ammo;
    internal static bool Ready => role!=null && shadow!=null && electric!=null && astral!=null;
    private static List<int> rentals;
    private static Func<Item,ModKeybind> keyFor;
    internal static void Clear()
    {
        role=null; shadow=electric=astral=ammo=null;
        rentals=null; keyFor=null;
    }
    // The native pouch passes its own item to CalamityPlayer.ProcessTriggers.
    // Borrow that type once. Calamity alone handles the press and the ammo move.
    internal static void Reserve(Item source)
    {
        if (rentals!=null && keyFor!=null && !rentals.Contains(source.type))
            rentals.Add(source.type);
    }
    internal static string AmmoHint(Item source)
    {
        if (rentals==null || keyFor==null) return GearText.Text("AmmoUnavailable");
        var key=keyFor(source);
        if (key==null) {
            bool worn=!Main.dedServ && Main.LocalPlayer?.active==true &&
                Main.LocalPlayer.GetModPlayer<ZenithPlayer>().AmmoPouch!=null;
            return GearText.Text(worn?"AmmoSlots":"AmmoEquip");
        }
        var mode=PlayerInput.UsingGamepad?InputMode.XBoxGamepad:InputMode.Keyboard;
        List<string> assigned=null;
        if (PlayerInput.CurrentProfile!=null) {
            try { assigned=key.GetAssignedKeys(mode); }
            catch (KeyNotFoundException) { /* A new profile may not yet have a mod entry. */ }
        }
        string binding=assigned==null ? "" : string.Join(" / ",assigned
            .Where(k=>!string.IsNullOrWhiteSpace(k) && k!="None").Distinct());
        if (binding.Length==0) binding=GearText.Text("AmmoUnbound");
        return GearText.Text("AmmoKey",key.DisplayName.Value,binding);
    }
    internal static void Bind(Mod cal)
    {
        var keys=cal.Code.GetType("CalamityMod.CalamityKeybinds");
        rentals=keys?.GetField("KeybindRentalQueue")?.GetValue(null) as List<int>;
        var resolve=cal.Code.GetType("CalamityMod.CalamityKeybindsExtensions")?
            .GetMethod("GetDynamicModHotkey",new[]{typeof(Item)});
        if (resolve?.IsStatic==true && resolve.ReturnType==typeof(ModKeybind))
            keyFor=resolve.CreateDelegate<Func<Item,ModKeybind>>();
        if (cal.TryFind("CalamityPlayer",out role)) {
            System.Reflection.FieldInfo Flag(string key) {
                var f=role.GetType().GetField(key);
                return f?.FieldType==typeof(bool) && !f.IsInitOnly ? f : null;
            }
            var cost=role.GetType().GetField("ammoCost");
            if (cost?.FieldType==typeof(float) && !cost.IsInitOnly) ammo=cost;
            shadow=Flag("shadowMinions");
            electric=Flag("voltaicJelly");
            astral=Flag("starTaintedGenerator");
        }
        if (!Ready) cal.Logger.Warn("Project Zenith cannot separate the Nucleogenesis debuffs on this build.");
    }
    // Keep the other equipment's multiplicative ammo cost. Only amplify
    // the delta produced by this single native pouch.
    internal static void Pouch(ModItem item, Player p, bool hide, float extra)
    {
        if (extra>0 && ammo!=null && p.TryGetModPlayer(role,out ModPlayer state) &&
            ammo.GetValue(state) is float start) {
            item.UpdateAccessory(p,hide);
            float after=(float)ammo.GetValue(state);
            if (after<start && after>=0) ammo.SetValue(state,Math.Max(0,after-(start-after)*extra));
        } else item.UpdateAccessory(p,hide);
    }
    internal static void Equip(ModItem item, Player p, bool hide)
    {
        if (!Ready || !p.TryGetModPlayer(role,out ModPlayer state)) {
            item.UpdateAccessory(p,hide);
            return;
        }
        var a=shadow.GetValue(state);
        var b=electric.GetValue(state);
        var c=astral.GetValue(state);
        item.UpdateAccessory(p,hide);
        shadow.SetValue(state,a);
        electric.SetValue(state,b);
        astral.SetValue(state,c);
    }
}

