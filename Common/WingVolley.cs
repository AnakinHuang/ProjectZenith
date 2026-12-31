using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

// The original six pinions leave their sockets in opposing pairs. The
// collision code and the renderer both evaluate this same world-space curve.
public readonly record struct WingFlight(int Cells, int Age, Vector2 Origin, Vector2 Focus)
{
    public const int Rise = 7, Hold = 6, Windup = Rise + Hold;
    public const int Travel = 36, Stagger = 4, Duration = Windup + Travel + 5 * Stagger + 1;
    public bool Active => Age > 0;
    public static int Order(int slot) => slot % 3 * 2 + slot / 3;
    public int LocalTime(int slot) => Age - 1 - Windup - Order(slot) * Stagger;
    public static float Bank(int slot) => slot < 3 ? 1f : -1f;

    // Leave the center clear. All six tips follow the same target, with one
    // open lane per blade on either side of the flight axis.
    public Vector2 Poise(int slot)
    {
        var forward = (Focus - Origin).SafeNormalize(Vector2.UnitX);
        var across = new Vector2(-forward.Y, forward.X) * Bank(slot);
        int rank = slot % 3;
        return Origin - forward * (88f - rank * rank * 3f) + across * (8.5f + rank * 17f);
    }

    public Vector2 Axis(int slot) => (Focus - Poise(slot)).SafeNormalize(Vector2.UnitX);

    public Vector2 Pass(int slot, float t)
    {
        var start=Poise(slot);
        return Sample(start,t>=14f ? (Focus-start).SafeNormalize(Vector2.UnitX) : default,t);
    }

    // A trail samples the same lane more than once. Resolve its launch
    // point and direction once per blade, never across simulation ticks.
    internal Vector2 Sample(Vector2 start,Vector2 axis,float t)
    {
        if (t >= 14f) return Focus + axis * ((t - 14f) * 18f);
        float u = Math.Max(0, t) / 14f;
        return Vector2.Lerp(start, Focus, u * u);
    }
}

public sealed class WingVolley
{
    // Network progress stays normalized to sixty units per blade.
    public const int CellTime = 60, MaxCharge = CellTime * 6;
    public static int BaseDamage=>Ascent.At(Ascent.Wing).BladeDamage;
    public static int HealLimit=>Ascent.At(Ascent.Wing).HealCap;
    public static int SoloHealLimit=>HealLimit*3/4;
    // Progress is shared across equipment changes. Fifths preserve the
    // 60/75 ratio without rounding away time on rapid armor swaps.
    private const int Unit = 5;
    private int fraction, fractionStep, flightCap = HealLimit;
    public int Charge { get; private set; }
    public int LastHeal { get; private set; }
    private int limit=MaxCharge;
    public bool Ready => Charge >= limit;
    public WingFlight Flight { get; private set; }
    private int activity, victim = -1, kind, damage, credit;
    private ulong readyAt, lastStep = ulong.MaxValue;
    private uint sequence;
    private bool settled = true;
    private byte[] struck;
    private readonly Vector2[] previous = new Vector2[6];

    private static bool InReach(Player player, NPC target) =>
        target != null && (!target.immortal || target.type == NPCID.TargetDummy) && ZenithStrike.InCompanionRange(player, target) &&
        target.DistanceSQ(player.Center) <= ZenithStrike.Range * ZenithStrike.Range;

    private static NPC Select(Player player, Vector2 aim)
    {
        NPC best = null;
        float score = float.PositiveInfinity;
        foreach (NPC n in Main.ActiveNPCs) {
            if (!InReach(player, n)) continue;
            float d = n.DistanceSQ(aim);
            if (d >= score) continue;
            score = d;
            best = n;
        }
        return best;
    }

