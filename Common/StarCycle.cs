using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

// One rotation per wearer. The equipped hand and animation always belong
// to the player. The three private items never enter an inventory or save.
public sealed class StarCycle
{
    public const int Memory = 90, RestartAfter = 180;
    public static float SummonPower => Tuning.Gear.WhipPower/100f;
    public static float OtherPower => Tuning.Gear.MixedPower/100f;
    public const string Source = "ProjectZenith:ApparitionWhip";
    private readonly Item[] weapons = new Item[3];
    private int next, quiet, victim, species, live, slot = -1, identity, gap;
    private float credit;
    private bool dragonHit;
    private StarSwing view;
    private ulong lastTick = ulong.MaxValue;

    internal int AimSlot { get; private set; } = -1;
    public int Next => next;
    public int LastInterval { get; private set; }
    public StarSwing View(Player owner) {
        if ((uint)slot >= Main.maxProjectiles) return default;
        var q = Main.projectile[slot];
        return q.active && q.owner == owner.whoAmI && q.identity == identity && q.type == view.Type ? view : default;
    }
    internal StarSwing DrawView(Player owner) {
        var swing=View(owner);
        return swing.Active && OpacityLink.Shot(Main.projectile[slot])<=0 ? default : swing;
    }
    internal void Present(Projectile q, StarSwing pose) {
        slot = q.whoAmI;
        identity = q.identity;
        view = pose;
    }
    public static bool Specialist(Item w) => CombatAffinity.Weapon(w) == Affinity.Stardust;
    private static int Length => Ascent.Rank switch {<=3=>1,<=6=>2,_=>3};
    public static int ItemFor(int index) => Ascent.Rank switch {
        2=>ItemID.ThornWhip,
        3=>ItemID.BoneWhip,
        4=>index==0?ItemID.BoneWhip:ItemID.SwordWhip,
        5=>index==0?ItemID.SwordWhip:ItemID.MaceWhip,
        6=>index==0?ItemID.ScytheWhip:ItemID.MaceWhip,
        _=>index switch {
        0 => ItemID.ScytheWhip, 1 => ItemID.RainbowWhip, _ => ItemID.MaceWhip }
    };
    public static int ItemForShot(int type) => type switch {
        ProjectileID.ScytheWhip => ItemID.ScytheWhip, ProjectileID.RainbowWhip => ItemID.RainbowWhip,
        ProjectileID.ThornWhip=>ItemID.ThornWhip, ProjectileID.BoneWhip=>ItemID.BoneWhip,
        ProjectileID.SwordWhip=>ItemID.SwordWhip, ProjectileID.MaceWhip => ItemID.MaceWhip, _ => 0
    };
    private Item Tool(int index) {
        if (weapons[index]?.type == ItemFor(index)) return weapons[index];
        var item = new Item(ItemFor(index));
        item.Prefix(PrefixID.Legendary);
        return weapons[index] = item;
    }
    public void Reset(bool clearTimer) {
        live = quiet = next = 0;
        dragonHit=false;
        AimSlot = slot = -1;
        view = default;
        if (clearTimer) { credit = gap = LastInterval = 0; lastTick = ulong.MaxValue; }
    }

