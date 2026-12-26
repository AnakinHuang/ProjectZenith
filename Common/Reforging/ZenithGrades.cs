using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using static Terraria.ModLoader.ModContent;

namespace ProjectZenith.Common;

public sealed class ZenithAureate : ModRarity
{
    public override Color RarityColor => ZenithGrades.Ink(false);
}

public sealed class ZenithUnbound : ModRarity
{
    public override Color RarityColor => ZenithGrades.Ink(true);
}

// Menacing may give one tier rather than two, depending on the loaded
// modifiers. Measure on disposable, low-rarity items only once per load.
internal sealed class RarityReference : ModSystem
{
    internal static int Accessory { get; private set; } = 2;
    internal static int Weapon { get; private set; } = 2;

    public override void PostAddRecipes()
    {
        Accessory = Measure(ItemID.HermesBoots, PrefixID.Menacing);
        Weapon = Measure(ItemID.CopperBroadsword, PrefixID.Legendary);
    }

    private static int Measure(int type, int id)
    {
        var sample = new Item(type);
        int start = sample.rare;
        if (start < ItemRarityID.White || start > ItemRarityID.Purple - 2 ||
            !sample.Prefix(id) || sample.prefix != id || sample.rare > ItemRarityID.Purple) return 2;
        return Math.Clamp(sample.rare - start, 0, 2);
    }
}

public sealed class ZenithGrades : GlobalItem
{
    internal static int Zenith => RarityType<ZenithAureate>();
    internal static int Ascendant => RarityType<ZenithUnbound>();
    internal static bool IsZenith(int rarity) => rarity == Zenith || rarity == Ascendant;

    // Vanilla's best ordinary prefix can add two tiers. Modded rarity IDs
    // are registration slots, not an ordered scale. Never add to them.
    internal static int ForPrefix(int original, ZenithPrefix prefix, RarityPolicy policy)
    {
        if (policy == RarityPolicy.Original) return original;
        bool path = prefix is ArmorPrefix and not UnboundArmor;
        if (policy == RarityPolicy.Zenith && !path) return Zenith;
        if (original < ItemRarityID.Gray || original >= ItemRarityID.Purple) return Zenith;
        int extra = prefix switch {
            UnboundAccessory => RarityReference.Accessory + 1,
            WeaponPrefix => RarityReference.Weapon + 1,
            UnboundArmor => 2,
            _ => 1
        };
        int desired = original + extra;
        return desired > ItemRarityID.Purple ? Zenith : desired;
    }

    private static readonly Color Teal = new(131, 229, 229), Gold = new(227, 201, 137);
    // The lighter facet of the vanilla blade remains readable on dark panels.
    private static readonly Color Violet = new(178, 165, 226);
    private static readonly Color[] Spectrum = [
        Teal, Gold, new(255, 158, 82), new(97, 237, 186), new(246, 145, 231),
        new(125, 187, 255), new(255, 112, 148)
    ];

    private static bool Animated => !Main.dedServ && GetInstance<VortexDisplay>()?.RarityShimmer == true;
    private static int Frame => Animated ? (int)(Main.GlobalTimeWrappedHourly * 30f) % 360 : -1;
    internal static Color Ink(bool special) => Shade(special, Frame, 0f);

    // One continuous sweep, sampled along the run of visible glyphs. No
    // game RNG, combat state or saved strings participate in the animation.
    internal static Color Shade(bool special, int frame, float x)
    {
        if (frame < 0) return Color.Lerp(special ? Violet : Teal, Gold, x);
        float t = frame / 360f;
        Color color;
        if (special) {
            float phase = t * Spectrum.Length + (1f - x) * .85f;
            int k = (int)phase;
            float mix = MathHelper.SmoothStep(0f, 1f, phase - k);
            color = Color.Lerp(Spectrum[k % Spectrum.Length], Spectrum[(k + 1) % Spectrum.Length], mix);
        }
        else {
            float blend = .5f + .5f * MathF.Sin(MathHelper.TwoPi * (t * 2f - x * .42f));
            color = Color.Lerp(Teal, Gold, blend);
        }
        float glow = Math.Max(0f, MathF.Cos(MathHelper.TwoPi * (t * 3f - x * .52f)));
        return Color.Lerp(color, Color.White, .42f * glow * glow * glow * glow);
    }

