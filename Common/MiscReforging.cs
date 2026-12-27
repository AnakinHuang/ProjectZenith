using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.Utilities;

namespace ProjectZenith.Common;

// Shared by the two standalone builds. Elect one provider before adding any
// hooks. A server setting must never cause a second provider to take over.
internal static class MiscSlots
{
    internal static bool Provider => !ModLoader.HasMod("EquipmentReforge") &&
        (!ModLoader.TryGetMod("EquipmentVanitySwitch", out var evs) || evs.Call("ProvidesMiscReforgingV1") is not true);
    private static ReforgeSettings Config => ModContent.GetInstance<ReforgeSettings>();
    internal static bool Enabled => Config?.MiscEnabled == true;
    internal static bool Modded => Config?.MiscModdedPrefixes == true;
    internal static bool Classic => Config?.MiscLegacyPricing == true;
    internal static int Cost => Math.Clamp(Config?.MiscCost ?? 100, 0, 300);

    // Indices in Player.miscEquips. Hidden vanity pets keep their equipment
    // slot. Check the slot type rather than checking for an active summon.
    internal static int Slot(Item item)
    {
        if (item == null || item.type <= ItemID.None) return -1;
        int buff = item.buffType;
        if (buff > 0) {
            if (buff < Main.lightPet.Length && Main.lightPet[buff]) return 1;
            if (buff < Main.vanityPet.Length && Main.vanityPet[buff]) return 0;
        }
        if ((uint)item.mountType < MountID.Sets.Cart.Length)
            return MountID.Sets.Cart[item.mountType] ? 2 : 3;
        return item.shoot > 0 && item.shoot < Main.projHook.Length && Main.projHook[item.shoot] ? 4 : -1;
    }

    internal static bool Eligible(Item item) =>
        !item.IsAir && !item.vanity && item.ammo == 0 && Slot(item) >= 0 && !ArmorSlots.IsPiece(item) &&
        (uint)item.type < ItemID.Sets.CanGetPrefixes.Length && ItemID.Sets.CanGetPrefixes[item.type];
}

// One set of detours per active provider, regardless of which families it owns.
// The temporary view is scoped to a single item and never changes equip slots.
public sealed class EquipmentPrefixBridge : ModSystem
{
    private static bool armor, misc;
    [ThreadStatic] private static Item assigning, view;
    internal static bool InView(Item item) => ReferenceEquals(view, item);
    internal static bool Explicit(Item item) => ReferenceEquals(assigning, item);

    public override bool IsLoadingEnabled(Mod mod) => MiscSlots.Provider || ArmorSlots.Provider;

    public override void Load()
    {
        armor = ArmorSlots.Provider;
        misc = MiscSlots.Provider;
        On_Item.IsAPrefixableAccessory += Qualifies;
        On_Item.GetPrefixCategories += Categories;
        On_Item.Prefix += Prefix;
        On_Item.CanRollPrefix += CanRoll;
    }

    public override void Unload()
    {
        On_Item.IsAPrefixableAccessory -= Qualifies;
        On_Item.GetPrefixCategories -= Categories;
        On_Item.Prefix -= Prefix;
        On_Item.CanRollPrefix -= CanRoll;
        assigning = view = null;
        armor = misc = false;
        EquipmentPrices.Reset();
        MiscPrefixCompat.Clear();
    }

    private static bool Handles(Item item, bool explicitId = false) =>
        armor && ArmorSlots.Eligible(item) && (explicitId || ArmorSlots.Enabled) ||
        misc && MiscSlots.Eligible(item) && (explicitId || MiscSlots.Enabled);

    private static bool Qualifies(On_Item.orig_IsAPrefixableAccessory orig, Item item) =>
        orig(item) || Handles(item);

    // tML caches categories per type. Never mutate its list when settings
    // change while the Goblin or an automatic menu is open.
    private static List<PrefixCategory> Categories(On_Item.orig_GetPrefixCategories orig, Item item)
    {
        var list = orig(item);
        if (list.Contains(PrefixCategory.Accessory) || !Handles(item, InView(item))) return list;
        return new List<PrefixCategory>(list) { PrefixCategory.Accessory };
    }

    private static bool CanRoll(On_Item.orig_CanRollPrefix orig, Item item, int id)
    {
        if (item.accessory || !Handles(item)) return orig(item, id);
        using var scope = new AccessoryView(item, Explicit(item));
        return orig(item, id);
    }

    private static bool Prefix(On_Item.orig_Prefix orig, Item item, int id)
    {
        if (!Handles(item, id > 0)) return orig(item, id);
        using var scope = new AccessoryView(item, id > 0);
        return orig(item, id);
    }

