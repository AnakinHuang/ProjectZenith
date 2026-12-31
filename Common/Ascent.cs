using System;
using Terraria;
using Terraria.ModLoader;
using ProjectZenith.Items;

namespace ProjectZenith.Common;

// 1..6 conventional progression, 7..10 optional post-Moon refinements.
// 11 deliberately keeps the original item IDs and the user's v1.4 preset.
internal static class Ascent
{
    internal const int Final = 11;
    internal static int PairCount(int r) => r switch { <=1 => 0, <=3 => 1, <=5 => 2, _ => 3 };
    internal static int Amp(int r) => r switch { <=1=>0, <=3=>1, 4=>2, <=6=>3, _=>4 };
    internal static int Well(int r) => r switch { <4=>0, 4=>3, 5=>6, 6=>8, _=>10 };
    internal static int Segments(int r) => r switch { <5=>0,5=>3,6=>5,_=>7 };
    internal static int Shields(int r) => Math.Clamp(r-1,0,3);
    internal static float Range(int r) => r switch {1=>0f,2=>.125f,3=>.2f,4=>1f/3,5 or 6=>.5f,_=>1f};
    internal static int Veil(int r) => r switch {4=>240,5=>480,6=>720,_=>0};
    internal static int Wall(int r) => r switch {<5=>0,5=>4,6=>8,_=>16};
    internal static float Reach(int r,bool rift) => rift
        ? r switch { <4=>0,4=>15/31.5f,5=>20/31.5f,6=>25/31.5f,_=>1 }
        : r switch { 1=>0,2=>.2f,3=>1/3f,4=>14/30f,5=>.6f,6=>.8f,_=>1 };
    internal static GearProfile At(int r) => r is >0 and <Final ? Levels[r] : Tuning.Endgame;
    internal static readonly GearProfile[] Levels = {
        null,
        new() {
            HelmArmor=3, PlateArmor=4, LegArmor=3, HelmPower=0, PlatePower=1,
            LegPower=0, SetPower=2, HelmCrit=0, PlateCrit=0, LegCrit=0,
            Life=0, LifeRate=0, Stride=0, Acceleration=0, WardTicks=480,
            WardLow=0, WardHigh=0, DodgeSeconds=60, BladeScale=0, ZenithScale=0,
            ReturnScale=0, OtherScale=0, BladeWait=60, BladeChannel=24, OtherWait=60,
            OtherChannel=40, CompanionWait=60, SwordBoost=0, SigilBoost=0, GauntletBonus=0,
            HasteLimit=0, ZenithRecovery=0, MeleeSpeed=0, MeleeSize=0, Impact=0,
            DashWait=60, SunIFrames=0, RiftIFrames=0, RiftSeconds=10, AmmoSave=0,
            Mirror=0, PhaseMirror=0, PhasePower=0, PhaseCrit=0, PhaseVelocity=0,
            PhaseAggro=0, Mana=0, ManaSave=0, MagicBase=0, MagicMax=0,
            SizeBase=0, SizeMax=0, PrismSize=0, PrismCrit=0, CrimsonBottles=1,
            CrimsonDelay=0, AzureBottles=1, AzureDelay=15, MagicTicks=180, MagicGrace=60,
            MagicDecay=30, MagicHP=0, MagicMP=0, HelmMinions=0, SetMinions=0,
            LegSentries=0, SetSentries=0, WhipReach=0, WhipPower=0, DragonPower=0,
            MixedPower=0, RogueRange=1600, StealthRange=2200, Stealth=0, StealthRegen=0,
            RogueSpeed=0, StealthPower=0, WardAdvance=0, DodgeAdvance=0, Pulse=0,
            StealthPulse=0, Collapse=0, StealthCollapse=0, WellSeconds=10, WingSpeed=0,
            WingAcceleration=0, FlightTime=0, SoloTime=0, HoverBoost=50, BladeDamage=0,
            BladeTicks=60, HealCap=0
        },
        new() {
            HelmArmor=5, PlateArmor=8, LegArmor=5, HelmPower=1, PlatePower=1,
            LegPower=1, SetPower=3, HelmCrit=1, PlateCrit=0, LegCrit=1,
            Life=0, LifeRate=0, Stride=2, Acceleration=4, WardTicks=480,
            WardLow=12, WardHigh=12, DodgeSeconds=60, BladeScale=0, ZenithScale=0,
            ReturnScale=0, OtherScale=0, BladeWait=60, BladeChannel=24, OtherWait=60,
            OtherChannel=40, CompanionWait=60, SwordBoost=0, SigilBoost=0, GauntletBonus=0,
            HasteLimit=0, ZenithRecovery=0, MeleeSpeed=0, MeleeSize=5, Impact=0,
            DashWait=96, SunIFrames=0, RiftIFrames=0, RiftSeconds=10, AmmoSave=0,
            Mirror=0, PhaseMirror=0, PhasePower=0, PhaseCrit=0, PhaseVelocity=0,
            PhaseAggro=0, Mana=10, ManaSave=2, MagicBase=0, MagicMax=4,
            SizeBase=1, SizeMax=4, PrismSize=8, PrismCrit=0, CrimsonBottles=1,
            CrimsonDelay=0, AzureBottles=1, AzureDelay=15, MagicTicks=180, MagicGrace=60,
            MagicDecay=30, MagicHP=0, MagicMP=1, HelmMinions=0, SetMinions=0,
            LegSentries=0, SetSentries=0, WhipReach=3, WhipPower=15, DragonPower=0,
            MixedPower=0, RogueRange=1600, StealthRange=2200, Stealth=14, StealthRegen=2,
            RogueSpeed=2, StealthPower=2, WardAdvance=3, DodgeAdvance=5, Pulse=2,
            StealthPulse=4, Collapse=11, StealthCollapse=25, WellSeconds=10, WingSpeed=2,
            WingAcceleration=5, FlightTime=25, SoloTime=25, HoverBoost=50, BladeDamage=0,
            BladeTicks=60, HealCap=0
        },
        new() {
            HelmArmor=8, PlateArmor=12, LegArmor=8, HelmPower=1, PlatePower=2,
            LegPower=1, SetPower=5, HelmCrit=1, PlateCrit=2, LegCrit=1,
            Life=0, LifeRate=0, Stride=4, Acceleration=8, WardTicks=360,
            WardLow=16, WardHigh=16, DodgeSeconds=60, BladeScale=20, ZenithScale=20,
            ReturnScale=0, OtherScale=0, BladeWait=72, BladeChannel=72, OtherWait=60,
            OtherChannel=40, CompanionWait=60, SwordBoost=0, SigilBoost=0, GauntletBonus=0,
            HasteLimit=0, ZenithRecovery=0, MeleeSpeed=3, MeleeSize=10, Impact=30,
            DashWait=84, SunIFrames=0, RiftIFrames=0, RiftSeconds=10, AmmoSave=2,
            Mirror=15, PhaseMirror=0, PhasePower=0, PhaseCrit=0, PhaseVelocity=0,
            PhaseAggro=0, Mana=20, ManaSave=4, MagicBase=2, MagicMax=8,
            SizeBase=2, SizeMax=8, PrismSize=16, PrismCrit=0, CrimsonBottles=1,
            CrimsonDelay=0, AzureBottles=1, AzureDelay=15, MagicTicks=162, MagicGrace=60,
            MagicDecay=30, MagicHP=0, MagicMP=2, HelmMinions=0, SetMinions=1,
            LegSentries=0, SetSentries=0, WhipReach=6, WhipPower=22, DragonPower=0,
            MixedPower=0, RogueRange=1600, StealthRange=2200, Stealth=28, StealthRegen=4,
            RogueSpeed=4, StealthPower=4, WardAdvance=6, DodgeAdvance=10, Pulse=4,
            StealthPulse=8, Collapse=22, StealthCollapse=50, WellSeconds=10, WingSpeed=4,
            WingAcceleration=10, FlightTime=96, SoloTime=96, HoverBoost=50, BladeDamage=22,
            BladeTicks=240, HealCap=0
        },
        new() {
            HelmArmor=11, PlateArmor=15, LegArmor=11, HelmPower=2, PlatePower=3,
            LegPower=2, SetPower=5, HelmCrit=2, PlateCrit=2, LegCrit=2,
            Life=10, LifeRate=0, Stride=6, Acceleration=12, WardTicks=300,
            WardLow=18, WardHigh=28, DodgeSeconds=60, BladeScale=32, ZenithScale=32,
            ReturnScale=0, OtherScale=15, BladeWait=54, BladeChannel=54, OtherWait=90,
            OtherChannel=90, CompanionWait=120, SwordBoost=0, SigilBoost=0, GauntletBonus=0,
            HasteLimit=0, ZenithRecovery=0, MeleeSpeed=5, MeleeSize=15, Impact=55,
            DashWait=72, SunIFrames=4, RiftIFrames=6, RiftSeconds=10, AmmoSave=4,
            Mirror=20, PhaseMirror=25, PhasePower=4, PhaseCrit=2, PhaseVelocity=6,
            PhaseAggro=360, Mana=30, ManaSave=6, MagicBase=4, MagicMax=12,
            SizeBase=3, SizeMax=12, PrismSize=24, PrismCrit=0, CrimsonBottles=1,
            CrimsonDelay=0, AzureBottles=1, AzureDelay=30, MagicTicks=135, MagicGrace=60,
            MagicDecay=30, MagicHP=1, MagicMP=3, HelmMinions=0, SetMinions=1,
            LegSentries=1, SetSentries=0, WhipReach=9, WhipPower=30, DragonPower=0,
            MixedPower=10, RogueRange=1600, StealthRange=2200, Stealth=42, StealthRegen=6,
            RogueSpeed=6, StealthPower=6, WardAdvance=9, DodgeAdvance=15, Pulse=6,
            StealthPulse=12, Collapse=33, StealthCollapse=75, WellSeconds=10, WingSpeed=6,
            WingAcceleration=15, FlightTime=126, SoloTime=126, HoverBoost=50, BladeDamage=36,
            BladeTicks=108, HealCap=0
        },
        new() {
        HelmArmor=14, PlateArmor=18, LegArmor=14,
        HelmPower=2, PlatePower=4, LegPower=2, SetPower=7,
        HelmCrit=2, PlateCrit=4, LegCrit=2, Life=20, LifeRate=0,
        Stride=10, Acceleration=15, WardTicks=240, WardLow=22, WardHigh=34, DodgeSeconds=75,
        BladeScale=45, ZenithScale=45, ReturnScale=12, OtherScale=22,
        BladeWait=42, BladeChannel=42, OtherWait=72, OtherChannel=72, CompanionWait=99,
        SwordBoost=0, SigilBoost=0, GauntletBonus=0, HasteLimit=0, ZenithRecovery=0,
        MeleeSpeed=8, MeleeSize=20, Impact=85, DashWait=60, SunIFrames=7,
        RiftIFrames=10, RiftSeconds=10, AmmoSave=8, Mirror=30, PhaseMirror=35,
        PhasePower=8, PhaseCrit=4, PhaseVelocity=8, PhaseAggro=450,
        Mana=40, ManaSave=12, MagicBase=5, MagicMax=15, SizeBase=8, SizeMax=18,
        PrismSize=18, PrismCrit=0, CrimsonBottles=1, CrimsonDelay=0,
        AzureBottles=1, AzureDelay=25, MagicTicks=120, MagicGrace=60, MagicDecay=30,
        MagicHP=1, MagicMP=3, HelmMinions=1, SetMinions=1, LegSentries=1, SetSentries=0,
        WhipReach=10, WhipPower=40, DragonPower=40, MixedPower=20,
        RogueRange=1600, StealthRange=2200, Stealth=50, StealthRegen=8, RogueSpeed=6,
        StealthPower=8, WardAdvance=10, DodgeAdvance=20,
        Pulse=8, StealthPulse=16, Collapse=50, StealthCollapse=100, WellSeconds=12,
        WingSpeed=10, WingAcceleration=18, FlightTime=156, SoloTime=156, HoverBoost=68,
        BladeDamage=54, BladeTicks=96, HealCap=0
    },
        new() {
        HelmArmor=17, PlateArmor=22, LegArmor=17,
        HelmPower=3, PlatePower=4, LegPower=3, SetPower=8,
        HelmCrit=3, PlateCrit=4, LegCrit=3, Life=30, LifeRate=0,
        Stride=12, Acceleration=20, WardTicks=210, WardLow=25, WardHigh=40, DodgeSeconds=60,
        BladeScale=65, ZenithScale=65, ReturnScale=20, OtherScale=35,
        BladeWait=30, BladeChannel=30, OtherWait=54, OtherChannel=54, CompanionWait=81,
        SwordBoost=0, SigilBoost=0, GauntletBonus=0, HasteLimit=0, ZenithRecovery=0,
        MeleeSpeed=12, MeleeSize=25, Impact=120, DashWait=54, SunIFrames=10,
        RiftIFrames=15, RiftSeconds=7, AmmoSave=12, Mirror=40, PhaseMirror=48,
        PhasePower=12, PhaseCrit=6, PhaseVelocity=10, PhaseAggro=600,
        Mana=60, ManaSave=15, MagicBase=8, MagicMax=20, SizeBase=10, SizeMax=25,
        PrismSize=25, PrismCrit=0, CrimsonBottles=1, CrimsonDelay=0,
        AzureBottles=1, AzureDelay=20, MagicTicks=108, MagicGrace=60, MagicDecay=30,
        MagicHP=1, MagicMP=4, HelmMinions=1, SetMinions=2, LegSentries=1, SetSentries=0,
        WhipReach=15, WhipPower=50, DragonPower=65, MixedPower=30,
        RogueRange=1600, StealthRange=2200, Stealth=65, StealthRegen=10, RogueSpeed=8,
        StealthPower=12, WardAdvance=15, DodgeAdvance=30,
        Pulse=10, StealthPulse=20, Collapse=65, StealthCollapse=140, WellSeconds=15,
        WingSpeed=12, WingAcceleration=25, FlightTime=198, SoloTime=198, HoverBoost=80,
        BladeDamage=75, BladeTicks=66, HealCap=0
    },
        new() {
            HelmArmor=23, PlateArmor=32, LegArmor=23, HelmPower=5, PlatePower=8,
            LegPower=5, SetPower=12, HelmCrit=5, PlateCrit=4, LegCrit=5,
            Life=45, LifeRate=5, Stride=10, Acceleration=20, WardTicks=150,
            WardLow=28, WardHigh=44, DodgeSeconds=50, BladeScale=95, ZenithScale=95,
            ReturnScale=30, OtherScale=55, BladeWait=12, BladeChannel=12, OtherWait=30,
            OtherChannel=30, CompanionWait=45, SwordBoost=0, SigilBoost=0, GauntletBonus=0,
            HasteLimit=0, ZenithRecovery=0, MeleeSpeed=16, MeleeSize=35, Impact=165,
            DashWait=36, SunIFrames=16, RiftIFrames=22, RiftSeconds=4, AmmoSave=12,
            Mirror=50, PhaseMirror=65, PhasePower=12, PhaseCrit=6, PhaseVelocity=10,
            PhaseAggro=600, Mana=80, ManaSave=20, MagicBase=12, MagicMax=20,
            SizeBase=5, SizeMax=20, PrismSize=40, PrismCrit=5, CrimsonBottles=1,
            CrimsonDelay=0, AzureBottles=1, AzureDelay=15, MagicTicks=90, MagicGrace=60,
            MagicDecay=30, MagicHP=1, MagicMP=5, HelmMinions=2, SetMinions=3,
            LegSentries=1, SetSentries=1, WhipReach=15, WhipPower=75, DragonPower=90,
            MixedPower=50, RogueRange=1600, StealthRange=2200, Stealth=70, StealthRegen=10,
            RogueSpeed=10, StealthPower=10, WardAdvance=15, DodgeAdvance=25, Pulse=10,
            StealthPulse=20, Collapse=55, StealthCollapse=125, WellSeconds=30, WingSpeed=10,
            WingAcceleration=25, FlightTime=390, SoloTime=390, HoverBoost=100, BladeDamage=100,
            BladeTicks=60, HealCap=6
        },
        new() {
            HelmArmor=28, PlateArmor=38, LegArmor=28, HelmPower=9, PlatePower=10,
            LegPower=8, SetPower=18, HelmCrit=7, PlateCrit=6, LegCrit=7,
            Life=65, LifeRate=10, Stride=12, Acceleration=24, WardTicks=150,
            WardLow=31, WardHigh=48, DodgeSeconds=45, BladeScale=120, ZenithScale=120,
            ReturnScale=38, OtherScale=75, BladeWait=12, BladeChannel=12, OtherWait=30,
            OtherChannel=30, CompanionWait=45, SwordBoost=0, SigilBoost=0, GauntletBonus=0,
            HasteLimit=0, ZenithRecovery=0, MeleeSpeed=20, MeleeSize=35, Impact=210,
            DashWait=36, SunIFrames=16, RiftIFrames=22, RiftSeconds=4, AmmoSave=15,
            Mirror=50, PhaseMirror=65, PhasePower=15, PhaseCrit=7, PhaseVelocity=12,
            PhaseAggro=720, Mana=120, ManaSave=24, MagicBase=15, MagicMax=24,
            SizeBase=6, SizeMax=24, PrismSize=48, PrismCrit=5, CrimsonBottles=1,
            CrimsonDelay=0, AzureBottles=1, AzureDelay=15, MagicTicks=90, MagicGrace=60,
            MagicDecay=30, MagicHP=2, MagicMP=6, HelmMinions=2, SetMinions=5,
            LegSentries=1, SetSentries=2, WhipReach=18, WhipPower=75, DragonPower=110,
            MixedPower=50, RogueRange=1600, StealthRange=2200, Stealth=84, StealthRegen=12,
            RogueSpeed=12, StealthPower=12, WardAdvance=18, DodgeAdvance=30, Pulse=12,
            StealthPulse=24, Collapse=66, StealthCollapse=150, WellSeconds=30, WingSpeed=12,
            WingAcceleration=30, FlightTime=390, SoloTime=390, HoverBoost=100, BladeDamage=120,
            BladeTicks=60, HealCap=10
        },
        new() {
            HelmArmor=36, PlateArmor=48, LegArmor=36, HelmPower=13, PlatePower=15,
            LegPower=12, SetPower=25, HelmCrit=9, PlateCrit=10, LegCrit=9,
            Life=90, LifeRate=15, Stride=14, Acceleration=28, WardTicks=150,
            WardLow=34, WardHigh=54, DodgeSeconds=40, BladeScale=150, ZenithScale=150,
            ReturnScale=50, OtherScale=100, BladeWait=12, BladeChannel=12, OtherWait=30,
            OtherChannel=30, CompanionWait=45, SwordBoost=0, SigilBoost=0, GauntletBonus=0,
            HasteLimit=0, ZenithRecovery=0, MeleeSpeed=25, MeleeSize=35, Impact=270,
            DashWait=36, SunIFrames=16, RiftIFrames=22, RiftSeconds=4, AmmoSave=18,
            Mirror=50, PhaseMirror=65, PhasePower=18, PhaseCrit=9, PhaseVelocity=14,
            PhaseAggro=840, Mana=180, ManaSave=28, MagicBase=18, MagicMax=28,
            SizeBase=7, SizeMax=28, PrismSize=56, PrismCrit=5, CrimsonBottles=1,
            CrimsonDelay=0, AzureBottles=1, AzureDelay=15, MagicTicks=90, MagicGrace=60,
            MagicDecay=30, MagicHP=2, MagicMP=7, HelmMinions=3, SetMinions=6,
            LegSentries=2, SetSentries=2, WhipReach=21, WhipPower=75, DragonPower=145,
            MixedPower=50, RogueRange=1600, StealthRange=2200, Stealth=98, StealthRegen=14,
            RogueSpeed=14, StealthPower=14, WardAdvance=21, DodgeAdvance=35, Pulse=14,
            StealthPulse=28, Collapse=77, StealthCollapse=175, WellSeconds=30, WingSpeed=14,
            WingAcceleration=35, FlightTime=390, SoloTime=390, HoverBoost=100, BladeDamage=145,
            BladeTicks=60, HealCap=14
        },
        new() {
            HelmArmor=45, PlateArmor=62, LegArmor=45, HelmPower=18, PlatePower=22,
            LegPower=16, SetPower=36, HelmCrit=13, PlateCrit=12, LegCrit=13,
            Life=120, LifeRate=22, Stride=16, Acceleration=32, WardTicks=150,
            WardLow=37, WardHigh=60, DodgeSeconds=35, BladeScale=185, ZenithScale=185,
            ReturnScale=62, OtherScale=125, BladeWait=12, BladeChannel=12, OtherWait=30,
            OtherChannel=30, CompanionWait=45, SwordBoost=0, SigilBoost=0, GauntletBonus=0,
            HasteLimit=0, ZenithRecovery=0, MeleeSpeed=30, MeleeSize=35, Impact=350,
            DashWait=36, SunIFrames=16, RiftIFrames=22, RiftSeconds=4, AmmoSave=22,
            Mirror=50, PhaseMirror=65, PhasePower=22, PhaseCrit=11, PhaseVelocity=16,
            PhaseAggro=960, Mana=240, ManaSave=32, MagicBase=22, MagicMax=32,
            SizeBase=8, SizeMax=32, PrismSize=64, PrismCrit=5, CrimsonBottles=1,
            CrimsonDelay=0, AzureBottles=1, AzureDelay=15, MagicTicks=90, MagicGrace=60,
            MagicDecay=30, MagicHP=2, MagicMP=8, HelmMinions=4, SetMinions=8,
            LegSentries=2, SetSentries=3, WhipReach=24, WhipPower=75, DragonPower=180,
            MixedPower=50, RogueRange=1600, StealthRange=2200, Stealth=112, StealthRegen=16,
            RogueSpeed=16, StealthPower=16, WardAdvance=24, DodgeAdvance=40, Pulse=16,
            StealthPulse=32, Collapse=88, StealthCollapse=200, WellSeconds=30, WingSpeed=16,
            WingAcceleration=40, FlightTime=390, SoloTime=390, HoverBoost=100, BladeDamage=170,
            BladeTicks=60, HealCap=19
        }
    };

    // Keep nested projectile updates (including other owners) isolated.
    [ThreadStatic] private static ZenithPlayer context;
    internal static ZenithPlayer State => context;
    internal static int Rank => context?.Rank ?? Final;
    internal static int Wing => context?.WingRank ?? Final;
    internal readonly struct Scope : IDisposable {
        private readonly ZenithPlayer before;
        internal Scope(Player player) {
            before=context;
            context=player!=null && player.TryGetModPlayer<ZenithPlayer>(out var p) ? p : null;
        }
        public void Dispose() => context=before;
    }
}

public sealed class AscentContext : ModSystem
{
    public override void Load() {
        On_Player.Update+=PlayerTick;
        On_Projectile.Update+=ProjectileTick;
    }
    private static void PlayerTick(On_Player.orig_Update next, Player p, int i) {
        using var scope=new Ascent.Scope(p);
        next(p,i);
    }
    private static void ProjectileTick(On_Projectile.orig_Update next, Projectile p, int i) {
        if (p.owner<0 || p.owner>=Main.maxPlayers) { next(p,i); return; }
        using var scope=new Ascent.Scope(Main.player[p.owner]);
        next(p,i);
    }
}
