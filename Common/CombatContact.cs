using System;
using System.IO;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using ProjectZenith.Projectiles;

namespace ProjectZenith.Common;

// Track the originating weapon across split projectiles. In particular, a
// lingering bolt from a previous spell must not become a channel hit.
public sealed class WeaponOrigin : GlobalProjectile
{
    public override bool InstancePerEntity => true;
    internal int Weapon { get; private set; }
    internal bool NativeZenith {get; private set;}

    public override void OnSpawn(Projectile p, IEntitySource source)
    {
        if ((uint)p.owner >= Main.maxPlayers) return;
        if (source is EntitySource_ItemUse use && use.Entity is Player who && who.whoAmI == p.owner) {
            if (p.type==ProjectileID.FinalFractal && use.Item.type==ItemID.Zenith && use.Context!=StarCycle.Source) {
                NativeZenith=who.GetModPlayer<ZenithPlayer>().Crowned;
                who.GetModPlayer<SwordTrace>().Launched();
            }
            Weapon = use.Context == StarCycle.Source || ZenithStrike.Classify(use.Item) == EchoSource.None ? -1 : use.Item.type;
        } else if (source is EntitySource_Parent parent && parent.Entity is Projectile shot && shot.owner == p.owner) {
            // Controllers can be non-damaging. Their actual children still
            // belong to the casting item (e.g. held Last Prism -> lasers).
            Weapon = Forbidden(shot) || shot.minion || shot.sentry ||
                ProjectileID.Sets.MinionShot[shot.type] || ProjectileID.Sets.SentryShot[shot.type]
                ? -1 : shot.GetGlobalProjectile<WeaponOrigin>().Weapon;
        }
    }

    private static bool Forbidden(Projectile p) =>
        p.ModProjectile is FractalEcho or ZenithDragon || MirrorSource.Projection(p) || p.type == ProjectileID.ScytheWhipProj ||
        p.npcProj || p.trap || p.hostile || StarCycle.ItemForShot(p.type) != 0 &&
        (p.minion || p.sentry || p.aiStyle == -1 && NativeLash.Own(p));

    internal static bool Accept(Projectile p) => p.friendly && p.damage > 0 && !Forbidden(p);

    internal static bool Matches(Item item, Projectile shot)
    {
        if (item.type <= 0 || ZenithStrike.Classify(item) == EchoSource.None) return false;
        if (shot == null) return true;
        if (shot.TryGetGlobalProjectile<WeaponOrigin>(out var origin) && origin.Weapon != 0)
            return origin.Weapon == item.type;
        // Some mods use a custom entity source for their held controllers.
        if (shot.type == item.shoot || shot.DamageType == item.DamageType) return true;
        var form = CombatAffinity.Shot(shot);
        return form != Affinity.Unknown && form == CombatAffinity.Weapon(item);
    }
}

// Reject strikes on trial targets from spectators. Ordinary combat stays on
// the vanilla path. Restore the stream even when a strike is rejected.
public sealed class StrikeObserver : ModSystem
{
    private const byte StrikeMessage = 28; // NetMessage.SendStrikeNPC, Terraria 1.4.4.9
    public override bool HijackGetData(ref byte messageType, ref BinaryReader reader, int playerNumber)
    {
        if (Main.netMode != NetmodeID.Server || messageType != StrikeMessage ||
            (uint)playerNumber >= Main.maxPlayers || !reader.BaseStream.CanSeek) return false;
        Player owner = Main.player[playerNumber];
        long saved = reader.BaseStream.Position;
        try {
            int victim = reader.ReadInt16();
            if ((uint)victim >= Main.maxNPCs) return false;
            if (!DuelField.MayAttack(owner, Main.npc[victim])) return true;
            if (!owner.active || owner.dead) return false;
            var state = owner.GetModPlayer<ZenithPlayer>();
            int amount = reader.Read7BitEncodedInt();
            if (amount > 0 && Main.npc[victim].ModNPC is TrialAvatar avatar)
                avatar.ObserveStrike(owner, amount);
            else if (amount > 0 && Main.npc[victim].ModNPC is ZenithGod god)
                god.ObserveStrike(owner, amount);
            if (amount > 0 && (state.Full || state.Wings || state.Sigil || state.HasRelic) && CombatContact.Valid(Main.npc[victim]))
            {
                if (state.Full || state.Wings) state.Contacts.Record(victim);
                if (state.Full || state.Sigil || state.HasRelic) owner.GetModPlayer<PressureContact>().Record(Main.npc[victim]);
                if (Empyrean.Available && state.Full)
                    owner.GetModPlayer<EmpyreanPlayer>().Receipts.Record(victim);
            }
        }
        catch (EndOfStreamException) { }
        catch (FormatException) { }
        finally { reader.BaseStream.Position = saved; }
        return false;
    }
}

