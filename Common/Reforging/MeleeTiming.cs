using System;
using System.Collections.Generic;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

// A multiplier cannot see the second rounding step or independent potion
// multipliers. Let tML finish both calculations first, once per call.
public sealed class MeleeTiming : ModSystem
{
    private static readonly HashSet<int> heldSwings = new();

    public override void Load()
    {
        IL_Player.ApplyItemAnimation_Item_float_Nullable1 += GuardAnimation;
        IL_Player.ApplyItemTime += GuardUse;
    }

    // Patch the player clock at the two actual writes. CombinedHooks helpers
    // can be inlined, and unrelated timing queries must stay side-effect free.
    private bool animationReady, useReady;
    private void GuardAnimation(ILContext il) =>
        animationReady = Patch(il, nameof(CombinedHooks.TotalAnimationTime));
    private void GuardUse(ILContext il) =>
        useReady = Patch(il, nameof(CombinedHooks.TotalUseTime));

    private bool Patch(ILContext il, string method)
    {
        var cursor = new ILCursor(il);
        if (!cursor.TryGotoNext(MoveType.After, i => i.MatchCall(typeof(CombinedHooks), method)))
        {
            Mod.Logger.Warn($"Melee timing unavailable. Missing {method} in {il.Method.Name}.");
            return false;
        }
        cursor.Emit(OpCodes.Ldarg_0);
        cursor.Emit(OpCodes.Ldarg_1);
        cursor.EmitDelegate<Func<int, Player, Item, int>>(
            method == nameof(CombinedHooks.TotalAnimationTime) ? LimitAnimation : LimitUse);
        return true;
    }

    private int LimitUse(int ticks, Player player, Item item) =>
        !animationReady || !useReady || ticks >= 30 || item == null
            ? ticks : Math.Max(ticks, Minimum(player, item, ticks));

    private int LimitAnimation(int ticks, Player player, Item item)
    {
        if (!animationReady || !useReady || item == null) return ticks;
        int floor = ticks > 30 ? 0 : Minimum(player, item, ticks);
        // Remember the decision made *before* rounding up this particular swing.
        // A swing naturally at the minimum can look like a repaired short one.
        if (player.TryGetModPlayer<ReforgePlayer>(out var state))
            state.GuardedBlade = floor > 0 && IsHeldSwing(item.shoot) ? item : null;
        return Math.Max(ticks, floor);
    }

    internal static int Minimum(Player player, Item item, int ticks)
    {
        int floor = Minimum(item);
        if (floor <= 0 || ticks > floor || player == null) return 0;
        if (ZenithPrefix.Settings.GlobalMeleeTiming) return floor;
        if (!ReferenceEquals(player.HeldItem, item) ||
            !player.TryGetModPlayer<ZenithPlayer>(out var gear) ||
            !player.TryGetModPlayer<ReforgePlayer>(out var prefixes) ||
            !prefixes.HasSpeedBonus(item, gear)) return 0;

        // +300% on the held weapon means strictly over 4x. A separate animation
        // multiplier may already have cut the swing short at a lower panel speed.
        // Only a held blade's lifetime needs a decision at exactly the floor.
        return ticks < floor || player.GetWeaponAttackSpeed(item) > 4f ? floor : 0;
    }

    public override void PostSetupContent()
    {
        heldSwings.Clear();
        foreach (var projectile in ModContent.GetContent<ModProjectile>())
        {
            for (Type t = projectile.GetType(); t != null && t != typeof(ModProjectile); t = t.BaseType)
            {
                if (t.FullName != "CalamityMod.Projectiles.BaseProjectiles.BaseCustomUseStyleProjectile") continue;
                heldSwings.Add(projectile.Type);
                break;
            }
        }
    }

    public override void Unload()
    {
        IL_Player.ApplyItemAnimation_Item_float_Nullable1 -= GuardAnimation;
        IL_Player.ApplyItemTime -= GuardUse;
        animationReady = useReady = false;
        heldSwings.Clear();
    }

    internal static int Minimum(Item item)
    {
        // tML restores a one-tick offset on many vanilla swords (20/21).
        // Actual repeat-use attacks must keep their own shot cadence.
        if (item.damage <= 0 || item.useAnimation <= 0 || item.useTime <= 0 ||
            (item.useTime != item.useAnimation &&
                !(item.useTime == item.useAnimation - 1 && item.useAnimation > 2 && item.shoot == ProjectileID.None)) ||
            item.pick > 0 || item.axe > 0 || item.hammer > 0 || item.fishingPole > 0 ||
            item.ammo != 0 || item.consumable || item.createTile >= 0 || item.createWall >= 0) return 0;
        var config = ModContent.GetInstance<ReforgeSettings>();
        if (config?.ProtectMeleeTiming != true) return 0;
        if (WeaponPath.IsWhip(item.shoot))
            return config.ProtectWeaponPaths ? config.WhipTicks : 0;
        if (!item.CountsAsClass(DamageClass.Melee)) return 0;
        if (heldSwings.Contains(item.shoot)) return config.HoldoutTicks;
        if (item.shoot > 0 && ContentSamples.ProjectilesByType.TryGetValue(item.shoot, out var shot) &&
            shot.aiStyle == 19) return config.ProtectWeaponPaths ? config.SpearTicks : 0;
        return item.useStyle == ItemUseStyleID.Swing && !item.noMelee && !item.noUseGraphic
            ? config.SwingTicks : 0;
    }

    internal static bool IsHeldSwing(int type) => heldSwings.Contains(type);
}

// The held blade also has its own lifetime derived from raw melee speed.
// Bridge a short lifetime only while this exact swing is still in progress.
public sealed class HeldSwingLifetime : GlobalProjectile
{
    public override bool AppliesToEntity(Projectile entity, bool lateInstantiation) =>
        entity.ModProjectile?.Mod.Name == "CalamityMod";

    public override void PostAI(Projectile projectile)
    {
        if (projectile.timeLeft > 1 || !projectile.active || !MeleeTiming.IsHeldSwing(projectile.type) ||
            (uint)projectile.owner >= Main.maxPlayers) return;
        Player owner = Main.player[projectile.owner];
        if (!owner.active || owner.dead || owner.heldProj != projectile.whoAmI || owner.itemAnimation <= 0 ||
            owner.HeldItem.shoot != projectile.type ||
            !owner.TryGetModPlayer<ReforgePlayer>(out var state) ||
            !ReferenceEquals(state.GuardedBlade, owner.HeldItem) ||
            owner.itemAnimationMax != MeleeTiming.Minimum(owner.HeldItem)) return;
        projectile.timeLeft = 2;
    }
}
