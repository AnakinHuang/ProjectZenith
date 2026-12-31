using System;
using System.Collections.Generic;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using ProjectZenith.Projectiles;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

// Bee weapons use the same projectiles as an accessory's on-hurt swarm.
// Only the owner's original spawn has the source and performs friendly hits.
public sealed class RetaliationSource : GlobalProjectile
{
    public override bool InstancePerEntity => true;
    public override bool AppliesToEntity(Projectile p, bool lateInstantiation) =>
        p.type is ProjectileID.Bee or ProjectileID.GiantBee or ProjectileID.ManaCloakStar or
            ProjectileID.BeeCloakStar or ProjectileID.StarVeilStar or ProjectileID.StarCloakStar;

    internal bool FromAccessory { get; private set; }
    public override void OnSpawn(Projectile p, IEntitySource source)
    {
        FromAccessory = source is IEntitySource_OnHurt { Victim: Player owner } &&
            owner.whoAmI == p.owner && source is IEntitySource_WithStatsFromItem use &&
            use.Player == owner && use.Item != null && Matches(p.type, use.Item.type);
    }

    private static bool Matches(int type, int item) => type switch {
        ProjectileID.Bee or ProjectileID.GiantBee => item is ItemID.HoneyComb or ItemID.BeeCloak or
            ItemID.HoneyBalloon or ItemID.BalloonHorseshoeHoney or
            ItemID.SweetheartNecklace or ItemID.StingerNecklace,
        _ => item is ItemID.StarCloak or ItemID.StarVeil or ItemID.BeeCloak or ItemID.ManaCloak || item==ModContent.ItemType<Items.ZenithRune>()
    };
}

public sealed class HitCooldowns : GlobalNPC
{
    public override bool InstancePerEntity => true;

    // Vanilla bees share one ten-tick timer per player and enemy, including
    // giant bees. Don't turn the swarm into a separate hit for every bee.
    private const int SwarmTicks = 10;
    private Dictionary<int, uint> lastSting;

    private static bool Separate(Projectile p)
    {
        // Owner-side Zenith shots carry the actual use source. The item can
        // change before the returning blade lands. Keep both its local clock
        // and the old owner's shared timer, even on the last crossing.
        bool candidate = p.type switch {
            ProjectileID.FinalFractal => p.usesLocalNPCImmunity && p.localNPCHitCooldown>0 &&
                p.TryGetGlobalProjectile<WeaponOrigin>(out var origin) && origin.NativeZenith,
            _ when p.ModProjectile is FractalEcho echo => echo.Dedicated &&
                p.usesLocalNPCImmunity && p.localNPCHitCooldown==-1,
            >= ProjectileID.StardustDragon1 and <= ProjectileID.StardustDragon4 =>
                p.usesLocalNPCImmunity && p.localNPCHitCooldown > 0,
            ProjectileID.Bee or ProjectileID.GiantBee or ProjectileID.ManaCloakStar or
            ProjectileID.BeeCloakStar or ProjectileID.StarVeilStar or ProjectileID.StarCloakStar =>
                p.TryGetGlobalProjectile<RetaliationSource>(out var source) && source.FromAccessory &&
                (p.type is ProjectileID.Bee or ProjectileID.GiantBee ||
                    p.usesLocalNPCImmunity && p.localNPCHitCooldown > 0),
            _ => p.ModProjectile is ZenithDragon && p.usesLocalNPCImmunity && p.localNPCHitCooldown > 0
        };
        return candidate && p.friendly && !p.hostile && (uint)p.owner < Main.maxPlayers &&
            ModContent.GetInstance<ZenithBalance>()?.IndependentHits == true;
    }

    private static int ReadTimer(int ticks, Projectile p, int target)
    {
        if (ticks == 0 && p.type is not (ProjectileID.Bee or ProjectileID.GiantBee)) return 0;
        if (ticks < 0 || !Separate(p)) return ticks;
        // Keep vanilla's dragon-head array and any modded local/static
        // cooldown in charge. They have already been checked independently.
        if (p.usesLocalNPCImmunity || p.usesIDStaticNPCImmunity) return 0;
        var stings = Main.npc[target].GetGlobalNPC<HitCooldowns>().lastSting;
        return stings != null && stings.TryGetValue(p.owner, out uint last) &&
            unchecked(Main.GameUpdateCount - last) < SwarmTicks ? 1 : 0;
    }