internal sealed class CombatContact
{
    private (ulong Stamp,int Species)[] receipt;
    private ulong lastSent = ulong.MaxValue, pendingAt;
    private int pending = -1, held, hitType;
    private int sentStage;
    private bool reportedCurrent;

    // An older projectile may still be doing damage after a weapon swap.
    // Let it feed the wings, but never let it mask the first current hit.
    private bool AllowReport(ulong tick, bool current)
    {
        if (lastSent == tick && (reportedCurrent || !current)) return false;
        lastSent = tick;
        reportedCurrent = current;
        return true;
    }
    internal static bool Valid(NPC n) => n != null && (uint)n.whoAmI < Main.maxNPCs &&
        !n.friendly && !n.dontTakeDamage && (n.type == NPCID.TargetDummy ||
        !n.immortal && (n.CanBeChasedBy() || n.life <= 0 && n.lifeMax > 5));

    internal void Reset()
    {
        receipt = null;
        pending = -1;
        lastSent = ulong.MaxValue;
        sentStage = 0;
    }
    internal void Record(int slot)
    {
        receipt ??= new (ulong,int)[Main.maxNPCs];
        receipt[slot] = (Main.GameUpdateCount + 1, Main.npc[slot].type);
    }
    internal bool Consume(int victim)
    {
        if ((uint)victim >= Main.maxNPCs || receipt == null) return false;
        var proof=receipt[victim];
        receipt[victim]=default;
        return proof.Stamp!=0 && Main.GameUpdateCount-(proof.Stamp-1)<=6 &&
            Main.npc[victim].type==proof.Species;
    }

    internal void WeaponHit(ZenithPlayer state, NPC target, Projectile shot = null)
    {
        Player owner = state.Player;
        if (!(state.Full || state.Wings) || owner.dead || !owner.active || !Valid(target) || !DuelField.MayAttack(owner,target) ||
            Main.netMode == NetmodeID.MultiplayerClient && owner.whoAmI != Main.myPlayer) return;
        Item item = owner.HeldItem;
        bool match = WeaponOrigin.Matches(item, shot);
        if (!match && (shot == null || !shot.TryGetGlobalProjectile<WeaponOrigin>(out var origin) || origin.Weapon <= 0)) return;
        bool magic = match && NebulaCharge.IsSpell(item) && (shot == null || ZenithLens.MagicHit(owner,shot));
        if (Main.netMode == NetmodeID.MultiplayerClient) {
            if (state.Full && magic) state.Nebula.ConfirmHit();
            bool current = state.Full && match && (item.channel || magic || Empyrean.Compatible(item) || StarCycle.Specialist(item));
            if (!(state.Wings || current) || !AllowReport(Main.GameUpdateCount, current)) return;
            ZenithMod.ReportWeapon(target.whoAmI, match ? item.type : 0, shot?.type ?? 0);
            return;
        }
        Apply(state,target,match,magic);
    }

