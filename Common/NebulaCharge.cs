using System;
using Terraria;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

// One clock per player. Hits refresh a window, never award energy
// directly. Extra updates, mana payments and rendering cannot add ticks.
public struct NebulaCharge
{
    // Keep the presentation pulse independent of the server's resource clock.
    public static int Period => Tuning.Gear.MagicTicks;
    public static int Grace => Tuning.Gear.MagicGrace;
    public static int Decay => Tuning.Gear.MagicDecay;
    private static int Ceiling => Ascent.Amp(Ascent.Rank);
    public static int Max => (Ceiling==4?6:Math.Max(1,Ceiling))*Period;
    private int manaFraction;
    private int halfUnits, hot;
    private bool pendingHit;
    public int Energy => halfUnits / 2;
    internal void ConfirmHit() => pendingHit = true;
    public int Rest { get; private set; }
    public int Stage => Ceiling==4 && Energy>=Max ? 4 : Math.Min(Math.Min(3,Ceiling),Energy/Period);
    public float Ink => Ceiling<4 ? 0f : Math.Clamp((halfUnits - Max) / (float)Max, 0f, 1f);
    // Six segments use the old resource clock. The final three form one continuous stroke.
    private int decayRemainder;
    public float Damage => 1f+(Tuning.Gear.MagicBase + (Tuning.Gear.MagicMax-Tuning.Gear.MagicBase) *
        (Stage switch { 1=>.2f, 2=>.6f, >=3=>1f, _=>0f }))/100f;
    public float Size => SizeAt(Stage);
    internal static float SizeAt(int stage)
    {
        var gear = Tuning.Gear;
        float bonus = stage == 4 ? Math.Max(gear.SizeMax,gear.PrismSize)
            : gear.SizeBase + stage*(gear.SizeMax-gear.SizeBase)/3f;
        return 1f + bonus/100f;
    }
    public bool Casting { get; private set; }
    private bool pulse;
    internal void Begin() => pulse = true;

    public static bool IsSpell(Item i) => CombatAffinity.Weapon(i) == Affinity.Nebula;

    internal static bool UsingSpell(Player p) =>
        !p.noItems && !p.CCed && (p.itemAnimation > 0 || p.HeldItem.channel && p.channel && p.controlUseItem)
        && IsSpell(p.HeldItem);

    // Vanilla boosters have already applied their own levels this tick. Top up
    // each resource separately, without changing a picked-up buff or its timer.
    internal (int life, int mana) Recovery(Player p, bool full)
    {
        if (Stage == 0 || !full || !p.active || p.dead || !IsSpell(p.HeldItem))
            return default;
        return (Math.Max(0, Tuning.Gear.MagicHP*Stage - 3*p.nebulaLevelLife),
                Math.Max(0, Tuning.Gear.MagicMP*Stage - 10*p.nebulaLevelMana));
    }

    internal void ApplyRecovery(Player p, bool full)
    {
        var (life, mana) = Recovery(p, full);
        // Standard regeneration, in half-HP/sec. Damage over time, regen
        // restrictions and the life cap remain under the game's control.
        p.lifeRegen += life * 2;
        // Like Mana Nebula this works while channeling. Keep our own fraction
        // so the normal regen delay and real booster counter remain untouched.
        if (mana == 0 || p.statMana >= p.statManaMax2) {
            manaFraction = 0;
            return;
        }
        manaFraction += mana;
        if (manaFraction >= 60) {
            p.statMana=Math.Min(p.statManaMax2,p.statMana+manaFraction/60);
            manaFraction = p.statMana == p.statManaMax2 ? 0 : manaFraction%60;
        }
    }

    internal void Update(Player p, bool full)
    {
        if (!full || !p.active || p.dead) { this = default; return; }
        bool fired = pulse && !p.CCed && !p.noItems && IsSpell(p.HeldItem);
        bool spell = IsSpell(p.HeldItem);
        if (!spell) hot = 0;
        int before = Stage;
        Step(fired || UsingSpell(p), pendingHit && spell);
        int after = Stage;
        if (after > before)
            ZenithAudio.Play(p, after == Ceiling ? ZenithCue.FullCharge : ZenithCue.Charge, after);
    }

    // Count half-ticks exactly. Neither high hit rates nor extraUpdates
    // can advance this clock. A hit refreshes the same one-second window.
    public void Step(bool active, bool hit = false)
    {
        pulse = pendingHit = false;
        Casting = active;
        halfUnits=Math.Min(halfUnits,Max*2);
        if (hit) hot = Grace;
        bool confirmed = hot > 0;
        if (confirmed) hot--;
        if (active && confirmed) {
            Rest = decayRemainder = 0;
            halfUnits = Math.Min(Max * 2, halfUnits + 2);
            return;
        }
        int floor = active ? Period * 2 : 0;
        if (halfUnits <= floor) {
            Rest = 0;
            if (active && halfUnits < floor) halfUnits++;
            return;
        }
        // Lost contact while still casting has already used its grace.
        // On release, keep the accepted 60 + 30/60/90 decay timeline.
        if (active) Rest = Math.Max(Rest, Grace - 1);
        if (Ceiling==4 && halfUnits > Max) {
            if (++Rest <= Grace) return;
            // Erase at a constant path speed, even when Period is not divisible by Decay.
            decayRemainder += 2 * Period;
            halfUnits = Math.Max(Max, halfUnits - decayRemainder / Decay);
            decayRemainder %= Decay;
            if (halfUnits == Max) Rest = Grace;
            return;
        }
        if (++Rest >= Grace + Decay) {
            halfUnits = Math.Max(floor, halfUnits - Period * 2);
            Rest = halfUnits == floor ? 0 : Grace;
        }
    }
}
