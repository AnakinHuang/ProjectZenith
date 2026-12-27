using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using static ProjectZenith.Common.ZenithPrefix;

namespace ProjectZenith.Common;

// Only a reforge (-2) can draw PZ prefixes. Let the caller own the price
// outside the Goblin, and leave the standard acquisition pool untouched.
public sealed class ReforgePool : GlobalItem
{
    private const int Probe = -3, Reforge = -2;
    [ThreadStatic] private static Item preview;

    public override void Load()
    {
        On_Item.Prefix += Roll;
    }

    public override void Unload()
    {
        On_Item.Prefix -= Roll;
        preview = null;
    }

    // The base provider owns availability. Only PZ decides whether to
    // substitute its own class or Unbound roll in a permitted pool.
    internal static bool AllowsZenithArmor => Settings.ArmorEnabled &&
        ArmorSlots.Rules is { Enabled: true, Modded: true };

    internal static bool Armor(Item item) =>
        (item.headSlot >= 0 || item.bodySlot >= 0 || item.legSlot >= 0) &&
        !item.vanity && !item.IsAir && item.maxStack == 1 && item.ammo == 0 &&
        ItemID.Sets.CanGetPrefixes[item.type];

    // The active provider grants eligibility without moving equipment
    // into regular accessory slots. Explicit IDs still work for old saves.
    internal static bool Accessory(Item item) => !item.IsAir && !item.vanity && !Armor(item)
        && item.CanHavePrefixes() && item.IsAPrefixableAccessory();

    // A provider can expose a misc item as an accessory only while probing it.
    // Classify the item itself so quotes and automatic menus see the same rule.
    internal static bool MiscEquipment(Item item) => MiscSlots.Slot(item) >= 0;

    // This switch affects new random rolls only. Keep Accessory available
    // for explicit prefix IDs, existing items and third-party reforge pools.
    private static bool AllowAccessoryRoll(Item item) => Settings.MiscEnabled || !MiscEquipment(item);

    // Combat eligibility excludes picks, axes and hammers. Reforging follows
    // the ordinary item pool instead, without creating a category for any item.
    internal static bool Weapon(Item item) => item != null && !item.IsAir &&
        !ArmorSlots.IsPiece(item) && item.CanHavePrefixes() && item.GetPrefixCategories().Count > 0;

    // Editor probes enumerate PZ entries explicitly. The remaining samples
    // must still reach vanilla and other mods even at 100% configured odds.
    internal static bool SampleOther(Item copy, int request = Reforge)
    {
        var previous = preview;
        preview = copy;
        try { return copy.Prefix(request); }
        finally { preview = previous; }
    }

    private static bool Win(int percent) => percent > 0 && (percent >= 100 || Main.rand.Next(100) < percent);

    private static bool Roll(On_Item.orig_Prefix orig, Item item, int request)
    {
        if (ReferenceEquals(item, preview)) return orig(item, request);
        if (request == Probe && Armor(item) && AllowsZenithArmor) {
            if (orig(item, request)) return true;
            return ItemLoader.PrefixChance(item, Probe, Main.rand) != false && ArmorChoice(item, false) > 0;
        }
        if (request != Reforge)
            return request >= PrefixID.Count && PrefixLoader.GetPrefix(request) is ZenithPrefix prefix
                ? Apply(orig, item, prefix) : orig(item, request);
        bool unlocked = UnboundCollection.CanRoll(Main.CurrentPlayer) && !ReforgePayment.BaseOnly(item);
        var s = Settings;
        int result = 0;
        if (Armor(item)) {
            if (AllowsZenithArmor) {
                int full = ModContent.PrefixType<UnboundArmor>();
                if (unlocked && Win(s.FullChance) && item.CanApplyPrefix(full)) result = full;
                else if (Win(s.ClassChance)) result = ArmorChoice(item, true);
            }
        }
        else if (unlocked && Accessory(item)) {
            int full = ModContent.PrefixType<UnboundAccessory>();
            if (AllowAccessoryRoll(item) && Win(s.AccessoryChance) && item.CanApplyPrefix(full)) result = full;
        }
        else if (unlocked && Weapon(item) && Win(s.WeaponChance)) {
            result = WeaponPrefix.Choose(item);
        }
        // A positive ID takes tML's explicit path, so honor any veto of
        // random reforging before submitting a winning ID for validation.
        if (result > 0) {
            if (ItemLoader.PrefixChance(item, Reforge, Main.rand) == false) return false;
            if (Apply(orig, item, (ZenithPrefix)PrefixLoader.GetPrefix(result))) return true;
        }
        return orig(item, request);
    }