    private static void Apply(ZenithPlayer state, NPC target, bool heldSource, bool magic)
    {
        if (state.Wings) state.Volley.Hit(state.Player, target);
        if (!heldSource || !state.Full) return;
        if (magic) state.Nebula.ConfirmHit();
        if (Empyrean.Compatible(state.Player.HeldItem))
            state.Player.GetModPlayer<EmpyreanPlayer>().ThrowHit(target);
        if (StarCycle.Specialist(state.Player.HeldItem)) state.Player.GetModPlayer<StarRite>().Hit(target);
        ZenithStrike.ChannelHit(state.Player, target);
    }

    // Native item contact runs before SendStrikeNPC, projectile contact
    // runs after it. Allow both orders and consume the proof only once.
    internal void Report(ZenithPlayer state, int victim, int weapon, int projectile)
    {
        if (Main.netMode != NetmodeID.Server || (uint)victim >= Main.maxNPCs ||
            !state.Player.active || state.Player.dead || !(state.Full || state.Wings) ||
            !DuelField.MayAttack(state.Player, Main.npc[victim]) ||
            weapon < 0 || weapon != 0 && weapon != state.Player.HeldItem.type ||
            projectile < 0 || projectile == 0 && weapon == 0 ||
            projectile != 0 && (!ContentSamples.ProjectilesByType.TryGetValue(projectile,out var sample) ||
            sample.ModProjectile is FractalEcho or MirrorBolt or ZenithDragon || sample.trap || sample.npcProj || sample.hostile ||
            sample.type == ProjectileID.ScytheWhipProj || sample.minion || sample.sentry ||
            ProjectileID.Sets.MinionShot[projectile] || ProjectileID.Sets.SentryShot[projectile])) return;
        // Projectiles always follow their vanilla strike, never carry a
        // missing receipt forward to the next projectile or minion hit.
        if (projectile != 0) {
            NPC target=Main.npc[victim];
            if (Valid(target) && Consume(victim)) ApplyWeapon(state,target,weapon,projectile);
            return;
        }
        pending = victim;
        pendingAt = Main.GameUpdateCount;
        hitType = Main.npc[victim].type;
        held = weapon;
        Resolve(state);
    }

    internal void Resolve(ZenithPlayer state)
    {
        if (pending < 0) return;
        NPC target = Main.npc[pending];
        if (Main.GameUpdateCount - pendingAt > 6 || !state.Player.active || state.Player.dead ||
            !(state.Full || state.Wings) || target.type != hitType || !Valid(target) || !DuelField.MayAttack(state.Player,target)) { pending = -1; return; }
        if (!Consume(pending)) return;
        pending = -1;
        ApplyWeapon(state,target,held,0);
    }

    private static void ApplyWeapon(ZenithPlayer state,NPC target,int weapon,int shotType)
    {
        // A network receipt may be processed outside Player.Update.
        // Resolve the well and echo against the actual wearer's stage.
        using var scope=new Ascent.Scope(state.Player);
        Item item = state.Player.HeldItem;
        bool same = weapon > 0 && weapon == item.type && ZenithStrike.Classify(item) != EchoSource.None;
        // A receipt proves a hit, not the family of an unrelated projectile.
        if (same && Empyrean.Compatible(item) && shotType!=0 && shotType!=item.shoot &&
            CombatAffinity.Shot(ContentSamples.ProjectilesByType[shotType])!=Affinity.Empyrean) same=false;
        bool magic = same && NebulaCharge.IsSpell(item) && (shotType==0 ||
            CombatAffinity.Shot(ContentSamples.ProjectilesByType[shotType])==Affinity.Nebula || shotType==item.shoot);
        Apply(state,target,same,magic);
    }

    internal void Sync(ZenithPlayer state, int to = -1)
    {
        if (Main.netMode != NetmodeID.Server) return;
        // 63 intermediate lengths plus the exact closing tick. Keep the owner's clock local.
        int stage = state.Nebula.Stage == 4 ? 67 : state.Nebula.Stage + (int)(63 * state.Nebula.Ink);
        if (to < 0 && stage == sentStage) return;
        if (to < 0) sentStage = stage;
        ZenithMod.SendStage(state.Player.whoAmI, stage, to);
    }
}
