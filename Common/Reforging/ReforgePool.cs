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
    [ThreadStatic] private static Item autoQuote;

    public override void Load()
    {
        On_Item.CanHavePrefixes += CanHavePrefixes;
        On_Item.Prefix += Roll;
    }

    public override void Unload()
    {
        On_Item.CanHavePrefixes -= CanHavePrefixes;
        On_Item.Prefix -= Roll;
        preview = null;
        autoQuote = null;
    }

    internal static bool Armor(Item item) =>
        (item.headSlot >= 0 || item.bodySlot >= 0 || item.legSlot >= 0) &&
        !item.vanity && !item.IsAir && item.maxStack == 1 && item.ammo == 0 &&
        ItemID.Sets.CanGetPrefixes[item.type];

    internal static bool Accessory(Item item) => item.accessory && !item.vanity && !Armor(item)
        && item.CanHavePrefixes() && item.IsAPrefixableAccessory();

    // Combat eligibility excludes picks, axes and hammers. Reforging follows
    // the ordinary item pool instead, without creating a category for any item.
    internal static bool Weapon(Item item) => item != null && !item.IsAir &&
        !Armor(item) && item.CanHavePrefixes() && item.GetPrefixCategories().Count > 0;

    // Keep direct ID lookup, item loading and editor selection available even
    // when new armor rolls are disabled. Only -3 and -2 open the random pool.
    private static bool CanHavePrefixes(On_Item.orig_CanHavePrefixes orig, Item item) =>
        orig(item) || Armor(item);

    private static bool AtGoblin(Item item)
    {
        if (!ReferenceEquals(item, Main.reforgeItem) || Main.dedServ) return false;
        int npc = Main.LocalPlayer.talkNPC;
        return (uint)npc < Main.maxNPCs && Main.npc[npc] is { active: true, type: NPCID.GoblinTinkerer };
    }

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
        if (request == Probe && Armor(item) && Settings.ArmorEnabled) {
            if (orig(item, request)) return true;
            return ItemLoader.PrefixChance(item, Probe, Main.rand) != false && ArmorChoice(item, false) > 0;
        }
        if (request != Reforge)
            return request >= PrefixID.Count && PrefixLoader.GetPrefix(request) is ZenithPrefix prefix
                ? Apply(orig, item, prefix) : orig(item, request);
        bool unlocked = UnboundCollection.CanRoll(Main.CurrentPlayer);
        var s = Settings;
        int result = 0;
        if (Armor(item)) {
            if (s.ArmorEnabled) {
                int full = ModContent.PrefixType<UnboundArmor>();
                if (unlocked && Win(s.FullChance) && item.CanApplyPrefix(full)) result = full;
                else if (Win(s.ClassChance) || !orig(item, Probe)) result = ArmorChoice(item, true);
            }
        }
        else if (unlocked && Accessory(item)) {
            if (Win(s.AccessoryChance)) result = ModContent.PrefixType<UnboundAccessory>();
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
        if (Armor(item)) return s.ArmorEnabled && s.FullChance > 0 &&
            item.CanApplyPrefix(ModContent.PrefixType<UnboundArmor>());
        if (Accessory(item)) return s.AccessoryChance > 0 &&
            item.CanApplyPrefix(ModContent.PrefixType<UnboundAccessory>());
        return s.WeaponChance > 0 && Weapon(item) && WeaponPrefix.Choose(item, false) > 0;
    }

    // The auto menus already check item compatibility. Filter their candidates
    // using the actual random pool, without drawing a prefix or spending coins.
    internal static bool AutoTarget(Item item, ZenithPrefix prefix, bool unlocked)
    {
        var s = Settings;
        if (prefix is ArmorPrefix) {
            if (!s.ArmorEnabled || !Armor(item)) return false;
            bool full = unlocked && s.FullChance > 0 && item.CanApplyPrefix(ModContent.PrefixType<UnboundArmor>());
            if (prefix is UnboundArmor) return full;
            if (full && s.FullChance == 100 || prefix is EmpyreanPrefix && !Empyrean.Available) return false;
            // Without an outside pool, class prefixes are the armor fallback.
            return s.ClassChance > 0 || !SampleOther(item, Probe);
        }
        return unlocked && (prefix is WeaponPrefix ? s.WeaponChance > 0 :
            prefix is UnboundAccessory && s.AccessoryChance > 0);
    }

    // Scope the normal price hook to the two replacement Goblin slots.
    // Other callers, including remote reforges, still set their own prices.
    internal static bool AutoPrice(Item item, ref int price, ref bool discount)
    {
        var previous = autoQuote;
        autoQuote = item;
        try { return ItemLoader.ReforgePrice(item, ref price, ref discount); }
        finally { autoQuote = previous; }
    }

    // A host can switch armor reforging off while an item is still in the
    // Goblin's slot. Recheck before Terraria charges and clears its prefix.
    // Other mods may still supply a usable armor pool.
    public override bool CanReforge(Item item) =>
        !Armor(item) || Settings.ArmorEnabled || ReferenceEquals(item, preview) || SampleOther(item, Probe);

    public override bool ReforgePrice(Item item, ref int reforgePrice, ref bool canApplyDiscount)
    {
        if (!ReferenceEquals(item, autoQuote) && !AtGoblin(item)) return true;
        var s = Settings;
        bool unbound = UnboundCollection.CanRoll(Main.LocalPlayer) && OffersUnbound(item);
        int cost = 100;
        if (Armor(item)) {
            // With no outside armor pool the class roll acts as the base pool.
            if (s.ArmorEnabled && (s.ClassChance > 0 || unbound || !SampleOther(item, Probe)))
                cost = s.ArmorCost;
        }
        else if (unbound) cost = Accessory(item) ? s.AccessoryCost : s.WeaponCost;
        if (cost > 100 && reforgePrice > 0)
            reforgePrice = (int)Math.Min(int.MaxValue / 2, (long)reforgePrice * cost / 100);
        return true;
    }

    public override void UpdateEquip(Item item, Player player)
    {
        if (item.prefix >= PrefixID.Count && PrefixLoader.GetPrefix(item.prefix) is ArmorPrefix prefix && Armor(item))
            player.GetModPlayer<ReforgePlayer>().Wear(new ArmorPrefix.Stats(item, prefix), prefix is UnboundArmor);
    }
}