    private readonly struct AccessoryView : IDisposable
    {
        private readonly Item item, previousView, previousId;
        private readonly bool original;
        private readonly int type;
        internal AccessoryView(Item item, bool explicitId)
        {
            this.item = item;
            type = item.type;
            original = item.accessory;
            previousView = view;
            previousId = assigning;
            view = item;
            assigning = explicitId ? item : null;
            item.accessory = true;
        }

        public void Dispose()
        {
            if (item.type == type) item.accessory = original;
            view = previousView;
            assigning = previousId;
        }
    }
}

public sealed class MiscReforging : GlobalItem
{
    public override bool IsLoadingEnabled(Mod mod) => MiscSlots.Provider;

    public override void SetDefaults(Item item)
    {
        if (item.maxStack > 1 && MiscSlots.Eligible(item)) item.AllowReforgeForStackableItem = true;
    }

    public override bool? PrefixChance(Item item, int pre, UnifiedRandom rand)
    {
        if (pre != -1 || !MiscSlots.Eligible(item) || !MiscSlots.Enabled) return null;
        return item.maxStack == 1 && rand.NextBool(3);
    }

    public override bool AllowPrefix(Item item, int pre)
    {
        if (pre < PrefixID.Count || !MiscSlots.Eligible(item) || EquipmentPrefixBridge.Explicit(item)) return true;
        return MiscSlots.Modded && PrefixLoader.GetPrefix(pre) is { } prefix && prefix.RollChance(item) > 0;
    }

    public override bool CanReforge(Item item) => !MiscSlots.Eligible(item) || MiscSlots.Enabled;

    public override bool ReforgePrice(Item item, ref int reforgePrice, ref bool canApplyDiscount)
    {
        if (MiscSlots.Eligible(item) && MiscSlots.Enabled) reforgePrice = EquipmentPrices.Quote(item);
        return true;
    }

    // Normal saves use tML's own prefix fields. Do not persist a second ID.
    public override void SaveData(Item item, TagCompound tag) { }

    public override void LoadData(Item item, TagCompound tag)
    {
        // Only the old, vanilla-ID equipment save format needs migration.
        if (item.prefix != 0 || !MiscSlots.Eligible(item) || !tag.ContainsKey("prefix_EquipmentReforge")) return;
        int old = tag.GetInt("prefix_EquipmentReforge");
        if (old > 0 && old < PrefixID.Count) item.Prefix(old);
    }
}

public sealed class MiscPrefixPlayer : ModPlayer
{
    public override bool IsLoadingEnabled(Mod mod) => MiscSlots.Provider;

    public override void UpdateEquips()
    {
        var items = Player.miscEquips;
        for (int slot = 0; slot < Math.Min(items.Length, 5); slot++) {
            var item = items[slot];
            if (item == null || item.IsAir || item.prefix <= 0 || MiscSlots.Slot(item) != slot ||
                item.expertOnly && !Main.expertMode || item.masterOnly && !Main.masterMode) continue;
            var prefix = item.prefix >= PrefixID.Count ? PrefixLoader.GetPrefix(item.prefix) : null;
            if (item.prefix >= PrefixID.Count && (!MiscSlots.Modded || prefix == null)) continue;
            Player.GrantPrefixBenefits(item);
            if (prefix != null) MiscPrefixCompat.Apply(prefix, item, Player);
        }
    }
}

// Some older accessory modifiers keep their bonus on a GlobalItem instead
// of implementing ApplyAccessoryEffects. Resolve only the modifier's own
// data, once per prefix. Never replay the entire armor or accessory pass.
internal static class MiscPrefixCompat
{
    private static readonly Dictionary<int, Action<Item, Player>> callbacks = new();
    private static readonly Dictionary<int, GlobalItem[]> handlers = new();

    internal static void Clear()
    {
        callbacks.Clear();
        handlers.Clear();
    }

    internal static bool Register(ModPrefix prefix, Action<Item, Player> action)
    {
        if (!MiscSlots.Provider || prefix == null || action == null ||
            !ReferenceEquals(PrefixLoader.GetPrefix(prefix.Type), prefix)) return false;
        callbacks[prefix.Type] = action;
        return true;
    }

    internal static void Apply(ModPrefix prefix, Item item, Player player)
    {
        if (callbacks.TryGetValue(prefix.Type, out var run)) {
            run(item, player);
            return;
        }
        if (!handlers.TryGetValue(prefix.Type, out var types))
            handlers[prefix.Type] = types = FindHandlers(prefix);
        foreach (var model in types)
            if (item.TryGetGlobalItem(model, out var state)) state.UpdateEquip(item, player);
    }