    private static int WriteTimer(int value, Projectile p, NPC target)
    {
        if (!Separate(p)) return value;
        if (value == SwarmTicks && !p.usesLocalNPCImmunity && !p.usesIDStaticNPCImmunity) {
            var state = target.GetGlobalNPC<HitCooldowns>();
            (state.lastSting ??= new())[p.owner] = Main.GameUpdateCount;
        }
        // The game normally writes zero even on local/static hits. Leave
        // the weapon's current timer intact without clearing it mid-strike.
        return target.immune[p.owner];
    }

    public override void Load() => IL_Projectile.Damage += Connect;
    public override void Unload() => IL_Projectile.Damage -= Connect;

    private void Connect(ILContext il)
    {
        // Validate all four sites before emitting anything. Preserve other
        // mods' eligibility checks, local/static writes, callbacks and PvP.
        var c = new ILCursor(il);
        int index = -1, npc = -1;
        bool FindStore(int value, Func<Instruction, bool> next, int offset = -1)
        {
            int start = c.Index;
            return c.TryGotoNext(i => i.MatchLdloc(out npc), i => i.MatchLdfld<NPC>(nameof(NPC.immune)),
                i => i.MatchLdarg(0), i => i.MatchLdfld<Projectile>(nameof(Projectile.owner)),
                i => i.MatchLdcI4(value), i => i.OpCode == OpCodes.Stelem_I4, next) &&
                (offset < 0 || c.Index == start + offset);
        }

        if (!c.TryGotoNext(i => i.MatchLdsfld<Main>(nameof(Main.npc)), i => i.MatchLdloc(out index),
                i => i.OpCode == OpCodes.Ldelem_Ref, i => i.MatchLdfld<NPC>(nameof(NPC.immune)),
                i => i.MatchLdarg(0), i => i.MatchLdfld<Projectile>(nameof(Projectile.owner)),
                i => i.OpCode == OpCodes.Ldelem_I4, i => i.MatchLdcI4(0), i => i.OpCode == OpCodes.Ceq)) {
            Mod.Logger.Warn("Owner hit check unavailable. Keeping native hit cooldowns.");
            return;
        }
        int read = c.Index + 7;
        if (!FindStore(0, i => i.MatchLdsfld<Projectile>(nameof(Projectile.perIDStaticNPCImmunity)))) {
            Mod.Logger.Warn("Static hit timer unavailable. Keeping native hit cooldowns.");
            return;
        }
        int idStatic = c.Index + 5, victim = npc;
        if (!c.TryGotoNext(i => i.MatchLdfld<Projectile>(nameof(Projectile.localNPCHitCooldown)),
                i => i.MatchLdcI4(-2), i => i.MatchBeq(out _)) ||
            !FindStore(0, i => i.MatchLdloc(out _), 3) || npc != victim) {
            Mod.Logger.Warn("Local hit timer unavailable. Keeping native hit cooldowns.");
            return;
        }
        int local = c.Index + 5;
        if (!c.TryGotoNext(i => i.MatchLdfld<Projectile>(nameof(Projectile.appliesImmunityTimeOnSingleHits)),
                i => i.MatchBrfalse(out _)) ||
            !FindStore(SwarmTicks, i => i.MatchLdarg(0), 2) || npc != victim) {
            Mod.Logger.Warn("Shared hit timer unavailable. Keeping native hit cooldowns.");
            return;
        }
        foreach (int store in new[] { c.Index + 5, local, idStatic }) {
            c.Index = store;
            c.Emit(OpCodes.Ldarg_0);
            c.Emit(OpCodes.Ldloc, il.Body.Variables[victim]);
            c.EmitDelegate<Func<int, Projectile, NPC, int>>(WriteTimer);
        }
        c.Index = read;
        c.Emit(OpCodes.Ldarg_0);
        c.Emit(OpCodes.Ldloc, il.Body.Variables[index]);
        c.EmitDelegate<Func<int, Projectile, int, int>>(ReadTimer);
    }
}
