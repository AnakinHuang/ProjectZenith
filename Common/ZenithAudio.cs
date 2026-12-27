using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

internal enum ZenithCue
{
    Guard, Dodge, SolarDash, VortexDash, PhaseIn, PhaseOut, CrossWall,
    Charge, FullCharge, ToMana, ToLife, Lock, StealthLock, Dragon
}

// Local feedback only. The event comes from a successful action or a change
// in the owner's state. Neither rendering nor replicated effects play sounds.
public sealed class ZenithAudio : ModPlayer
{
    private ulong[] next;
    public override void OnEnterWorld() => next = null;
    public override void UpdateDead() => next = null;

    internal static ZenithCue? Target(bool acquired, bool enhanced, bool wasEnhanced) =>
        acquired ? (enhanced ? ZenithCue.StealthLock : ZenithCue.Lock) :
        enhanced && !wasEnhanced ? ZenithCue.StealthLock : null;

    internal static void Play(Player player, ZenithCue cue, int stage = 0)
    {
        if (Main.dedServ || Main.gameMenu || !player.active || player.dead ||
            player.whoAmI != Main.myPlayer || !ReferenceEquals(player, Main.LocalPlayer)) return;
        var settings = ModContent.GetInstance<VortexDisplay>();
        if (settings == null || settings.AbilityVolume <= 0 ||
            !settings.LockSounds && cue is ZenithCue.Lock or ZenithCue.StealthLock) return;
        if (!player.GetModPlayer<ZenithAudio>().Admit(cue, Main.GameUpdateCount)) return;
        var (lead, accent) = Mix(cue, stage);
        float gain = settings.AbilityVolume / 100f;
        SoundEngine.PlaySound(lead.Style(gain), player.Center);
        if (accent is { } layer) SoundEngine.PlaySound(layer.Style(gain), player.Center);
    }

    // Keep independent clocks. A dash must not mask a wall crossing, nor a
    // normal target acquisition its upgrade to a stealth strike.
    internal bool Admit(ZenithCue cue, ulong now)
    {
        next ??= new ulong[(int)ZenithCue.Dragon + 1];
        if (now < next[(int)cue]) return false;
        uint ticks = cue switch {
            ZenithCue.Lock => 30,
            ZenithCue.StealthLock => 24,
            ZenithCue.Dragon => 90,
            ZenithCue.Charge => 4,
            ZenithCue.FullCharge => 30,
            _ => 8
        };
        next[(int)cue] = now + ticks;
        if (cue == ZenithCue.StealthLock) next[(int)ZenithCue.Lock] = now + 30;
        return true;
    }

    // Different identifiers keep a cue from replacing the same sound played
    // by vanilla, a held weapon, or another mod. All layers are one-shots.
    internal readonly record struct Layer(SoundStyle Voice, string Id, float Gain, float Pitch)
    {
        internal SoundStyle Style(float volume) => Voice with {
            Identifier = Id, Volume = Gain * volume, PitchVariance = 0f, Pitch = Pitch,
            MaxInstances = 1, PlayOnlyIfFocused = true
        };
    }

    internal static (Layer Lead, Layer? Accent) Mix(ZenithCue cue, int stage) => cue switch {
        // Metal contact with a short glass overtone. Dodging has no impact.
        ZenithCue.Guard => (new(SoundID.Tink, "PZ.Guard", .57f, -.32f),
            new(SoundID.DD2_WitherBeastCrystalImpact, "PZ.Guard.Glass", .33f, .14f)),
        ZenithCue.Dodge => (new(SoundID.DD2_GhastlyGlaivePierce, "PZ.Dodge", .52f, .24f),
            new(SoundID.ShimmerWeak1, "PZ.Dodge.Light", .31f, .34f)),
        ZenithCue.SolarDash => (new(SoundID.DD2_MonkStaffSwing, "PZ.Solar", .58f, -.27f),
            new(SoundID.DD2_BetsyFireballShot, "PZ.Solar.Fire", .27f, .12f)),
        ZenithCue.VortexDash => (new(SoundID.DD2_SonicBoomBladeSlash, "PZ.Vortex", .56f, .28f), null),
        ZenithCue.PhaseIn => (new(SoundID.ShimmerWeak2, "PZ.Phase", .52f, -.31f), null),
        ZenithCue.PhaseOut => (new(SoundID.ShimmerWeak2, "PZ.Phase", .43f, .32f), null),
        ZenithCue.CrossWall => (new(SoundID.DD2_EtherianPortalSpawnEnemy, "PZ.Rift", .47f, .33f),
            new(SoundID.DD2_LightningAuraZap, "PZ.Rift.Spark", .28f, -.16f)),
        // The first three amplifier stages climb. The fourth adds a resonant tail.
        ZenithCue.Charge => (new(SoundID.Item4, "PZ.Charge", .35f, -.35f + .19f * Math.Clamp(stage, 1, 3)), null),
        ZenithCue.FullCharge => (new(SoundID.Item4, "PZ.Charge", .49f, .47f),
            new(SoundID.DD2_WitherBeastAuraPulse, "PZ.Charge.Halo", .29f, .14f)),
        ZenithCue.ToMana => (new(SoundID.Drip, "PZ.Mana", .50f, .34f),
            new(SoundID.ShimmerWeak1, "PZ.Mana.Flow", .30f, .17f)),
        ZenithCue.ToLife => (new(SoundID.Drip, "PZ.Life", .45f, -.20f),
            new(SoundID.DD2_DarkMageHealImpact, "PZ.Life.Flow", .39f, .09f)),
        ZenithCue.Lock => (new(SoundID.Mech, "PZ.Target", .26f, .36f), null),
        ZenithCue.StealthLock => (new(SoundID.Mech, "PZ.Target", .33f, .58f),
            new(SoundID.Item35, "PZ.Target.Gold", .23f, .32f)),
        ZenithCue.Dragon => (new(SoundID.DD2_WyvernDiveDown, "PZ.Dragon", .46f, -.26f),
            new(SoundID.DD2_BetsySummon, "PZ.Dragon.Call", .31f, .22f)),
        _ => throw new ArgumentOutOfRangeException(nameof(cue))
    };
}