    // Separate caches for the item title and the short tier label. Color only
    // the drawing copy. Leave existing chat tags and the item's name intact.
    private sealed class Run
    {
        private string plain, rich;
        private int frame;
        private bool special;
        private int[] starts;

        internal string Paint(string text, bool bright, int step)
        {
            if (string.IsNullOrEmpty(text) || text.Length > 120 || text.Contains('[') || text.Contains(']')) return text;
            if (plain != text) {
                plain = text;
                starts = StringInfo.ParseCombiningCharacters(text);
            }
            else if (special == bright && frame == step) return rich;
            special = bright;
            frame = step;
            // Lead into the mastery epithet with the same linear blend as
            // the Zenith tier. Count visible graphemes, not UTF-16 units.
            const int ramp = 4;
            int accent = text.Length, fadeFrom = text.Length, steps = 0;
            if (bright && step < 0) {
                string epithet = GearText.Text("BladeMastery");
                if (text.EndsWith(epithet, StringComparison.Ordinal)) {
                    accent -= epithet.Length;
                    for (int i = starts.Length - 1; i >= 0 && steps < ramp; i--) {
                        int pos = starts[i];
                        if (pos >= accent || char.IsWhiteSpace(text[pos])) continue;
                        fadeFrom = pos;
                        steps++;
                    }
                }
            }
            var result = new StringBuilder(text.Length + starts.Length * 11);
            for (int i = 0; i < starts.Length; i++) {
                int start = starts[i], end = i + 1 == starts.Length ? text.Length : starts[i + 1];
                if (char.IsWhiteSpace(text[start])) {
                    result.Append(text, start, end - start);
                    continue;
                }
                float x = i / (float)Math.Max(1, starts.Length - 1);
                // Static ranks fade across the entire label. The mastery title
                // keeps its violet stem and only fades just before the epithet.
                Color ink = accent < text.Length ? Violet : Shade(bright, step, x);
                if (start >= accent) ink = Gold;
                else if (start >= fadeFrom) {
                    ink = Color.Lerp(Violet, Gold, 1f - steps / (float)ramp);
                    steps--;
                }
                result.Append("[c/").Append(ink.Hex3()).Append(':')
                    .Append(text, start, end - start).Append(']');
            }
            return rich = result.ToString();
        }
    }

    private static readonly Run title = new(), rank = new();

    internal static string Title(string text, int tier) =>
        IsZenith(tier) ? title.Paint(text, tier == Ascendant, Frame) : text;

    // The tooltip is normally a clone, stripped of the temporary held rank.
    // Only the owner's selected instance may borrow that rank for display.
    private static int Visible(Item item)
    {
        if (!Main.dedServ && !Main.gameMenu && ReferenceEquals(item, Main.HoverItem) &&
            Main.LocalPlayer.TryGetModPlayer<ZenithPlayer>(out var player) && player.Released(item))
            return Main.LocalPlayer.HeldItem.rare;
        return item.rare;
    }

    private static bool IsGear(Item item) =>
        item.accessory || item.headSlot >= 0 || item.bodySlot >= 0 || item.legSlot >= 0 ||
        item.mountType >= 0 || item.pick > 0 || item.axe > 0 || item.hammer > 0 || item.fishingPole > 0 ||
        (item.damage > 0 && item.ammo == 0) ||
        (item.shoot > ProjectileID.None && ContentSamples.ProjectilesByType.TryGetValue(item.shoot, out var shot) &&
         shot.aiStyle == ProjAIStyleID.Hook) ||
        (item.buffType > 0 && item.buffType < Main.vanityPet.Length &&
         (Main.vanityPet[item.buffType] || Main.lightPet[item.buffType]));

    private const string Ranks = "Mods.ProjectZenith.Reforging.Ranks.";
    private static readonly string[] vanillaRanks = {
        "White", "Blue", "Green", "Orange", "LightRed", "Pink",
        "LightPurple", "Lime", "Yellow", "Cyan", "Red", "Purple"
    };

