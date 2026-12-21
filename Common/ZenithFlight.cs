using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;
using ProjectZenith.Items;

namespace ProjectZenith.Common;

public static class ZenithFlight
{
    public const float HoverSpeed = 20f, HoverAcceleration = 20f;

    // Wing time is assigned while equipping accessories, before the set
    // callback. Check the three functional slots on that very tick.
    public static bool Boosted(Player p) =>
        p.GetModPlayer<ZenithPlayer>().Full ||
        (p.armor[0]?.type == ModContent.ItemType<ZenithHelm>() &&
         p.armor[1]?.type == ModContent.ItemType<ZenithPlate>() &&
         p.armor[2]?.type == ModContent.ItemType<ZenithGreaves>());

    // An extra slot can select a different pair to supply flight time.
    // Require a consistent active pair and a functional Zenith grant this
    // frame. Never infer either of them from the visible wings or inventory.
    internal static bool Available(Player p)
    {
        var active = p.equippedWings;
        if (active == null || active.IsAir || active.wingSlot <= 0 || p.wingsLogic != active.wingSlot ||
            p.dead || p.mount.Active || p.merman || p.CCed || p.pulley || p.grapCount != 0)
            return false;
        return active.ModItem is ZenithWings ||
            (p.TryGetModPlayer<ZenithPlayer>(out var state) && state.FlightPair?.FlightEnabled == true);
    }

    public static bool Flying(Player player) => player.controlJump && player.wingTime > 0 && Available(player);
    public static bool Hover(Player player) => player.TryingToHoverDown && Flying(player);

    // Both entry points run inside native wing movement. A reserve wing keeps
    // its ordinary handling unless the wearer requests a Zenith maneuver.
    internal static bool Maneuver(Player p, bool primary, ref float fall, ref float rise,
        ref float canAscend, ref float maximum, ref float thrust)
    {
        if ((!p.TryingToHoverDown && !p.TryingToHoverUp) || !Flying(p)) return false;
        if (p.TryingToHoverDown) {
            fall = rise = thrust = 0;
            canAscend = 1f;
            maximum = 4.5f;
            if (primary) HoverTime(p);
            return true;
        }
        if (!Boosted(p)) return false;
        fall = 2.05f;
        rise = .42f;
        canAscend = 1.25f;
        maximum = 5f;
        thrust = .86f;
        return true;
    }

    public static void Level(Player player)
    {
        if (!Hover(player)) return;
        // A wing with zero vertical velocity is treated as grounded.
        // Approach the current level in either gravity direction.
        float v = player.velocity.Y * player.gravDir * .70f;
        player.velocity.Y = (v > -2f && v < 1f ? .00001f : v) * player.gravDir;
    }

    // This runs only during the active wing movement hook. Vanilla spends
    // one tick immediately afterwards. Stationary hover costs half a tick.
    private static void HoverTime(Player p)
    {
        if (p.controlLeft || p.controlRight || p.empressBrooch || p.wingTimeMax <= 0) return;
        if (p.wingTime > 0 && p.wingTime <= p.wingTimeMax) p.wingTime += .5f;
    }
}

// tML only dispatches ModItem.VerticalWingSpeeds to the selected pair.
// This hook supplies the maneuver for a different primary without swapping
// items, altering reserves, reapplying equipment, or modifying controls.
public sealed class SharedWingManeuvers : GlobalItem
{
    public override void VerticalWingSpeeds(Item item, Player player, ref float ascentWhenFalling,
        ref float ascentWhenRising, ref float maxCanAscendMultiplier, ref float maxAscentMultiplier, ref float constantAscend)
    {
        if (item.ModItem is ZenithWings || item != player.equippedWings) return;
        ZenithFlight.Maneuver(player, false, ref ascentWhenFalling, ref ascentWhenRising,
            ref maxCanAscendMultiplier, ref maxAscentMultiplier, ref constantAscend);
    }
}

internal static class ModePip
{
    internal static void Draw(SpriteBatch spriteBatch, Vector2 position, bool enabled)
    {
        float s = Main.inventoryScale;
        var center = (position + new Vector2(16f) * s).Floor();
        var pixel = TextureAssets.MagicPixel.Value;
        Color border = new(14, 12, 30);
        Color dark = enabled ? new Color(14, 105, 70) : new Color(59, 54, 78);
        Color light = enabled ? new Color(77, 253, 125) : new Color(144, 137, 164);
        void Bar(int x, int y, int w, int h, Color tint)
        {
            int l = (int)(center.X + MathF.Round(x*s)), t = (int)(center.Y + MathF.Round(y*s));
            int r = (int)(center.X + MathF.Round((x+w)*s)), b = (int)(center.Y + MathF.Round((y+h)*s));
            spriteBatch.Draw(pixel, new Rectangle(l, t, Math.Max(r-l, 1), Math.Max(b-t, 1)), tint);
        }
        Bar(-4,-2,8,4,border); Bar(-2,-4,4,8,border); Bar(-3,-3,6,6,border);
        Bar(-3,-1,6,3,dark); Bar(-2,-2,4,5,dark);
        if (enabled) {
            Bar(-2,-2,4,3,light);
            Bar(-2,-2,2,1,new Color(221,255,218));
        } else Bar(-2,-1,4,1,light);
    }
}
