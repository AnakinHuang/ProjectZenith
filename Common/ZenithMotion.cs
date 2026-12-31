using System;
using Microsoft.Xna.Framework;
using Terraria;
using BitOperations = System.Numerics.BitOperations;

namespace ProjectZenith.Common;

// Geometry is evaluated without a graphics device. All positions are relative to
// the player (idle and parry) or the tracked aim point (echo).
public struct WingMotion
{
    public float Facing, Run, Air, Cast;
    public int LiftAge, LiftSign;
    public ApparitionDash Dash;
    public AerialPose Aerial;
    public NebulaLight Wave;
    public StardustLight Stardust;
    public bool CastOverride { get; private set; }
    public int CastAge { get; private set; }
    // A light wave can finish on the hand after a quick tap has already
    // folded the lens. It never holds the casting pose or extends item use.
    public int FlowTick { get; private set; }
    // Keep the lens on its original clock. The last three frames at the
    // hand may fade while the following wave is leaving the aperture.
    public const int LensPeriod = 30, InletTicks = 4, BodyTicks = 12, PalmTicks = 5;
    public const int FlowLength = InletTicks + 2 * BodyTicks + PalmTicks;
    public int PalmTail { get; private set; }
    public static float PlayerArrival(float carry) => InletTicks + BodyTicks * carry;
    private int castHold;
    // Do not let the lens closing animation, residual palm light or a
    // vertical takeoff draw the six empty sockets.
    public bool Charging { get; private set; }
    // Short clicks still show the entire opening. Repeating shots and
    // channels sustain one lens instead of rewinding its charge every shot.
    public void BeginCast() => castHold = 12;
    public void CancelCast() { CastOverride = false; Wave = default; Charging = false; Cast = 0; FlowTick = PalmTail = CastAge = castHold = 0; }
    private bool airborne, vertical;
    public int VerticalTicks { get; private set; }
    public int DescentTicks { get; private set; }
    public int FeatherTicks => Math.Min(VerticalTicks, DescentTicks);
    public Vector2 Follow;
    public int Departure, Slot;
    public bool Paired;
    private const int ReturnTime = 30, PairOffset = 8, FadeTime = 5;
    private ulong departureSeed;
    private uint singlePool, pairPool;

    // A fast echo can arrive before the previous blade (or its partner)
    // has faded. Never rewind that animation before its first absent frame.
    public void Launch(int owner, bool both)
    {
        if (Departure >= ReturnTime - FadeTime - (Paired ? PairOffset : 0)) return;

        // Swing styles advance even on pulses that have no departure. Sampling
        // every sixth style used to select only the bottom pair. Draw without
        // replacement on this player's visual clock, independent of Main.rand.
        ref uint pool = ref (both ? ref pairPool : ref singlePool);
        if (pool == 0) pool = both ? 0b111u : 0b111111u;
        uint choices = pool;
        if (departureSeed == 0) departureSeed = Utils.RandomNextSeed((uint)owner + 1u);
        else {
            // Prefer a different height, including across refills and weapon swaps.
            uint previous = 1u << (Slot % 3);
            uint other = pool & ~(previous | (previous << 3));
            if (other != 0) choices = other;
        }
        int skip = Utils.RandomInt(ref departureSeed, BitOperations.PopCount(choices));
        while (skip-- > 0) choices &= choices - 1;
        Slot = BitOperations.TrailingZeroCount(choices);
        pool &= ~(1u << Slot);
        if (both) Slot += 3 * Utils.RandomInt(ref departureSeed, 2);
        Paired = both;
        Departure = ReturnTime;
    }

    internal readonly float Away(int index)
    {
        int elapsed = ReturnTime - Departure;
        if (Paired && index == (Slot + 3) % 6) elapsed -= PairOffset;
        else if (index != Slot) return 0;
        return ZenithMotion.Ease(elapsed / (float)FadeTime) * (1f - ZenithMotion.Ease((elapsed - 13f) / 9f));
    }
    private bool ready;
    private float wingFacing;

    // Work on a copy. The wearer's orientation and the apparition's position
    // still drive movement, the rear lens, the ride and player-bound wings.
    public WingMotion OnCarrier(float carry, float phase = 0f)
    {
        var view = this;
        if (ready && carry > 0 && wingFacing != Facing)
            view.Facing = MathHelper.Lerp(Facing,wingFacing,
                Math.Clamp(carry,0f,1f) * (1f-Math.Clamp(phase,0f,1f)));
        return view;
    }

