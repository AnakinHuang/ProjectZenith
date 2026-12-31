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
        (p.armor[0]?.ModItem is ZenithHelm && p.armor[1]?.ModItem is ZenithPlate &&
         p.armor[2]?.ModItem is ZenithGreaves);

    // CheckDrowning runs AFTER WingMovement. For the worthy inverts Gills:
    // a Neptune/Celestial Shell can set merman in dry air at that point.
    // Keep the native swim veto at takeoff. Only a wet merman cancels an
    // airborne pose or a maneuver already accepted by the wing this frame.
    private static bool FreeToFly(Player p, bool afterDrowning = false) =>
        !p.dead && !p.mount.Active && !p.CCed && !p.pulley && p.grapCount <= 0 &&
        (!p.merman || (afterDrowning && !p.wet));

    // Outside the wing callback there is no selected item argument. Require a
    // consistent pair for this fallback, never infer flight from visible wings.
    internal static bool Available(Player p, bool afterDrowning = false)
    {
        var active = p.equippedWings;
        return active != null && !active.IsAir && active.wingSlot > 0 && p.wingsLogic == active.wingSlot &&
            FreeToFly(p, afterDrowning) && (active.ModItem is ZenithWings ||
                (p.TryGetModPlayer<ZenithPlayer>(out var state) && state.FlightPair?.FlightEnabled == true));
    }

    // A decision accepted in native flight survives a subsequent slot or input
    // change for this update only. A grapple, mount or disabling effect wins.
    internal static bool AcceptedHover(Player p) =>
        p.TryGetModPlayer<ZenithPlayer>(out var state) && state.NativeHover && FreeToFly(p, afterDrowning: true);

    public static bool Flying(Player player) => player.controlJump && player.wingTime > 0 && Available(player);
    public static bool Hover(Player player) => player.GetModPlayer<ZenithPlayer>().WingRank>=4 && player.TryingToHoverDown && Flying(player);

    // Both entry points run inside native wing movement. A reserve wing keeps
    // its ordinary handling unless the wearer requests a Zenith maneuver.
    internal static bool Maneuver(Player p, bool primary, ref float fall, ref float rise,
        ref float canAscend, ref float maximum, ref float thrust)
    {
        // ItemLoader has already selected the wing. Multi-wing mods can change
        // wingsLogic independently of equippedWings during this same update.
        if (!p.controlJump || !(p.wingTime > 0) || !FreeToFly(p) ||
            !p.TryGetModPlayer<ZenithPlayer>(out var state)) return false;
        if(state.WingRank<4) return false;
        if (state.FlightPair?.FlightEnabled != true &&
            !(primary && p.equippedWings?.ModItem is ZenithWings { FlightEnabled: true })) return false;
        bool down = p.TryingToHoverDown || (state.HoverInput && !p.TryingToHoverUp);
        if (down) {
            // Brake now, while the flight controls and the active wing are known.
            // A different wing may already have applied its own hover physics.
            if (primary || fall != 0 || rise != 0 || thrust != 0) Stabilize(p, .80f);
            state.NativeHover = true;
            fall = rise = thrust = 0;
            canAscend = 1f;
            maximum = 4.5f;
            if (primary && state.WingRank>=7) HoverTime(p);
            return true;
        }
        if (state.WingRank<6 || !p.TryingToHoverUp || (state.WingRank==6&&!Boosted(p))) return false;
        fall = 2.05f;
        rise = .42f;
        canAscend = 1.25f;
        maximum = 5f;
        thrust = .86f;
        return true;
    }

    // Both values are reset by Player.Update. Leave movement, inverted
    // gravity, platforms and tile collision to Terraria. Apply this once
    // after equipment effects so other dives do not double the cap again.
    internal static void FastFall(Player p, float incomingFallSpeed)
    {
        if (p.GetModPlayer<ZenithPlayer>().WingRank<6 || !p.controlDown || p.controlUp || p.controlJump || p.velocity.Y == 0f ||
            p.wet || p.tongued || !FreeToFly(p)) return;

        // Accelerate into the dive. Never reduce stronger accessory bonuses
        // or multiply them beyond the wing's own contribution.
        if (p.gravity is > 0f and < 1.6f) p.gravity = Math.Min(p.gravity * 4f, 1.6f);
        float cap = p.maxFallSpeed;
        if (cap is > 0f and < 20f) {
            p.maxFallSpeed = Math.Min(cap * 2f, 20f);
            // Calamity can clamp the player to the old terminal speed before
            // this hook. Restore only momentum lost at that exact limit.
            if (p.velocity.Y * p.gravDir == cap && incomingFallSpeed > cap)
                p.velocity.Y = Math.Min(incomingFallSpeed, p.maxFallSpeed) * p.gravDir;
        }
    }

    public static void Level(Player player)
    {
        // Gravity can be applied between wing movement and position update.
        // Settle the small residual without braking a second time.
        if (AcceptedHover(player)) Stabilize(player, 1f);
        else if (Hover(player)) Stabilize(player, .70f);
    }

    private static void Stabilize(Player player, float damping)
    {
        // A wing with zero vertical velocity is treated as grounded.
        // Approach the current level in either gravity direction.
        float v = player.velocity.Y * player.gravDir * damping;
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
        // Use the same vanilla indicator and inventory scaling as Auric Tesla Cuisses.
        var dot = TextureAssets.Extra[20].Value;
        var cell = dot.Frame(1, 4, 0, enabled ? 1 : 2);
        float size = Main.inventoryScale;
        spriteBatch.Draw(dot, position + new Vector2(16f) * size, cell, Color.White,
            0f, cell.Size() * 0.5f, size, SpriteEffects.None, 0f);
    }
}