    // Rarity is the current item.rare, after prefixes and mod adjustments.
    // Never instantiate another item or change a prefix to measure it here.
    private static bool TryRank(int tier, out string name, out Color color)
    {
        name = null;
        color = Color.White;
        string key = tier switch {
            ItemRarityID.Gray => "Gray",
            ItemRarityID.Expert => "Expert",
            ItemRarityID.Master => "Master",
            ItemRarityID.Quest => "Quest",
            _ => (uint)tier < vanillaRanks.Length ? vanillaRanks[tier] : null
        };
        if (key != null)
        {
            name = Language.GetTextValue(Ranks + key);
            if (tier == ItemRarityID.Gray || (uint)tier < vanillaRanks.Length)
                name = Language.GetTextValue(Ranks + "Numbered", tier, name);
            color = tier switch {
                ItemRarityID.White => Color.White,
                ItemRarityID.Expert => Main.DiscoColor,
                ItemRarityID.Master => new Color(255, 135, 30),
                ItemRarityID.Quest => new Color(255, 175, 75),
                _ => Terraria.GameContent.UI.ItemRarity.GetColor(tier)
            };
            return true;
        }
        if (RarityLoader.GetRarity(tier) is not { } rarity) return false;

        // ModRarity has no mandatory display name. Prefer the owner's
        // translation, then use its readable class name, never a load index.
        string path = $"Mods.{rarity.Mod.Name}.Rarities.{rarity.Name}";
        name = Language.Exists(path + ".DisplayName") ? Language.GetTextValue(path + ".DisplayName")
             : Language.Exists(path) ? Language.GetTextValue(path)
             : rarity.Mod.Name == "CalamityMod" && Language.Exists(Ranks + rarity.Name)
                 ? Language.GetTextValue(Ranks + rarity.Name) : ReadableRank(rarity.Name);
        // Calamity extends the ordinary prefix ladder by two colors.
        // Higher unique and special rarities have no universal item level.
        if (rarity.Mod.Name == "CalamityMod" && rarity.Name is "Turquoise" or "PureGreen")
            name = Language.GetTextValue(Ranks + "Numbered", rarity.Name == "Turquoise" ? 12 : 13, name);
        try { color = rarity.RarityColor; }
        catch (Exception) { color = Color.White; } // A foreign palette may require an active world.
        return !string.IsNullOrWhiteSpace(name);
    }

    private static string ReadableRank(string raw)
    {
        string id = raw.EndsWith("Rarity", StringComparison.Ordinal) && raw.Length > 6 ? raw[..^6] : raw;
        var label = new StringBuilder(id.Length + 4);
        for (int i = 0; i < id.Length; i++)
        {
            if (i > 0 && char.IsUpper(id[i]) &&
                (char.IsLower(id[i - 1]) || char.IsDigit(id[i - 1]) ||
                 (i + 1 < id.Length && char.IsUpper(id[i - 1]) && char.IsLower(id[i + 1]))))
                label.Append(' ');
            label.Append(id[i] == '_' ? ' ' : id[i]);
        }
        return label.ToString();
    }

    public override void ModifyTooltips(Item item, List<TooltipLine> lines)
    {
        if (item == null || item.IsAir) return;
        int tier = Visible(item);
        bool special = IsZenith(tier);
        bool show = GetInstance<VortexDisplay>()?.ShowEquipmentRarity == true;
        if (!special && (!show || !IsGear(item))) return;
        int index = lines.FindIndex(l => l.Mod == "Terraria" && l.Name == "ItemName");
        if (index < 0) return;

        bool bright = tier == Ascendant;
        if (special)
        {
            lines[index].Text = Title(lines[index].Text, tier);
            lines[index].OverrideColor = Ink(bright);
        }
        if (!show || lines.Exists(l => l.Name is "ZenithTier" or "Rarity" or "ItemRarity" or "RarityLine" or "RarityTooltip"))
            return;
        string text;
        Color color;
        if (special)
        {
            string title = Language.GetTextValue("Mods.ProjectZenith.Reforging." + (bright ? "Ascendant" : "Zenith"));
            text = rank.Paint(title, bright, Frame);
            color = Ink(bright);
        }
        else if (!TryRank(tier, out text, out color)) return;
        string label = Language.GetTextValue("Mods.ProjectZenith.Reforging.Tier", text);
        lines.Insert(index + 1, new TooltipLine(Mod, "ZenithTier", label) { OverrideColor = color });
    }
}
