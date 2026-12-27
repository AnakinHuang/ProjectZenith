using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.Utilities;

namespace ProjectZenith.Common;

// Armor Reforge and Equipment Reforge are independent providers. Each
// item family elects its owner once, without coupling the config switches.
internal static class ArmorSlots
{
    internal static bool Provider => !ModLoader.HasMod("ArmorReforge") &&
        (!ModLoader.TryGetMod("EquipmentVanitySwitch", out var evs) || evs.Call("ProvidesArmorReforgingV1") is not true);
    private static ReforgeSettings Config => ModContent.GetInstance<ReforgeSettings>();
    internal static bool Enabled => Config?.ArmorEnabled == true;
    internal static bool Modded => Config?.ArmorModdedPrefixes == true;
    internal static bool Classic => Config?.ArmorLegacyPricing == true;
    internal static int Cost => Math.Clamp(Config?.ArmorBaseCost ?? 100, 0, 300);

    internal static bool IsPiece(Item item) =>
        (item.headSlot >= 0 || item.bodySlot >= 0 || item.legSlot >= 0) &&
        (!item.accessory || EquipmentPrefixBridge.InView(item));

    internal static bool Eligible(Item item) =>
        item != null && !item.IsAir && IsPiece(item) &&
        (uint)item.type < ItemID.Sets.CanGetPrefixes.Length && ItemID.Sets.CanGetPrefixes[item.type];

    // Use the provider's current permission for the extra EVS slots and
    // Zenith's custom rolls. No hard dependency on a particular release.
    internal static Func<(bool Enabled, bool Modded, int Cost, bool Classic)> External;
    internal static (bool Enabled, bool Modded, int Cost, bool Classic) Rules =>
        External?.Invoke() ?? (Enabled, Modded, Cost, Classic);

    internal static void Grant(Player player, Item item)
    {
        if (item.prefix == 0 || item.prefix >= PrefixLoader.PrefixCount ||
            item.prefix >= PrefixID.Count && !Rules.Modded) return;
        // GrantPrefixBenefits dispatches the accessory modifier itself.
        // Armor already gets its own UpdateEquip pass. Never replay it.
        player.GrantPrefixBenefits(item);
    }
}

public sealed class ArmorRules : ModSystem
{
    public override void PostSetupContent()
    {
        if (ModLoader.TryGetMod("ArmorReforge", out var other)) {
            var config = other.GetConfig("ArmorReforgeConfig");
            var getter = config?.GetType().GetProperty("AllowModdedPrefixes")?.GetMethod;
            if (getter?.ReturnType == typeof(bool) && !getter.IsStatic && getter.GetParameters().Length == 0) {
                var permission = getter.CreateDelegate<Func<bool>>(config);
                ArmorSlots.External = () => (true, permission(), 100, false);
            } else ArmorSlots.External = () => (true, true, 100, false);
        } else if (ModLoader.TryGetMod("EquipmentVanitySwitch", out var evs) &&
            evs.Call("ProvidesArmorReforgingV1") is true)
            ArmorSlots.External = evs.Call("GetArmorReforgeRulesV1") as Func<(bool, bool, int, bool)>;
    }

    public override void Unload() => ArmorSlots.External = null;
}

public sealed class ArmorReforging : GlobalItem
{
    public override bool IsLoadingEnabled(Mod mod) => ArmorSlots.Provider;

    public override void SetDefaults(Item item)
    {
        if (item.maxStack > 1 && ArmorSlots.Eligible(item)) item.AllowReforgeForStackableItem = true;
    }

    public override bool? PrefixChance(Item item, int pre, UnifiedRandom rand)
    {
        if (pre != -1 || !ArmorSlots.Eligible(item) || !ArmorSlots.Enabled) return null;
        // Ordinary accessory modifiers only. Zenith's custom category stays
        // exclusive to paid reforges and explicit editor requests.
        return item.maxStack == 1 && rand.NextBool(2);
    }

    public override bool AllowPrefix(Item item, int pre)
    {
        if (pre < PrefixID.Count || !ArmorSlots.Eligible(item) || EquipmentPrefixBridge.Explicit(item)) return true;
        return ArmorSlots.Modded && PrefixLoader.GetPrefix(pre) is { } prefix && prefix.RollChance(item) > 0;
    }

    public override bool CanReforge(Item item) => !ArmorSlots.Eligible(item) || ArmorSlots.Enabled;

    public override bool ReforgePrice(Item item, ref int reforgePrice, ref bool canApplyDiscount)
    {
        if (ArmorSlots.Eligible(item) && ArmorSlots.Enabled)
            reforgePrice = EquipmentPrices.Quote(item, armor: true);
        return true;
    }
}

public sealed class ArmorPrefixPlayer : ModPlayer
{
    public override bool IsLoadingEnabled(Mod mod) => ArmorSlots.Provider;

    public override void UpdateEquips()
    {
        // Only real functional slots. The vanity, pocket and column code
        // already owns its own eligibility, exclusion and duplicate checks.
        for (int i = 0; i < 3; i++) {
            var piece = Player.armor[i];
            if (piece == null || piece.prefix == 0 || !ArmorSlots.Eligible(piece) ||
                (i == 0 ? piece.headSlot : i == 1 ? piece.bodySlot : piece.legSlot) < 0 ||
                piece.expertOnly && !Main.expertMode || piece.masterOnly && !Main.masterMode) continue;
            ArmorSlots.Grant(Player, piece);
        }
    }
}
