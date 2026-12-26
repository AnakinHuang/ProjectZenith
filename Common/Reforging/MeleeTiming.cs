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
        cursor.Emit(OpCodes.Ldarg_1);
        cursor.EmitDelegate<Func<int, Item, int>>(Limit);
        return true;
    }

    private int Limit(int ticks, Item item) =>
        !animationReady || !useReady || ticks >= 30 || item == null ? ticks : Math.Max(ticks, Minimum(item));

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
            item.ammo != 0 || item.consumable || item.createTile >= 0 || item.createWall >= 0 ||
            ((uint)item.shoot < ProjectileID.Sets.IsAWhip.Length && ProjectileID.Sets.IsAWhip[item.shoot]) ||
            !item.CountsAsClass(DamageClass.Melee)) return 0;
        var config = ModContent.GetInstance<ReforgeSettings>();
        if (config?.ProtectMeleeTiming != true) return 0;
        if (heldSwings.Contains(item.shoot)) return config.HoldoutTicks;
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
            owner.HeldItem.shoot != projectile.type || owner.itemAnimationMax != MeleeTiming.Minimum(owner.HeldItem)) return;
        projectile.timeLeft = 2;
    }
}