    // All paths, including save/load, sync and editors, use the same tier.
    // Assign it after tML has applied its value scaling and ordinary rarity cap.
    private static bool Apply(On_Item.orig_Prefix orig, Item item, ZenithPrefix prefix)
    {
        int original = item.rare;
        if (!orig(item, prefix.Type)) return false;
        if (item.prefix == prefix.Type)
            item.rare = ZenithGrades.ForPrefix(original, prefix, Settings.RarityBoost);
        return true;
    }

    private static int ArmorChoice(Item item, bool random)
    {
        Span<int> paths = stackalloc int[] {
            ModContent.PrefixType<SolarPrefix>(), ModContent.PrefixType<VortexPrefix>(),
            ModContent.PrefixType<NebulaPrefix>(), ModContent.PrefixType<StardustPrefix>(),
            ModContent.PrefixType<EmpyreanPrefix>()
        };
        int count = 0;
        for (int i = 0; i < (Empyrean.Available ? 5 : 4); ++i) {
            if (!item.CanApplyPrefix(paths[i])) continue;
            if (!random) return paths[i];
            paths[count++] = paths[i];
        }
        return count == 0 ? 0 : paths[Main.rand.Next(count)];
    }

    // Eligibility without the collection gate, shared by the price and the
    // locked-slot hint. Never consume a random draw to display either one.
    internal static bool OffersUnbound(Item item)
    {
        var s = Settings;
        if (Armor(item)) return AllowsZenithArmor && s.FullChance > 0 &&
            item.CanApplyPrefix(ModContent.PrefixType<UnboundArmor>());
        if (Accessory(item)) return s.AccessoryChance > 0 && AllowAccessoryRoll(item) &&
            item.CanApplyPrefix(ModContent.PrefixType<UnboundAccessory>());
        return s.WeaponChance > 0 && Weapon(item) && WeaponPrefix.Choose(item, false) > 0;
    }

    // The auto menus already check item compatibility. Filter their candidates
    // using the actual random pool, without drawing a prefix or spending coins.
    internal static bool AutoTarget(Item item, ZenithPrefix prefix, bool unlocked)
    {
        var s = Settings;
        if (prefix is ArmorPrefix) {
            if (!AllowsZenithArmor || !Armor(item)) return false;
            bool full = unlocked && s.FullChance > 0 && item.CanApplyPrefix(ModContent.PrefixType<UnboundArmor>());
            if (prefix is UnboundArmor) return full;
            if (full && s.FullChance == 100 || prefix is EmpyreanPrefix && !Empyrean.Available) return false;
            // At zero, the base provider handles every non-Unbound roll.
            return s.ClassChance > 0;
        }
        return unlocked && (prefix is WeaponPrefix ? s.WeaponChance > 0 && Weapon(item) :
            prefix is UnboundAccessory && s.AccessoryChance > 0 && Accessory(item) && AllowAccessoryRoll(item));
    }

    // A host can switch armor reforging off while an item is still in the
    // Goblin's slot. Recheck before Terraria charges and clears its prefix.
    // Other mods may still supply a usable armor pool.
    public override bool CanReforge(Item item) =>
        !Armor(item) || AllowsZenithArmor || ReferenceEquals(item, preview) || SampleOther(item, Probe);

    public override void UpdateEquip(Item item, Player player)
    {
        if (item.prefix >= PrefixID.Count && PrefixLoader.GetPrefix(item.prefix) is ArmorPrefix prefix &&
            Armor(item) && ArmorSlots.Rules.Modded)
            player.GetModPlayer<ReforgePlayer>().Wear(new ArmorPrefix.Stats(item, prefix), prefix is UnboundArmor);
    }
}