    public void Update(int direction, float vx, float vy, bool flying, bool casting, int playerWidth, int turnTarget = 0)
    {
        if (Departure > 0) Departure--;
        float target = direction < 0 ? -1 : 1;
        if (!ready) { wingFacing = Facing = target; ready = true; LiftAge = 37; }
        if (!airborne && flying && vy <= 0f) {
            LiftAge = 0;
            LiftSign = direction < 0 ? -1 : 1;
        }
        if (LiftAge < 37) LiftAge++;
        // vy already follows gravity. Ignore sub-pixel drift and leave the
        // spread smoothly when steering. A ledge drop needs no launch event.
        float lateral = MathF.Abs(vx);
        vertical = flying && lateral <= (vertical ? .55f : .22f);
        VerticalTicks = Math.Clamp(VerticalTicks + (vertical ? 1 : -1), 0, 12);
        DescentTicks = Math.Clamp(DescentTicks + (flying && vy > .04f ? 1 : -1), 0, 10);
        airborne = flying;
        float lag = (5 + playerWidth / 2) * target;
        float speed = MathHelper.Clamp(MathF.Abs(vx) / 8f, 0, 1);
        Vector2 desired = new(-lag - MathHelper.Clamp(vx * .56f, -6, 6), -25f);
        if (Follow == Vector2.Zero) Follow = desired;
        Follow = Vector2.Lerp(Follow, desired, .22f);
        Facing += Math.Clamp(target - Facing, -.155f, .155f);
        // Only the attachments change. The apparition keeps its target
        // and aim. Stay player-aligned during short clicks and folding.
        CastOverride = turnTarget == -target && (casting || castHold > 0 || Cast > 0);
        float turn = !CastOverride && turnTarget is -1 or 1 ? turnTarget : target;
        wingFacing += Math.Clamp(turn - wingFacing, -.155f, .155f);
        Run = MathHelper.Lerp(Run, speed, .17f);
        Air = MathHelper.Lerp(Air, flying ? 1f : 0f, .15f);
        if (casting && Cast == 0) BeginCast();
        Charging = casting || castHold > 0;
        Cast += Math.Clamp((Charging ? 1f : 0f) - Cast, -.125f, .125f);
        if (castHold > 0) castHold--;
        CastAge = Cast > 0 ? CastAge + 1 : 0;
        if (FlowTick > 0 && ++FlowTick > FlowLength) FlowTick = 0;
        if (PalmTail > 0 && ++PalmTail > FlowLength) PalmTail = 0;
        if ((FlowTick == 0 || FlowTick > LensPeriod) && Cast == 1 && (CastAge - 8) % LensPeriod == 0) {
            PalmTail = FlowTick;
            FlowTick = 1;
        }
    }
}

// A verified hit keeps a moving target in view long enough for a slow
// minion. Hundreds of minions still update just one mark on their owner.
public struct CompanionMark
{
    public const int Lifetime = 54;
    private int remaining, index, kind;

    public void Record(Player owner, NPC target)
    {
        if (target == null || (uint)target.whoAmI >= Main.maxNPCs ||
            !ZenithStrike.InCompanionRange(owner, target)) return;
        index = target.whoAmI;
        kind = target.type;
        remaining = Lifetime;
    }

    public Vector2? Advance(Player owner, bool visible)
    {
        if (remaining <= 0) return null;
        NPC target = Main.npc[index];
        if (!visible || target == null || target.type != kind || !ZenithStrike.InCompanionRange(owner, target)) {
            remaining = 0;
            return null;
        }
        remaining--;
        return target.Center - owner.MountedCenter;
    }
}

// Client-side only. One latched course per pass, no projectile and no RNG
// shared with combat. Ignore short gaps between automatic weapon animations.
public struct ApparitionDash
{
    public const int Duration = 26, Windup = 36, PauseStart = 4, PauseEnd = 10;
    public int Remaining { get; private set; }
    public Vector2 Origin { get; private set; }
    public Vector2 Course { get; private set; }
    public int Facing { get; private set; }
    private int sustained, gap, cooldown, variation;
    public const int CompanionDelay = 48;
    private int companionTicks, companionCooldown;

