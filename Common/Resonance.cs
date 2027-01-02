using System;

namespace ProjectZenith.Common;

// One instance per player. Only the player taking the hit spends a layer.
// Non-owners receive a visual snapshot, never a damage value.
public sealed class Resonance
{
    public const int MaxLayers = 3;
    private int capacity=3;
    private bool canDodge=true;
    private bool Saturated => Layers>=capacity && !canDodge;
    internal void Limit(int rank) {
        capacity=Ascent.Shields(rank);
        canDodge=rank>=5;
        if (!canDodge) DodgeReady=false;
        Layers=Math.Min(capacity,Layers);
        if (Saturated) Meter=0;
    }
    public static int LayerTicks => Tuning.Gear.WardTicks;
    public static int DodgeTicks => Tuning.Gear.DodgeSeconds * 60;
    public bool DodgeReady { get; private set; }
    public int Cooldown { get; private set; }
    public int Charge => DodgeReady ? MaxLayers + 1 : Layers;
    public int DodgeWait => DodgeReady ? 0 :
        Math.Max(Cooldown, (MaxLayers + 1 - Layers) * LayerTicks - Meter);
    // Show the last 30% of a charge (at most 0.75 s at normal speed).
    // The fourth socket cannot anticipate a dodge until BOTH clocks permit it.
    public static int BloomWindow => Math.Clamp((LayerTicks*3+9)/10,1,45);
    public int BloomTicks {
        get {
            if (Saturated) return 0;
            int left=Layers<MaxLayers ? LayerTicks-Meter : DodgeWait;
            return !DodgeReady && left>0 && left<=BloomWindow ? left : 0;
        }
    }
    public static float Bloom(int ticks) => ticks<=0 ? 0f :
        .98f*ZenithMotion.Ease(1f-ticks/(float)BloomWindow);

    public int Layers { get; private set; }
    public int Meter { get; private set; }
    public int CompanionHits { get; private set; }
    public int Swings { get; private set; }
    private ulong lastSwing = ulong.MaxValue, lastCompanion = ulong.MaxValue;
    public static int BladeDelay => Tuning.Gear.BladeWait;
    public static int ChannelBladeDelay => Tuning.Gear.BladeChannel;
    public static int OtherDelay => Tuning.Gear.OtherWait;
    public static int ChannelOtherDelay => Tuning.Gear.OtherChannel;
    public static int CompanionDelay => Tuning.Gear.CompanionWait;
    private ulong nextWeapon, nextCompanion, nextZenith;
    private int partialItem;
    // A world change starts with empty sockets. Unequipping and dying
    // still use Step, which preserves the existing dodge cooldown.
    internal void ResetSession()
    {
        Layers = Meter = Cooldown = 0;
        DodgeReady = false;
        ResetEchoes();
    }

    public void ResetEchoes()
    {
        Swings = CompanionHits = partialItem = 0;
        lastSwing = lastCompanion = ulong.MaxValue;
        nextWeapon = nextCompanion = nextZenith = 0;
    }
    public float Multiplier => Layers switch { 3 => (100-Tuning.Gear.WardHigh)/100f, 1 or 2 => (100-Tuning.Gear.WardLow)/100f, _ => 1f };

    public void Step(bool equipped, bool alive) => Step(equipped, alive, 1, 1);

    internal void Step(bool equipped, bool alive, int layerTicks, int cooldownTicks)
    {
        if (!alive) ResetEchoes();
        else if (!equipped) Swings = CompanionHits = partialItem = 0;
        // The cooldown is time, not charge. Swapping gear cannot cancel it.
        if (Cooldown > 0) Cooldown=Math.Max(0,Cooldown-cooldownTicks);
        if (!alive) { Layers = Meter = 0; DodgeReady = false; return; }
        if (!equipped) return;
        for(int i=0;i<layerTicks && !Saturated && !DodgeReady;i++){
            Meter=Math.Min(Meter,LayerTicks);
            if (++Meter < LayerTicks) continue;
            if (Layers < MaxLayers) Layers++;
            else if (Cooldown == 0) DodgeReady = true;
            else { Meter = LayerTicks; return; }
            Meter = 0;
        }
    }