    // Catch actual companion hits even while the wearer is attacking.
    // No extra charge, echo or damage can come from this notification.
    public void Mark(Player owner, NPC target, bool dragon=false) {
        if (target == null || (uint)target.whoAmI >= Main.maxNPCs || !ZenithStrike.InCompanionRange(owner,target)) return;
        dragonHit=dragon;
        victim = target.whoAmI;
        species = target.type;
        live = Memory;
        quiet = RestartAfter;
    }
    public static int Duration(Player owner, Item whip) =>
        Math.Clamp(CombinedHooks.TotalAnimationTime(whip.useAnimation, owner, whip), 3, 180);
    public static int Cadence(int animation, bool specialist) =>
        Math.Max((int)MathF.Ceiling((specialist ? 54f*Tuning.Gear.WhipInterval : 121.5f*Tuning.Gear.HybridInterval) * animation / 3000f), specialist ? 20 : 46);
    // Range uses the unprefixed base animation even when the prefix and
    // attack speed shorten the use. This is the straightened native reach.
    public static float Reach(Item whip, Player owner) {
        var sample = ContentSamples.ProjectilesByType[whip.shoot];
        float reach = 2f * ContentSamples.ItemsByType[whip.type].useAnimation * whip.shootSpeed *
            sample.WhipSettings.RangeMultiplier * owner.whipRangeMultiplier;
        return float.IsFinite(reach) ? Math.Clamp(reach, 0, 4096) : 0;
    }
    private static bool TryAim(Player p, NPC n, float reach, out Vector2 axis) {
        axis = default;
        if (reach < 1 || !ZenithStrike.InCompanionRange(p,n)) return false;
        // Aim from the extended fist. Check distance to the target box, not
        // just its center (large enemies can be in reach on the near side).
        var origin = p.Center + StarSwing.Anchor(p);
        axis = (n.Center-origin).SafeNormalize(Vector2.UnitX*p.direction);
        var joint = origin + StarSwing.Shoulder(axis, p.direction, p.gravDir);
        axis = (n.Center-joint).SafeNormalize(axis);
        // No invisible reach allowance. Aim at the closest point of the
        // hurtbox if its center would be outside the straightened lash.
        float limit = StarSwing.Extension + reach;
        if (Vector2.DistanceSquared(joint,n.Center)>limit*limit) {
            Vector2 contact = Vector2.Clamp(joint,n.TopLeft,n.BottomRight);
            if (Vector2.DistanceSquared(contact,joint)>limit*limit) return false;
            axis = (contact-joint).SafeNormalize(axis);
        }
        if (Vector2.DistanceSquared(joint,n.Center) < StarSwing.Extension*StarSwing.Extension)
            axis = (n.Center - origin).SafeNormalize(axis);
        // Project the selected armor shoulder again at near-vertical aim.
        var hand = origin + StarSwing.Shoulder(axis, p.direction, p.gravDir) + axis*StarSwing.Extension;
        return Vector2.DistanceSquared(hand,Vector2.Clamp(hand,n.TopLeft,n.BottomRight)) <= reach*reach;
    }
    public void Update(Player owner, bool full) {
        if (!owner.active || owner.dead) { Reset(true); return; }
        if (!full) { Reset(false); if (gap<=0) return; }
        if (owner.whoAmI != Main.myPlayer || Main.netMode == NetmodeID.Server || lastTick == Main.GameUpdateCount) return;
        lastTick = Main.GameUpdateCount;
        if (quiet>0 && --quiet==0) next=0; // Open a fresh encounter with Dark Harvest.
        bool summon = Specialist(owner.HeldItem);
        bool dragon=owner.GetModPlayer<StarRite>().DragonPresent;
        if (dragonHit && !dragon) live=0;
        // Only cadence changes. Weapon damage still follows the held class.
        // Re-evaluate during recovery so adding a minion accelerates the next
        // swing without granting a free strike or resetting existing credit.
        bool fast=summon && (!dragon || (gap>0 || live>0) && StardustLight.HasCompanion(owner));
        if (gap > 0) {
            // Fractional progress keeps a last-moment switch from refunding
            // the slower part of a mixed-class cooldown.
            credit += 1f/Cadence(gap,fast);
            if (credit >= .99999f) { gap=0; credit=0; }
        }
        if (live <= 0) return;
        live--;
        if (gap > 0 || View(owner).Active || owner.CCed || owner.noItems) return;
        var struck = Main.npc[victim];
        bool valid = struck.active && struck.type == species && ZenithStrike.InCompanionRange(owner,struck);
        int manual = owner.MinionAttackTargetNPC;
        NPC designated = (uint)manual < Main.maxNPCs && ZenithStrike.InCompanionRange(owner,Main.npc[manual])
            ? Main.npc[manual] : null;
        if (!valid && designated == null) { live=0; return; }
        // An out-of-reach Morning Star may yield to a longer whip.
        for (int offset=0; offset<Length; ++offset) {
            int i = (next + offset) % Length;
            var whip = Tool(i);
            if (ItemForShot(whip.shoot) != whip.type) continue;
            float reach = Reach(whip,owner);
            if (!TryAim(owner,designated ?? struck,reach,out var axis)) continue;
            int duration = Duration(owner,whip);
            float power = summon ? SummonPower : OtherPower;
            if(power<=0f)return;
            int damage = Math.Max(1,(int)MathF.Floor(owner.GetWeaponDamage(whip)*power));
            var source = owner.GetSource_ItemUse(whip, Source);
            if (!ZenithStrike.RoomForShot()) return;
            AimSlot = (designated ?? struck).whoAmI;
            int index;
            try {
                index = Projectile.NewProjectile(source, owner.Center + StarSwing.Anchor(owner),
                    axis*whip.shootSpeed, whip.shoot, damage, owner.GetWeaponKnockback(whip,whip.knockBack),
                    owner.whoAmI, 0f, duration, reach);
            } finally { AimSlot = -1; }
            if ((uint)index >= Main.maxProjectiles || !Main.projectile[index].active) return;
            owner.GetModPlayer<ZenithPlayer>().Focus.Observe(owner,designated ?? struck,true);
            live=0; // One encounter must be renewed by another real hit.
            next=(i+1)%Length;
            gap=duration; credit=0;
            LastInterval=Cadence(duration,fast);
            return;
        }
    }
}