    public void Step(bool visible, bool attacking, Vector2 aim, Vector2 source, int direction, Vector2? companionAim = null)
    {
        if (!visible) { this = default; return; }
        if (Remaining > 0) Remaining--;
        if (cooldown > 0) cooldown--;
        if (companionCooldown > 0) companionCooldown--;
        // Manual input always wins. The clocks have independent windups
        // and share one lockout, so swapping sources cannot double fire.
        if (attacking) {
            companionTicks = gap = 0;
            if (sustained < Windup) sustained++;
            if (sustained < Windup || cooldown > 0) return;
        } else {
            if (gap < 20 && ++gap == 20) sustained = 0;
            if (companionAim is not Vector2 focus) { companionTicks = 0; return; }
            if (companionTicks < Windup) companionTicks++;
            if (companionTicks < Windup || companionCooldown > 0) return;
            aim = focus;
        }
        Vector2 fallback = new(direction == -1 ? -1 : 1, 0);
        Course = float.IsFinite(aim.LengthSquared()) && aim.LengthSquared() > .01f
            ? Vector2.Normalize(aim) : fallback;
        Facing = Math.Abs(Course.X) < .05f ? (int)fallback.X : Math.Sign(Course.X);
        Origin = source;
        Remaining = Duration;
        variation = (variation + 23) % 55;
        cooldown = 144 + variation;
        companionCooldown = cooldown + CompanionDelay;
    }
}

public readonly record struct WingBlade(Vector2 Grip, float Angle, float Scale, float Depth, float Light, int Index);
public readonly record struct Cut(Vector2 Grip, Vector2 Axis, float Tilt, float Opacity)
{
    public Vector2 Tip => Grip + Axis * 56f;
}
// The flash, the time during which it takes over the apparition's pose,
// and the faint tint during immunity are separate. Advance only on game ticks.
public readonly record struct DodgeFade(int Age, int Duration)
{
    public const int Tail=6, Takeover=16;
    public static int Protection(bool extended) => extended ? 120 : 80;
    public static DodgeFade Start(bool extended) => new(0, Protection(extended)+Tail);
    public bool Active => Age<Duration;
    public int ActionLeft => Active ? Math.Max(0,Takeover-Age) : 0;
    public int FocusLeft => Active ? Math.Max(0,ZenithMotion.BlinkTicks-Age) : 0;
    public DodgeFade Next() => Age+1<Duration ? this with { Age=Age+1 } : default;
    internal static float FocusOpacity(int age) => age<4 ? 1-ZenithMotion.Ease(age/4f)
        : ZenithMotion.Ease((age-6f)/(ZenithMotion.BlinkTicks-6f));
    public float Opacity {
        get {
            if (!Active) return 1;
            // Keep the fast four-tick disappearance. Return most of the
            // outline in 0.4 s, then let the last cool glint fade out.
            float focus=FocusOpacity(Age);
            if (Age<4) return focus;
            return .82f*focus
                +.08f*ZenithMotion.Ease((Age-Takeover)/(float)(Duration-Takeover))
                +.10f*ZenithMotion.Ease((Age-Duration+16f)/16f);
        }
    }
}

public static class ZenithMotion
{
    public const int ParryTicks = 40, EchoSteps = 60, BlinkTicks = 24;
    public const int BladeTicks = 22;
    public static int AdvanceBlade(int current, bool surge) =>
        Math.Clamp(current + (surge ? 1 : -1), 0, BladeTicks);

    // The visual variants change the approach angle, not the damage or reach.
    private static readonly float[] Slants = {
        -.085f, -.59f, .56f, -.24f, .84f, -.94f, .03f, .42f,
        -.52f, .19f, -.76f, .7f, -.36f, -.12f, .33f
    };
    public static int Crossing(int style)
    {
        int second = (style + 1) % 15;
        while (Math.Abs(Slants[style] + Slants[second]) < .58f) second = (second + 1) % 15;
        return second;
    }
    public static float Ease(float t) { t = Math.Clamp(t, 0, 1); return t * t * (3f - 2f * t); }

    // Perspective in player coordinates. Each rank has a near blade and a
    // second, slightly shorter blade across the ring. Y grows downwards.
    public static float Aperture(WingMotion m)
    {
        float rise = Ease(m.LiftAge / 12f);
        float close = 1 - Ease((m.LiftAge - 19f) / 18f);
        return Math.Max(Ease(m.Cast), Math.Max(rise * close, Ease(m.VerticalTicks / 12f)));
    }
    public static float Side(WingMotion m) => MathF.Sin(m.Facing * MathHelper.PiOver2);
    public static Vector2 HaloOffset(WingMotion m, float carrier)
    {
        float behind = MathHelper.Lerp(10f, 7.5f, carrier);
        return new Vector2(-Side(m) * behind * (1 - Aperture(m)), 0);
    }
    public static int HaloFrame(WingMotion m)
    {
        float face = MathF.Abs(Side(m)) * (1f - Aperture(m));
        return (int)MathF.Round((1 - face) * 7);
    }
    // Blend both the grip radius and blade length. Full expansion always
    // shares the same spell and takeoff geometry on either carrier.
    public static float Compact(WingMotion m, float playerMount) =>
        playerMount * (1 - Aperture(m));
    public static void Wings(Span<WingBlade> slots, WingMotion m, float time, Vector2 anchor, float playerMount = 0f) =>
        Wings(slots,m,time,anchor,playerMount,3);