    // Use the server's own item animation. Aiming packets never start attacks.
    internal void Weapon(Player player, Item item)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || Flight.Active ||
            !player.active || player.dead || player.CCed || player.noItems ||
            item.type != player.HeldItem.type || ZenithStrike.Classify(item) == EchoSource.None ||
            player.altFunctionUse == 2 && (item.sentry || (uint)item.shoot < ProjectileID.Sets.MinionTargettingFeature.Length &&
                ProjectileID.Sets.MinionTargettingFeature[item.shoot])) return;
        var state = player.GetModPlayer<ZenithPlayer>();
        if (!state.Wings || state.WingRank<3) return;
        // An animation may launch charged wings but cannot generate charge.
        if (!Ready) return;
        if (TerraBotWard.Autonomous(player)) {
            Engage(player,TerraBotWard.Opponent(player,ZenithStrike.Range));
            return;
        }
        Vector2 aim = Main.netMode == NetmodeID.SinglePlayer ? Main.MouseWorld : state.AimPoint;
        Engage(player, Select(player, aim));
    }

    internal void Hit(Player player, NPC target)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || Flight.Active ||
            target.DistanceSQ(player.Center) > ZenithStrike.Range * ZenithStrike.Range) return;
        if (Ready) Engage(player,target);
        else activity = CellTime;
    }

    private void Engage(Player player, NPC target)
    {
        if (player.GetModPlayer<ZenithPlayer>().WingRank<3 || !Ready || Main.netMode == NetmodeID.MultiplayerClient || Flight.Active || !InReach(player, target)) return;
        victim = target.whoAmI;
        kind = target.type;
        if (Main.GameUpdateCount == readyAt) return;
        sequence++;
        settled = false;
        damage = Math.Max(1, (int)player.GetTotalDamage(DamageClass.Generic).ApplyTo(BaseDamage));
        flightCap = player.GetModPlayer<ZenithPlayer>().Full ? HealLimit : SoloHealLimit;
        activity = Charge = fraction = credit = LastHeal = 0;
        Flight = new WingFlight(0, 1, player.Center - Vector2.UnitY * (36f * player.gravDir), target.Center);
        struck ??= new byte[Main.maxNPCs];
        Array.Clear(struck);
        Sync(player);
    }

    private NPC Tracked(Player player)
    {
        if ((uint)victim >= Main.maxNPCs) return null;
        var n = Main.npc[victim];
        return n.type == kind && InReach(player, n) ? n : null;
    }

    internal void Clear(Player player)
    {
        bool changed = Flight.Active || Charge > 0;
        ResetFlight();
        if (changed) Sync(player);
    }

    // Do not send a final snapshot to a disconnected or replaced slot.
    internal void ResetSession()
    {
        ResetFlight();
        sequence = 0;
        readyAt = 0;
    }

    private void ResetFlight()
    {
        Flight = default;
        activity = credit = LastHeal = Charge = fraction = 0;
        victim = -1;
        settled = true;
        lastStep = ulong.MaxValue;
    }

    internal void Tick(Player player, bool equipped)
    {
        int nextLimit=Math.Max(2,2*Ascent.PairCount(player.GetModPlayer<ZenithPlayer>().WingRank))*CellTime;
        if(nextLimit!=limit) {
            if(Flight.Active && Main.netMode!=NetmodeID.MultiplayerClient)Clear(player);
            limit=nextLimit;
            Charge=Math.Min(Charge,limit);
            if(!Flight.Active)Flight=Flight with {Cells=Charge/CellTime};
        }
        bool replica = Main.netMode == NetmodeID.MultiplayerClient;
        if (player.dead || !player.active || (!equipped && !replica)) {
            Clear(player);
            return;
        }
        if (lastStep == Main.GameUpdateCount) return;
        lastStep = Main.GameUpdateCount;
        if (!Flight.Active) {
            if (replica || Ready || activity == 0) return;
            // A killing blow also earns the full second. No target is needed until launch.
            activity--;
            var state=player.GetModPlayer<ZenithPlayer>();
            int step=100*Unit*Ascent.At(Ascent.Wing).BladeTicks;
            // Only the partial unit depends on the current delay. Rebase it
            // before adding progress when a live preset changes that delay.
            if (fraction!=0 && fractionStep!=step)
                fraction=(int)((long)fraction*step/fractionStep);
            fractionStep=step;
            fraction+=CellTime*(state.Full?Unit:4)*(100+state.LinkPercent);
            if(fraction<step)return;
            int before=Charge/CellTime;
            Charge=Math.Min(limit,Charge+fraction/step);
            fraction%=step;
            if (Ready) readyAt = Main.GameUpdateCount;
            if (Charge / CellTime != before) {
                Flight = Flight with { Cells = Charge / CellTime };
                Sync(player);
            }
            return;
        }
        if (Flight.Age >= WingFlight.Duration - (6-limit/CellTime)*WingFlight.Stagger) {
            // Only the authoritative clock releases the single heal.
            Flight = default;
            victim = -1;
            if (!replica) {
                int award = CanDrain(player) ? Math.Min(Math.Min(flightCap,HealLimit), credit / 100) : 0;
                credit = 0;
                if (Main.netMode == NetmodeID.Server) Sync(player, award: award);
                else Pay(player, sequence, award);
            }
            return;
        }
        var npc = Tracked(player);
        if (npc == null) victim = -1;
        // Follow the wearer during the lift. Freeze the launch point once the
        // first blade is released, even if the wearer subsequently dashes.
        Flight = Flight with {
            Age = Flight.Age + 1,
            Origin = Flight.Age <= WingFlight.Windup ? player.Center - Vector2.UnitY * (36f * player.gravDir) : Flight.Origin,
            Focus = npc?.Center ?? Flight.Focus
        };
        if (replica) return;
        for (int i = 0; i < 6; i++) {
            if(i%3>=Ascent.PairCount(Ascent.Wing)) continue;
            int t = Flight.LocalTime(i);
            if (t < 1 || t > 18) continue;
            Vector2 at = Flight.Pass(i, t);
            Pierce(player, i, t == 1 ? Flight.Poise(i) : previous[i], at);
            previous[i] = at;
        }
    }

    private static bool CanDrain(Player p) => p.active && !p.dead && p.statLife > 0 &&
        !p.moonLeech && !p.HasBuff(BuffID.MoonLeech);
    private static bool Living(NPC n) => n.active && n.lifeMax > 5 && n.life > 0 && !n.immortal &&
        !n.friendly && !n.dontTakeDamage && !n.SpawnedFromStatue && n.type != NPCID.TargetDummy;

    // One pixel beyond the full line width also covers the integer
    // conversion of the endpoint and the NPC's hitbox.
    private readonly struct BladeSweep
    {
        internal const float Width=9f;
        private const float Pad=Width+1f; // includes integer endpoint rounding
        private readonly Vector2 start, lo, hi, normal, absNormal;

        public BladeSweep(Vector2 start, Vector2 end)
        {
            this.start=start;
            lo=Vector2.Min(start,end)-new Vector2(Pad);
            hi=Vector2.Max(start,end)+new Vector2(Pad);
            normal=new Vector2(start.Y-end.Y,end.X-start.X);
            absNormal=new Vector2(MathF.Abs(normal.X),MathF.Abs(normal.Y));
        }

        public bool Near(NPC n)
        {
            if (n.position.X>hi.X || n.position.Y>hi.Y ||
                n.position.X+n.width<lo.X || n.position.Y+n.height<lo.Y) return false;
            // A diagonal leaves two empty corners in the sweep bounds.
            // Project the padded NPC box onto the perpendicular axis.
            // No normalization needed, even for a stationary blade.
            Vector2 half=n.Size*.5f;
            return MathF.Abs(Vector2.Dot(n.position-start+half,normal)) <=
                Vector2.Dot(half+new Vector2(Pad),absNormal);
        }
    }

    private void Pierce(Player owner, int lane, Vector2 start, Vector2 end)
    {
        int mask = 1 << lane;
        // Reject boxes outside the swept blade before testing eligibility
        // or precise collision. Keep native lane order and hit callbacks.
        var sweep = new BladeSweep(start,end);
        foreach (NPC n in Main.ActiveNPCs) {
            if (!sweep.Near(n)) continue;
            int index = (uint)n.realLife < Main.maxNPCs ? n.realLife : n.whoAmI;
            if ((struck[index] & mask) != 0 || !InReach(owner, n)) continue;
            float collision = 0;
            if (!n.Hitbox.Contains(end.ToPoint()) && !Collision.CheckAABBvLineCollision(
                n.position, n.Size, start, end, BladeSweep.Width, ref collision)) continue;
            NPC root = Main.npc[index];
            if (!root.active || root.friendly || root.dontTakeDamage || (root.immortal && root.type != NPCID.TargetDummy)) continue;
            struck[index] |= (byte)mask;
            // tML's direct hit API runs NPC hooks and synchronizes each hit.
            // Measure the shared life pool before/after, never raw hit damage.
            int before = root.life;
            bool valid = Living(n) && Living(root) && CanDrain(owner);
            owner.ApplyDamageToNPC(n, damage, 0, end.X >= start.X ? 1 : -1, false, DamageClass.Generic);
            if (valid) {
                int lost = Math.Clamp(before - Math.Max(root.life, 0), 0, flightCap * 100);
                credit = Math.Min(flightCap * 100, credit + lost);
            }
        }
    }

    // The server caps eligible damage. The owning player has the live vanilla
    // lifeSteal budget shared with other weapons and sends normal life sync.
    private void Pay(Player player, uint id, int offer)
    {
        if (settled || id != sequence || player.whoAmI != Main.myPlayer || Main.netMode == NetmodeID.Server) return;
        settled = true;
        if (!CanDrain(player) || !player.GetModPlayer<ZenithPlayer>().Wings ||
            !float.IsFinite(player.lifeSteal) || player.lifeSteal < 1 || offer <= 0 || offer > HealLimit) return;
        int hp = Math.Min(offer, Math.Min(player.statLifeMax2 - player.statLife, (int)player.lifeSteal));
        if (hp <= 0) return;
        player.lifeSteal -= hp;
        player.Heal(hp);
        LastHeal = hp;
        if (Main.netMode == NetmodeID.MultiplayerClient)
            NetMessage.SendData(MessageID.PlayerLifeMana, number: player.whoAmI);
    }

    // Six cell transitions and the two ends of the flight. A late joiner
    // receives the current age and focus without replaying past hits.
    internal void Sync(Player player, int to = -1, int award = 0)
    {
        if (Main.netMode != NetmodeID.Server) return;
        var msg = ModContent.GetInstance<ZenithMod>().GetPacket();
        msg.Write((byte)5);
        msg.Write((byte)player.whoAmI);
        msg.Write(sequence);
        msg.Write((ushort)Charge);
        msg.Write((byte)Flight.Age);
        msg.Write((byte)award);
        if (Flight.Active) {
            msg.Write((short)victim);
            msg.Write(kind);
            msg.Write(Flight.Origin.X);
            msg.Write(Flight.Origin.Y);
            msg.Write(Flight.Focus.X);
            msg.Write(Flight.Focus.Y);
        }
        msg.Send(to);
    }

    internal void Read(BinaryReader input, Player player)
    {
        using var scope = new Ascent.Scope(player);
        Stream data = input.BaseStream;
        if (data.CanSeek && data.Length - data.Position < 8) return;
        uint id = input.ReadUInt32();
        int ticks = input.ReadUInt16(), age = input.ReadByte(), award = input.ReadByte();
        if (ticks > MaxCharge || age > WingFlight.Duration || age > 0 && ticks != 0 ||
            award > HealLimit || award > 0 && (age != 0 || ticks != 0 || id != sequence)) return;
        int target = -1, type = 0;
        Vector2 origin = default, focus = default;
        if (age > 0) {
            if (data.CanSeek && data.Length - data.Position < 22) return;
            target = input.ReadInt16();
            type = input.ReadInt32();
            origin = new(input.ReadSingle(), input.ReadSingle());
            focus = new(input.ReadSingle(), input.ReadSingle());
            if (target < -1 || target >= Main.maxNPCs || !float.IsFinite((focus - origin).LengthSquared())) return;
        }
        // An award travels on the return snapshot, never on a separate
        // addressed packet. Only the owner of this exact flight can redeem it.
        if (award > 0) Pay(player, id, award);
        if (sequence != id) { LastHeal = 0; settled = false; }
        if (age == 0) settled = true;
        sequence = id;
        victim = target;
        kind = type;
        fraction = 0;
        Charge = ticks;
        Flight = new WingFlight(ticks / CellTime, age, origin, focus);
    }
}