    public void StealthHit()
    {
        if (DodgeReady || Saturated) return;
        Cooldown = Math.Max(0,Cooldown-Tuning.Gear.DodgeAdvance);
        Meter += Math.Min(Tuning.Gear.WardAdvance,LayerTicks);
        if (Meter < LayerTicks) return;
        if (Layers < MaxLayers) { Layers++; Meter-=LayerTicks; }
        else if (Cooldown==0) { DodgeReady=true; Meter=0; }
        else Meter=LayerTicks;
    }

    public bool Dodge()
    {
        if (!DodgeReady) return false;
        DodgeReady = false;
        Meter = 0;
        Cooldown = DodgeTicks;
        return true;
    }

    public bool Block()
    {
        if (Layers <= 0 || DodgeReady) return false;
        // Progress toward a fourth layer is never spent as a free basic shield.
        if (Layers == MaxLayers) Meter = 0;
        Layers--;
        return true;
    }

    // One shared lock for manual weapons. A blocked animation or hit may
    // not pre-pay the next attack. Unbound starts on the first active
    // tick. Short pauses or switching items cannot reset its interval.
    public static int SigilPeriod => Terraria.ModLoader.ModLoader.HasMod("CalamityMod") ?
        Tuning.Gear.CalSigilInterval : Tuning.Gear.SigilInterval;
    // Class attack speed only. Excludes the sigil's own use multiplier and
    // extra shots/updates. A 50% speed bonus earns half the allowed reduction.
    public static int Hasted(int ticks,float speed)
    {
        if(!float.IsFinite(speed)||speed<=1f)return ticks;
        float bonus=speed-1f,cap=Tuning.Gear.HasteLimit/100f;
        float benefit=cap*(bonus/(.5f+bonus));
        return Math.Max((int)MathF.Ceiling(ticks*(1f-cap)),(int)MathF.Round(ticks*(1f-benefit)));
    }
    public bool Begin(EchoSource source, ulong tick, int item = 0, bool channelHit = false,
        bool seal=false,float speed=1f)
    {
        if (Ascent.Rank<3) return false;
        if (Ascent.Rank<11 && source==EchoSource.Zenith) source=EchoSource.Blade;
        if (Ascent.Rank<4 && source!=EchoSource.Blade) return false;
        if (source is EchoSource.None or EchoSource.Return || tick == lastSwing) return false;
        if (source == EchoSource.Zenith) {
            if (channelHit || tick < nextZenith) return false;
            nextZenith = tick + (ulong)ZenithRelease.PulsePeriod;
            lastSwing = tick;
            Swings = partialItem = 0;
            return true;
        }
        if (tick < nextWeapon) return false;
        lastSwing = tick;
        bool blade = source == EchoSource.Blade;
        if (!seal && !blade && !channelHit && (Swings == 0 || partialItem != item)) {
            partialItem = item;
            Swings = 1;
            return false;
        }
        Swings = partialItem = 0;
        int delay=seal?SigilPeriod:channelHit ? (blade ? ChannelBladeDelay : ChannelOtherDelay)
                                              : (blade ? BladeDelay : OtherDelay);
        nextWeapon = tick + (ulong)Hasted(delay,speed);
        return true;
    }

    public bool Companion(ulong tick)
    {
        if (Ascent.Rank<4) return false;
        if (tick == lastCompanion || tick < nextCompanion) return false;
        lastCompanion = tick;
        CompanionHits ^= 1;
        if (CompanionHits != 0) return false;
        nextCompanion = tick + (ulong)CompanionDelay;
        return true;
    }

    public static int Life(int before) => (int)Math.Min(int.MaxValue,
        (long)before + Tuning.Gear.Life + (long)before*Tuning.Gear.LifeRate/100);
    public static int EchoDamage(int damage, EchoSource kind)
    {
        int percent = kind switch { EchoSource.Zenith => Tuning.Gear.ZenithScale,
            EchoSource.Blade => Tuning.Gear.BladeScale,
            EchoSource.Return => Tuning.Gear.ReturnScale, _ => Tuning.Gear.OtherScale };
        return (int)Math.Clamp((long)damage * percent / 100, 1, int.MaxValue);
    }
}