    internal static void Wings(Span<WingBlade> slots, WingMotion m, float time, Vector2 anchor,
        float playerMount, int pairs)
    {
        float face = Side(m);
        float open = Aperture(m);
        float cast = Ease(m.Cast);
        float travel = Ease(m.Run * 1.18f);
        float air = Ease(m.Air);
        float feather = Ease(m.DescentTicks / 10f);
        float rackSize = 1f - .18f * (playerMount * (1 - open));
        float fold = travel * (.73f + .27f * Math.Abs(face));
        // Both banks share three pitches. The idle and ascent poses do
        // not sample the descent wave at all.
        Span<float> pitches=stackalloc float[3];
        if (open>0) for(int rank=0;rank<3;rank++) {
            float pitch=48f-rank*39f;
            if (feather>0) {
                float glide=40f-rank*33f+1.65f*MathF.Sin(time*2.8f-rank*.63f);
                pitch=MathHelper.Lerp(pitch,glide,feather);
            }
            pitches[rank]=pitch;
        }
        // Both banks fan around the horizontal, never around the top socket.
        // The wider radial formation remains exclusive to spell amplification.
        for (int i = 0; i < 6; i++) {
            int rank = i % 3;
            int side = i < 3 ? 1 : -1;
            float far = side * face;  // positive when behind the nearer bank
            float bob = MathF.Sin(time * 2.45f - rank * .58f - .33f * far);
            float depth = (11f + 2.6f * rank) * far + rank * .1f;
            // Keep the broad outward fan on the camera side. Across the
            // halo the hilts project into the silhouette, so the real armor
            // and hair layers occlude them. No sword is hidden by a mask.
            float across = (far + 1f) * .5f;
            float restX = side * MathHelper.Lerp(12f + 9.1f * rank, 13.5f + 5.8f * rank, across);
            float restY = MathHelper.Lerp(17.5f - rank * 6.85f, 22.4f - rank * 4.8f, across)
                + air * (3.2f - rank * 2.8f);
            float stowedX = -face * (19f + rank * 6.4f) + side * 2.25f;
            float stowedY = 20f - rank * 5.4f - far * 2.8f;
            // The player's halo sits 33 px lower. Bring the near hilts up
            // along its rim and tuck the other bank behind the shoulder.
            // Blend the sockets during transfer. Retain the two depth planes.
            if (playerMount > 0) {
                float rootX = side * MathHelper.Lerp(11f + 2.6f * rank, 5.5f + 2.1f * rank, across);
                float rootY = MathHelper.Lerp(10f - 7.2f * rank, 6.4f - 4.3f * rank, across);
                restX = MathHelper.Lerp(restX, rootX, playerMount);
                restY = MathHelper.Lerp(restY, rootY + air * (1.6f - rank), playerMount);
                stowedX = MathHelper.Lerp(stowedX, -face * (12f + rank * 4.2f) + side * 2.25f, playerMount);
                stowedY = MathHelper.Lerp(stowedY, 8.5f - rank * 6.8f - far * 1.1f, playerMount);
            }
            var socket = new Vector3(MathHelper.Lerp(restX, stowedX, fold),
                MathHelper.Lerp(restY, stowedY, fold) + bob * .74f, depth);
            // Blade angles are measured from straight down. Limiting the top
            // pair below horizontal keeps the points away from the head.
            float restAngle = side * (MathHelper.Lerp(.26f + rank * .2444f, .21f + rank * .178f, across)
                + air * .13f);
            float flyAngle = -face * (.57f + rank * .322f + .112f * air - far * .024f);
            if (playerMount > 0) {
                float fan = MathHelper.Lerp(.35f + rank * .402f, .20f + rank * .275f, across);
                restAngle = MathHelper.Lerp(restAngle, side * (fan + .035f * air), playerMount);
                flyAngle = MathHelper.Lerp(flyAngle, -face * (.70f + rank * .334f + .04f * air - far * .048f), playerMount);
                // Crossing the center on a turn or sprint must stay below
                // the ring. This also keeps the polar interpolation continuous.
                socket.Y = MathF.Max(socket.Y, 2.5f - .42f * MathF.Abs(socket.X));
            }
            float sway = MathHelper.Lerp(1f, MathHelper.Lerp(side, -face, fold), playerMount);
            float slope = MathHelper.Lerp(restAngle, flyAngle, fold) + .011f * bob * sway;
            float span = MathHelper.Lerp(39f - across * 3f, 38f, fold);
            var tip = socket + new Vector3(MathF.Sin(slope) * span, MathF.Cos(slope) * span, depth * .28f);
            Vector2 grip = Project(socket);
            Vector2 axis = Project(tip) - grip;
            float size = Math.Clamp(axis.Length() / 40f, .78f, 1.08f);
            float angle = axis.ToRotation();
            // Polar interpolation keeps the hilts outside the halo even when
            // transitioning from the opposite side at running speed.
            if (open > 0) {
                // Feather the lower bank outward on descent. Preserve the
                // horizontal opening and keep the top socket clear.
                // Keep the two lower resting sockets. Only the target of
                // the second pair borrows the top pair's opening arc.
                // The physical index still drives timing, charge and hits.
                int target = pairs==2 && rank==1 ? 2 : rank;
                float pitch = MathHelper.ToRadians(pitches[target] + far * 2f);
                float ray = (side == 1 ? 0 : MathHelper.Pi) + side *
                    MathHelper.Lerp(pitch, (1 - target) * MathHelper.Pi / 3f, cast);
                // When taking off from a sprint, the opposite bank crosses
                // below the ring. Shortest-arc wrapping could pass overhead.
                float theta = grip.ToRotation();
                if (theta < -MathHelper.PiOver2) theta += MathHelper.TwoPi;
                if (angle < -MathHelper.PiOver2) angle += MathHelper.TwoPi;
                // The upper pair lifts first. No phase difference at either
                // endpoint, when the focus opens or when only one pair exists.
                float phase=WingPhase(open,target,cast,pairs);
                float length = MathHelper.Lerp(grip.Length(), 18f, phase);
                grip = MathHelper.Lerp(theta, ray, phase).ToRotationVector2() * length;
                angle = MathHelper.Lerp(angle, ray, phase);
                size = MathHelper.Lerp(size, 1f - across * .09f * (1f - cast), phase);
            }
            float light = MathHelper.Lerp(.84f - far * .14f, .96f, open);
            if (m.Departure > 0 && cast < .05f) {
                float away = m.Away(i);
                if (away > 0) {
                    grip += angle.ToRotationVector2() * (away * 9f);
                    light *= 1 - away;
                }
            }
            var blade = new WingBlade(anchor + grip * rackSize, angle, size * rackSize, depth, light, i);
            int j = i;
            while (j > 0 && slots[j-1].Depth < depth) { slots[j] = slots[j-1]; j--; }
            slots[j] = blade;
        }
    }
    internal static float WingPhase(float open,int row,float cast,int pairs)=>
        pairs<=1?open:open+.30f*(row-1)*(1-cast)*open*(1-open);
    private static Vector2 Project(Vector3 v) => new Vector2(v.X, v.Y - v.Z * .035f) * (210f / (210f + v.Z));