    private static GlobalItem[] FindHandlers(ModPrefix prefix)
    {
        var type = prefix.GetType();
        var none = Array.Empty<GlobalItem>();
        if (type.GetMethod(nameof(ModPrefix.ApplyAccessoryEffects), new[] { typeof(Player) })?.DeclaringType !=
            typeof(ModPrefix)) return none;
        var apply = type.GetMethod(nameof(ModPrefix.Apply), new[] { typeof(Item) });
        if (apply == null || apply.DeclaringType == typeof(ModPrefix)) return none;
        try {
            using var method = new MonoMod.Utils.DynamicMethodDefinition(apply);
            var models = new HashSet<string>();
            foreach (var op in method.Definition.Body.Instructions) {
                if (op.Operand is not Mono.Cecil.GenericInstanceMethod call ||
                    call.DeclaringType.FullName != typeof(Item).FullName ||
                    call.Name is not (nameof(Item.GetGlobalItem) or nameof(Item.TryGetGlobalItem)) ||
                    call.GenericArguments.Count != 1) continue;
                models.Add(call.GenericArguments[0].FullName.Replace('/', '+'));
            }
            if (models.Count == 0) return none;
            var result = new List<GlobalItem>();
            foreach (var model in prefix.Mod.GetContent<GlobalItem>()) {
                var handler = model.GetType();
                if (models.Contains(handler.FullName) && handler.GetMethod(nameof(GlobalItem.UpdateEquip),
                    new[] { typeof(Item), typeof(Player) })?.DeclaringType != typeof(GlobalItem))
                    result.Add(model);
            }
            return result.ToArray();
        } catch (Exception e) {
            prefix.Mod.Logger.Debug($"Skipping optional misc. prefix handler for {prefix.Name}: {e.GetType().Name}");
            return none;
        }
    }
}

// Copper before normal discounts. Material and peer values are cached for
// one content load. Each family has independent prices and multipliers.
internal static class EquipmentPrices
{
    private static readonly Dictionary<int, long> materials = new();
    private static Dictionary<(int Slot, int Rarity), int> reference;

    internal static void Reset()
    {
        materials.Clear();
        reference = null;
    }

    private static long Materials(int type)
    {
        if (materials.TryGetValue(type, out long price)) return price;
        for (int i = 0; i < Recipe.numRecipes; i++) {
            Recipe recipe = Main.recipe[i];
            if (recipe.Disabled || recipe.createItem.type != type) continue;
            long total = 0;
            foreach (Item ingredient in recipe.requiredItem)
                total = Math.Min(int.MaxValue, total + (long)Math.Max(0, ingredient.value) * ingredient.stack);
            return materials[type] = total / Math.Max(1, recipe.createItem.stack);
        }
        return materials[type] = -1;
    }

    private static int ArmorGroup(Item item) => item.vanity ? 6 : 5;
    private static int Similar(Item item, bool armor)
    {
        if (reference == null) {
            var groups = new Dictionary<(int, int), List<int>>();
            void Add(int slot, int rarity, int value)
            {
                var key = (slot, rarity);
                if (!groups.TryGetValue(key, out var values)) groups[key] = values = new();
                values.Add(value);
            }
            foreach (var sample in ContentSamples.ItemsByType.Values) {
                if (sample.IsAir || sample.value < 100) continue;
                int slot = ArmorSlots.IsPiece(sample) ? ArmorGroup(sample) : MiscSlots.Slot(sample);
                if (slot >= 0) Add(slot, sample.OriginalRarity, sample.value);
                else if (sample.accessory && !sample.vanity) {
                    Add(-1, sample.OriginalRarity, sample.value);
                    Add(-2, 0, sample.value);
                }
            }
            reference = new();
            foreach (var (key, list) in groups) {
                list.Sort();
                reference[key] = list[list.Count / 2];
            }
        }
        int rarity = item.OriginalRarity;
        return reference.TryGetValue((armor ? ArmorGroup(item) : MiscSlots.Slot(item), rarity), out int value) ||
            reference.TryGetValue((-1, rarity), out value) || reference.TryGetValue((-2, 0), out value)
            ? value : armor ? 20000 : 125500;
    }

    internal static int Quote(Item item, bool armor = false)
    {
        long value = Math.Max(0, item.value);
        long recipe = Materials(item.type);
        long price = recipe < 0 ? value :
            (value + Math.Min(int.MaxValue, recipe * Math.Max(0L, 10L + item.rare) / 30)) / 2;
        if (armor ? ArmorSlots.Classic : MiscSlots.Classic) {
            if (price < 2)
                price = (long)Math.Min(int.MaxValue, (armor ? 1250d * Math.Max(0, item.defense) :
                    9500d * Math.Max(0, item.OriginalRarity)) * Math.Abs(2L + item.rare));
            if (price < 2) price = armor ? 20000 : 125500;
        } else {
            price = Math.Max(value, price);
            if (price < 100) price = Math.Max(price, Similar(item, armor));
        }
        if (!armor && item.mountType >= 0) price += 15500;
        int percent = armor ? ArmorSlots.Cost : MiscSlots.Cost;
        return (int)Math.Clamp((double)price * Math.Max(1, item.stack) * percent / 100d, 0, int.MaxValue / 2);
    }
}