    // Only compress empty entry and exit space. Sweep() remains authoritative
    // over the complete 24..36 damage window, including its boundary speeds.
    public static Cut VisibleCut(float step, int variant)
    {
        float d = Math.Abs(step - 30) - 6;
        if (d <= 0) return Sweep(step, variant);
        float shaped = 6 + .245f * d + 1.51f * (1 - MathF.Exp(-d / 2f));
        var cut = Sweep(30 + MathF.CopySign(shaped, step - 30), variant);
        return cut with { Opacity = Ease(Math.Min(step, EchoSteps - step) / 8f) };
    }

    private static int SweepStyle(int variant) => (variant & int.MaxValue) % Slants.Length;
    internal static int SweepTurn(int variant) => (SweepStyle(variant) & 1) == 0 ? 1 : -1;

    // One velocity turn per half-tick. Anchor the middle of the cutting edge
    // at the aim point at t=30, then derive both wrist and hit segment from it.
    public static Cut Sweep(float step, int variant)
    {
        int style = SweepStyle(variant);
        float curvature = SweepTurn(variant);
        float slant = Slants[style];
        float turnStep = .006f + (style % 4) * .003f;
        float phase = (step - 30f) * turnStep;
        float radius = (12f + (style % 3) * .82f) / turnStep;
        var edge = new Vector2(MathF.Sin(phase), curvature * (1f - MathF.Cos(phase))) * radius;
        edge = edge.RotatedBy(slant);
        Vector2 axis = (slant + curvature * phase).ToRotationVector2();
        float opacity = Math.Clamp(Math.Min(step, EchoSteps - step) / 12f, 0f, 1f);
        return new Cut(edge - axis * 26f, axis, .17f + .18f * axis.Y, opacity);
    }
}
