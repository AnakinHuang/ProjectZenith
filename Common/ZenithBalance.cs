using System;
using System.ComponentModel;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.Serialization;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;

namespace ProjectZenith.Common;

public enum TrialBoundary { LegendaryOnly, Always, Never }
public enum ArmoryProfile { Vanilla=1, Calamity, Fargo, Custom }

// The editable page is a view. Only the selected preset and its four
// original data blocks are serialized, including on multiplayer changes.
[DataContract]
[BackgroundColor(27, 52, 70, 216)]
public sealed partial class ZenithBalance : ModConfig
{
    public override ConfigScope Mode => ConfigScope.ServerSide;
    [Header("ServerSettings")]
    [DefaultValue(true), ReloadRequired, DataMember, BackgroundColor(43, 80, 94, 224)]
    public bool CalamityForge = true;

    [DefaultValue(RemnantMode.Trials), ReloadRequired, DataMember, BackgroundColor(43,80,94,224)]
    public RemnantMode RemnantRoute = RemnantMode.Trials;

    [Header("TrialRules")]
    [DefaultValue(TrialBoundary.Always), DataMember, BackgroundColor(43,80,94,224)]
    public TrialBoundary TrialWalls = TrialBoundary.Always;

    [DefaultValue(true), ReloadRequired, DataMember, BackgroundColor(43,80,94,224)]
    public bool AuricRush = true;

    [DefaultValue(true), ReloadRequired, DataMember, BackgroundColor(43,80,94,224)]
    public bool ZenithRushFinale = true;

    [DefaultValue(false), DataMember, BackgroundColor(43,80,94,224)]
    public bool TrialMounts = false;

    [DefaultValue(true), DataMember, BackgroundColor(43,80,94,224)]
    public bool TrialLifeFloor = true;

    [DefaultValue(true), DataMember, BackgroundColor(43,80,94,224)]
    public bool FargoFinal = true;

    [DefaultValue(true), DataMember, BackgroundColor(43,80,94,224)]
    public bool ScaleFinalMechanics = true;

    [DefaultValue(TrialSize.Default), DataMember, BackgroundColor(43,80,94,224)]
    [Range(TrialSize.Minimum,TrialSize.Maximum), Increment(5), SliderColor(131,229,229)]
    public int TrialScale = TrialSize.Default;


    // Global companion settings. Swapping an armor preset keeps pet progress and tuning.
    [Header("SoulPet")]
    [DefaultValue(200), DataMember, Range(0,100000), Increment(1), SliderColor(131,229,229)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(43,80,94,224)]
    public int SpiritOdds = 200;

    [DefaultValue(30), DataMember, Range(0,200), Increment(1), SliderColor(131,229,229)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(43,80,94,224)]
    public int SpiritSpeed = 30;

    [DefaultValue(15), DataMember, Range(0,200), Increment(1), SliderColor(131,229,229)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(43,80,94,224)]
    public int SpiritDefense = 15;

    [DefaultValue(10), DataMember, Range(0,50), Increment(1), SliderColor(131,229,229)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(43,80,94,224)]
    public int SpiritEndurance = 10;

    [DefaultValue(2), DataMember, Range(0,20), Increment(1), SliderColor(131,229,229)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(43,80,94,224)]
    public int SpiritMinions = 2;

    [DefaultValue(2), DataMember, Range(0,20), Increment(1), SliderColor(131,229,229)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(43,80,94,224)]
    public int SpiritSentries = 2;

    [DefaultValue(10), DataMember, Range(0,100), Increment(1), SliderColor(131,229,229)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(43,80,94,224)]
    public int SpiritDamage = 10;

    [DefaultValue(10), DataMember, Range(0,100), Increment(1), SliderColor(131,229,229)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(43,80,94,224)]
    public int SpiritCrit = 10;

    [DefaultValue(20), DataMember, Range(0,200), Increment(1), SliderColor(131,229,229)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(43,80,94,224)]
    public int SpiritPierce = 20;

    [DefaultValue(20), DataMember, Range(0,100), Increment(1), SliderColor(131,229,229)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(43,80,94,224)]
    public int SpiritLife = 20;

    [DefaultValue(10), DataMember, Range(0,80), Increment(1), SliderColor(131,229,229)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(43,80,94,224)]
    public int SpiritGuard = 10;

    [DefaultValue(10), DataMember, Range(0,80), Increment(1), SliderColor(131,229,229)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(43,80,94,224)]
    public int SpiritDodge = 10;

    [DefaultValue(true), DataMember, BackgroundColor(43, 80, 94, 224)]
    [Header("HitRules")]
    public bool IndependentHits = true;

    [Header("Loadouts")]
    [DataMember, BackgroundColor(89, 73, 47, 224)]
    public ArmoryProfile Profile { get => Enum.IsDefined(chosen) ? chosen :
        ModLoader.HasMod("FargowiltasSouls") ? ArmoryProfile.Fargo :
        ModLoader.HasMod("CalamityMod") ? ArmoryProfile.Calamity : ArmoryProfile.Vanilla;
        set => chosen=value; }
    private ArmoryProfile chosen;

    [DataMember]
    internal GearProfile Vanilla = GearProfile.Create(ArmoryProfile.Vanilla);
    [DataMember]
    internal GearProfile Calamity = GearProfile.Create(ArmoryProfile.Calamity);
    [DataMember]
    internal GearProfile Fargo = GearProfile.Create(ArmoryProfile.Fargo);
    [DataMember]
    internal GearProfile Custom = GearProfile.Create(ArmoryProfile.Custom);

    public GearProfile Preset(ArmoryProfile id) => id switch {
        ArmoryProfile.Vanilla => Vanilla ??= GearProfile.Create(id),
        ArmoryProfile.Calamity => Calamity ??= new(),
        ArmoryProfile.Fargo => Fargo ??= GearProfile.Create(id),
        _ => Custom ??= new()
    };
    private GearProfile Current => Preset(Profile);

    [Header("General")]
    [Range(0,150), Increment(1), SliderColor(131,229,229)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(43, 80, 94, 224)]
    public int HelmArmor { get => Current.HelmArmor; set => Current.HelmArmor=value; }

    [Range(0,180), Increment(1), SliderColor(131,229,229)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(43, 80, 94, 224)]
    public int PlateArmor { get => Current.PlateArmor; set => Current.PlateArmor=value; }

    [Range(0,150), Increment(1), SliderColor(131,229,229)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(43, 80, 94, 224)]
    public int LegArmor { get => Current.LegArmor; set => Current.LegArmor=value; }

    [Range(0,100), Increment(1), SliderColor(131,229,229)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(43, 80, 94, 224)]
    public int HelmPower { get => Current.HelmPower; set => Current.HelmPower=value; }

    [Range(0,100), Increment(1), SliderColor(131,229,229)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(43, 80, 94, 224)]
    public int PlatePower { get => Current.PlatePower; set => Current.PlatePower=value; }

    [Range(0,100), Increment(1), SliderColor(131,229,229)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(43, 80, 94, 224)]
    public int LegPower { get => Current.LegPower; set => Current.LegPower=value; }

    [Range(0,200), Increment(1), SliderColor(131,229,229)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(43, 80, 94, 224)]
    public int SetPower { get => Current.SetPower; set => Current.SetPower=value; }

    [Range(0,50), Increment(1), SliderColor(131,229,229)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(43, 80, 94, 224)]
    public int HelmCrit { get => Current.HelmCrit; set => Current.HelmCrit=value; }

    [Range(0,50), Increment(1), SliderColor(131,229,229)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(43, 80, 94, 224)]
    public int PlateCrit { get => Current.PlateCrit; set => Current.PlateCrit=value; }

    [Range(0,50), Increment(1), SliderColor(131,229,229)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(43, 80, 94, 224)]
    public int LegCrit { get => Current.LegCrit; set => Current.LegCrit=value; }

    [Range(0,500), Increment(1), SliderColor(131,229,229)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(43, 80, 94, 224)]
    public int Life { get => Current.Life; set => Current.Life=value; }

    [Range(0,100), Increment(1), SliderColor(131,229,229)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(43, 80, 94, 224)]
    public int LifeRate { get => Current.LifeRate; set => Current.LifeRate=value; }

    [Range(0,150), Increment(1), SliderColor(131,229,229)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(43, 80, 94, 224)]
    public int Stride { get => Current.Stride; set => Current.Stride=value; }

    [Range(0,200), Increment(1), SliderColor(131,229,229)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(43, 80, 94, 224)]
    public int Acceleration { get => Current.Acceleration; set => Current.Acceleration=value; }


    [Header("Guard")]
    [Range(500,10000), Increment(1), SliderColor(246,198,103)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(45, 74, 98, 224)]
    [Milliseconds]
    public int WardTicks {
        get => Math.Clamp(Current.ReadTime(Current.WardTicks),500,10000);
        set => Current.WriteTime(ref Current.WardTicks,Math.Clamp(value,500,10000));
    }

    [Range(0,90), Increment(1), SliderColor(246,198,103)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(45, 74, 98, 224)]
    public int WardLow { get => Current.WardLow; set => Current.WardLow=value; }

    [Range(0,95), Increment(1), SliderColor(246,198,103)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(45, 74, 98, 224)]
    public int WardHigh { get => Current.WardHigh; set => Current.WardHigh=value; }

    [Range(5,120), Increment(1), SliderColor(246,198,103)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(45, 74, 98, 224)]
    public int DodgeSeconds { get => Current.DodgeSeconds; set => Current.DodgeSeconds=value; }


    [Header("Echo")]
    [Range(1,400), Increment(1), SliderColor(118,219,230)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(59, 66, 103, 224)]
    public int BladeScale { get => Current.BladeScale; set => Current.BladeScale=value; }

    [Range(1,400), Increment(1), SliderColor(118,219,230)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(59, 66, 103, 224)]
    public int ZenithScale { get => Current.ZenithScale; set => Current.ZenithScale=value; }

    [Range(1,200), Increment(1), SliderColor(118,219,230)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(59, 66, 103, 224)]
    public int ReturnScale { get => Current.ReturnScale; set => Current.ReturnScale=value; }

    [Range(1,300), Increment(1), SliderColor(118,219,230)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(59, 66, 103, 224)]
    public int OtherScale { get => Current.OtherScale; set => Current.OtherScale=value; }

    [Range(67,1500), Increment(1), SliderColor(118,219,230)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(59, 66, 103, 224)]
    [Milliseconds]
    public int BladeWait {
        get => Math.Clamp(Current.ReadTime(Current.BladeWait),67,1500);
        set => Current.WriteTime(ref Current.BladeWait,Math.Clamp(value,67,1500));
    }

    [Range(100,2000), Increment(1), SliderColor(118,219,230)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(59, 66, 103, 224)]
    [Milliseconds]
    public int BladeChannel {
        get => Math.Clamp(Current.ReadTime(Current.BladeChannel),100,2000);
        set => Current.WriteTime(ref Current.BladeChannel,Math.Clamp(value,100,2000));
    }

    [Range(100,2000), Increment(1), SliderColor(118,219,230)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(59, 66, 103, 224)]
    [Milliseconds]
    public int OtherWait {
        get => Math.Clamp(Current.ReadTime(Current.OtherWait),100,2000);
        set => Current.WriteTime(ref Current.OtherWait,Math.Clamp(value,100,2000));
    }

    [Range(100,3000), Increment(1), SliderColor(118,219,230)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(59, 66, 103, 224)]
    [Milliseconds]
    public int OtherChannel {
        get => Math.Clamp(Current.ReadTime(Current.OtherChannel),100,3000);
        set => Current.WriteTime(ref Current.OtherChannel,Math.Clamp(value,100,3000));
    }

    [Range(133,3000), Increment(1), SliderColor(118,219,230)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(59, 66, 103, 224)]
    [Milliseconds]
    public int CompanionWait {
        get => Math.Clamp(Current.ReadTime(Current.CompanionWait),133,3000);
        set => Current.WriteTime(ref Current.CompanionWait,Math.Clamp(value,133,3000));
    }

    [Range(0,100), Increment(1), SliderColor(118,219,230)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(59, 66, 103, 224)]
    public int SwordBoost { get => Current.SwordBoost; set => Current.SwordBoost=value; }

    [Range(33,500), Increment(1), SliderColor(118,219,230)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(59, 66, 103, 224)]
    [Milliseconds]
    public int SwordPeriod {
        get => Math.Clamp(Current.ReadTime(Current.SwordPeriod),33,500);
        set => Current.WriteTime(ref Current.SwordPeriod,Math.Clamp(value,33,500));
    }

    [Range(33,500), Increment(1), SliderColor(118,219,230)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(59, 66, 103, 224)]
    [Milliseconds]
    public int CalSwordPeriod {
        get => Math.Clamp(Current.ReadTime(Current.CalSwordPeriod),33,500);
        set => Current.WriteTime(ref Current.CalSwordPeriod,Math.Clamp(value,33,500));
    }

    [Range(1000,2500), Increment(1), SliderColor(118,219,230)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(59, 66, 103, 224)]
    public int EarthPermille { get => Current.EarthPermille; set => Current.EarthPermille=value; }


    [Header("Seal")]
    [Range(0,100), Increment(1), SliderColor(240,202,115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    public int GauntletBonus { get => Current.GauntletBonus; set => Current.GauntletBonus=value; }

    [Range(0,100), Increment(1), SliderColor(240,202,115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    public int SigilBoost { get => Current.SigilBoost; set => Current.SigilBoost=value; }

    [Range(67,750), Increment(1), SliderColor(240,202,115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    [Milliseconds]
    public int SigilInterval {
        get => Math.Clamp(Current.ReadTime(Current.SigilInterval),67,750);
        set => Current.WriteTime(ref Current.SigilInterval,Math.Clamp(value,67,750));
    }

    [Range(67,750), Increment(1), SliderColor(240,202,115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    [Milliseconds]
    public int CalSigilInterval {
        get => Math.Clamp(Current.ReadTime(Current.CalSigilInterval),67,750);
        set => Current.WriteTime(ref Current.CalSigilInterval,Math.Clamp(value,67,750));
    }

    [Range(0,45), Increment(1), SliderColor(240,202,115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    public int HasteLimit { get => Current.HasteLimit; set => Current.HasteLimit=value; }

    [Range(0,30), Increment(1), SliderColor(240,202,115)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(87, 72, 62, 224)]
    public int ZenithRecovery { get => Current.ZenithRecovery; set => Current.ZenithRecovery=value; }


    [Header("Solar")]
    [Range(0,150), Increment(1), SliderColor(243,156,88)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(91, 60, 55, 224)]
    public int MeleeSpeed { get => Current.MeleeSpeed; set => Current.MeleeSpeed=value; }

    [Range(0,150), Increment(1), SliderColor(243,156,88)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(91, 60, 55, 224)]
    public int MeleeSize { get => Current.MeleeSize; set => Current.MeleeSize=value; }

    [Range(1,3000), Increment(1), SliderColor(243,156,88)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(91, 60, 55, 224)]
    public int Impact { get => Current.Impact; set => Current.Impact=value; }

    [Range(400,3000), Increment(1), SliderColor(243,156,88)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(91, 60, 55, 224)]
    [Milliseconds]
    public int DashWait {
        get => Math.Clamp(Current.ReadTime(Current.DashWait),400,3000);
        set => Current.WriteTime(ref Current.DashWait,Math.Clamp(value,400,3000));
    }

    [Range(0,400), Increment(1), SliderColor(243,156,88)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(91, 60, 55, 224)]
    [Milliseconds]
    public int SunIFrames {
        get => Math.Clamp(Current.ReadTime(Current.SunIFrames),0,400);
        set => Current.WriteTime(ref Current.SunIFrames,Math.Clamp(value,0,400));
    }

    [Header("Vortex")]
    [Range(0,600), Increment(1), SliderColor(97,227,192)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(38, 78, 82, 224)]
    [Milliseconds]
    public int RiftIFrames {
        get => Math.Clamp(Current.ReadTime(Current.RiftIFrames),0,600);
        set => Current.WriteTime(ref Current.RiftIFrames,Math.Clamp(value,0,600));
    }

    [Range(1,60), Increment(1), SliderColor(97,227,192)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(38, 78, 82, 224)]
    public int RiftSeconds { get => Current.RiftSeconds; set => Current.RiftSeconds=value; }

    [Range(0,100), Increment(1), SliderColor(97,227,192)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(38, 78, 82, 224)]
    public int AmmoSave { get => Current.AmmoSave; set => Current.AmmoSave=value; }

    [Range(1,100), Increment(1), SliderColor(97,227,192)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(38, 78, 82, 224)]
    public int Mirror { get => Current.Mirror; set => Current.Mirror=value; }

    [Range(1,150), Increment(1), SliderColor(97,227,192)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(38, 78, 82, 224)]
    public int PhaseMirror { get => Current.PhaseMirror; set => Current.PhaseMirror=value; }

    [Range(0,100), Increment(1), SliderColor(97,227,192)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(38, 78, 82, 224)]
    public int PhasePower { get => Current.PhasePower; set => Current.PhasePower=value; }

    [Range(0,60), Increment(1), SliderColor(97,227,192)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(38, 78, 82, 224)]
    public int PhaseCrit { get => Current.PhaseCrit; set => Current.PhaseCrit=value; }

    [Range(0,100), Increment(1), SliderColor(97,227,192)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(38, 78, 82, 224)]
    public int PhaseVelocity { get => Current.PhaseVelocity; set => Current.PhaseVelocity=value; }

    [Range(0,2500), Increment(1), SliderColor(97,227,192)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(38, 78, 82, 224)]
    public int PhaseAggro { get => Current.PhaseAggro; set => Current.PhaseAggro=value; }


    [Header("Nebula")]
    [Range(0,600), Increment(1), SliderColor(211,153,248)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(73, 57, 99, 224)]
    public int Mana { get => Current.Mana; set => Current.Mana=value; }

    [Range(0,95), Increment(1), SliderColor(211,153,248)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(73, 57, 99, 224)]
    public int ManaSave { get => Current.ManaSave; set => Current.ManaSave=value; }

    [Range(0,150), Increment(1), SliderColor(211,153,248)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(73, 57, 99, 224)]
    public int MagicBase { get => Current.MagicBase; set => Current.MagicBase=value; }

    [Range(0,200), Increment(1), SliderColor(211,153,248)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(73, 57, 99, 224)]
    public int MagicMax { get => Current.MagicMax; set => Current.MagicMax=value; }

    [Range(0,150), Increment(1), SliderColor(211,153,248)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(73, 57, 99, 224)]
    public int SizeBase { get => Current.SizeBase; set => Current.SizeBase=value; }

    [Range(0,200), Increment(1), SliderColor(211,153,248)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(73, 57, 99, 224)]
    public int SizeMax { get => Current.SizeMax; set => Current.SizeMax=value; }

    [Range(0,200), Increment(1), SliderColor(211,153,248)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(73, 57, 99, 224)]
    public int PrismSize { get => Current.PrismSize; set => Current.PrismSize=value; }

    [Range(0,100), Increment(1), SliderColor(211,153,248)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(73, 57, 99, 224)]
    public int PrismCrit { get => Current.PrismCrit; set => Current.PrismCrit=value; }

    [Range(1,10), Increment(1), SliderColor(211,153,248)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(73, 57, 99, 224)]
    public int CrimsonBottles { get => Current.CrimsonBottles; set => Current.CrimsonBottles=value; }

    [Range(0,120), Increment(1), SliderColor(211,153,248)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(73, 57, 99, 224)]
    public int CrimsonDelay { get => Current.CrimsonDelay; set => Current.CrimsonDelay=value; }

    [Range(1,10), Increment(1), SliderColor(211,153,248)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(73, 57, 99, 224)]
    public int AzureBottles { get => Current.AzureBottles; set => Current.AzureBottles=value; }

    [Range(0,120), Increment(1), SliderColor(211,153,248)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(73, 57, 99, 224)]
    public int AzureDelay { get => Current.AzureDelay; set => Current.AzureDelay=value; }

    [Range(500,4000), Increment(1), SliderColor(211,153,248)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(73, 57, 99, 224)]
    [Milliseconds]
    public int MagicTicks {
        get => Math.Clamp(Current.ReadTime(Current.MagicTicks),500,4000);
        set => Current.WriteTime(ref Current.MagicTicks,Math.Clamp(value,500,4000));
    }

    [Range(167,4000), Increment(1), SliderColor(211,153,248)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(73, 57, 99, 224)]
    [Milliseconds]
    public int MagicGrace {
        get => Math.Clamp(Current.ReadTime(Current.MagicGrace),167,4000);
        set => Current.WriteTime(ref Current.MagicGrace,Math.Clamp(value,167,4000));
    }

    [Range(83,2000), Increment(1), SliderColor(211,153,248)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(73, 57, 99, 224)]
    [Milliseconds]
    public int MagicDecay {
        get => Math.Clamp(Current.ReadTime(Current.MagicDecay),83,2000);
        set => Current.WriteTime(ref Current.MagicDecay,Math.Clamp(value,83,2000));
    }

    [Range(0,30), Increment(1), SliderColor(211,153,248)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(73, 57, 99, 224)]
    public int MagicHP { get => Current.MagicHP; set => Current.MagicHP=value; }

    [Range(0,60), Increment(1), SliderColor(211,153,248)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(73, 57, 99, 224)]
    public int MagicMP { get => Current.MagicMP; set => Current.MagicMP=value; }


    [Header("Stardust")]
    [Range(0,12), Increment(1), SliderColor(128,201,255)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(45, 70, 105, 224)]
    public int HelmMinions { get => Current.HelmMinions; set => Current.HelmMinions=value; }

    [Range(0,25), Increment(1), SliderColor(128,201,255)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(45, 70, 105, 224)]
    public int SetMinions { get => Current.SetMinions; set => Current.SetMinions=value; }

    [Range(0,10), Increment(1), SliderColor(128,201,255)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(45, 70, 105, 224)]
    public int LegSentries { get => Current.LegSentries; set => Current.LegSentries=value; }

    [Range(0,20), Increment(1), SliderColor(128,201,255)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(45, 70, 105, 224)]
    public int SetSentries { get => Current.SetSentries; set => Current.SetSentries=value; }

    [Range(0,150), Increment(1), SliderColor(128,201,255)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(45, 70, 105, 224)]
    public int WhipReach { get => Current.WhipReach; set => Current.WhipReach=value; }

    [Range(1,150), Increment(1), SliderColor(128,201,255)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(45, 70, 105, 224)]
    public int WhipPower { get => Current.WhipPower; set => Current.WhipPower=value; }

    [Range(1,3000), Increment(1), SliderColor(128,201,255)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(45, 70, 105, 224)]
    public int DragonPower { get => Current.DragonPower; set => Current.DragonPower=value; }

    [Range(1,120), Increment(1), SliderColor(128,201,255)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(45, 70, 105, 224)]
    public int MixedPower { get => Current.MixedPower; set => Current.MixedPower=value; }

    [Range(50,300), Increment(1), SliderColor(128,201,255)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(45, 70, 105, 224)]
    public int WhipInterval { get => Current.WhipInterval; set => Current.WhipInterval=value; }

    [Range(50,300), Increment(1), SliderColor(128,201,255)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(45, 70, 105, 224)]
    public int HybridInterval { get => Current.HybridInterval; set => Current.HybridInterval=value; }


    [Header("Empyrean")]
    [Range(0,4000), Increment(1), SliderColor(237,110,128)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(92, 49, 68, 224)]
    public int RogueRange { get => Current.RogueRange; set => Current.RogueRange=value; }

    [Range(0,4000), Increment(1), SliderColor(237,110,128)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(92, 49, 68, 224)]
    public int StealthRange { get => Current.StealthRange; set => Current.StealthRange=value; }

    [Range(10,300), Increment(1), SliderColor(237,110,128)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(92, 49, 68, 224)]
    public int Stealth { get => Current.Stealth; set => Current.Stealth=value; }

    [Range(0,150), Increment(1), SliderColor(237,110,128)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(92, 49, 68, 224)]
    public int StealthRegen { get => Current.StealthRegen; set => Current.StealthRegen=value; }

    [Range(0,100), Increment(1), SliderColor(237,110,128)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(92, 49, 68, 224)]
    public int RogueSpeed { get => Current.RogueSpeed; set => Current.RogueSpeed=value; }

    [Range(0,150), Increment(1), SliderColor(237,110,128)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(92, 49, 68, 224)]
    public int StealthPower { get => Current.StealthPower; set => Current.StealthPower=value; }

    [Range(0,2000), Increment(1), SliderColor(237,110,128)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(92, 49, 68, 224)]
    [Milliseconds]
    public int WardAdvance {
        get => Math.Clamp(Current.ReadTime(Current.WardAdvance),0,2000);
        set => Current.WriteTime(ref Current.WardAdvance,Math.Clamp(value,0,2000));
    }

    [Range(0,5000), Increment(1), SliderColor(237,110,128)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(92, 49, 68, 224)]
    [Milliseconds]
    public int DodgeAdvance {
        get => Math.Clamp(Current.ReadTime(Current.DodgeAdvance),0,5000);
        set => Current.WriteTime(ref Current.DodgeAdvance,Math.Clamp(value,0,5000));
    }

    [Range(1,100), Increment(1), SliderColor(237,110,128)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(92, 49, 68, 224)]
    public int Pulse { get => Current.Pulse; set => Current.Pulse=value; }

    [Range(1,150), Increment(1), SliderColor(237,110,128)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(92, 49, 68, 224)]
    public int StealthPulse { get => Current.StealthPulse; set => Current.StealthPulse=value; }

    [Range(1,400), Increment(1), SliderColor(237,110,128)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(92, 49, 68, 224)]
    public int Collapse { get => Current.Collapse; set => Current.Collapse=value; }

    [Range(1,600), Increment(1), SliderColor(237,110,128)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(92, 49, 68, 224)]
    public int StealthCollapse { get => Current.StealthCollapse; set => Current.StealthCollapse=value; }

    [Range(GravityWell.MinSeconds,GravityWell.MaxSeconds), Increment(1), SliderColor(242,95,117)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(92, 49, 68, 224)]
    public int WellSeconds { get => Current.WellSeconds; set => Current.WellSeconds=value; }


    [Header("Wings")]
    [Range(0,100), Increment(1), SliderColor(255,219,124)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(43, 80, 94, 224)]
    public int WingSpeed { get => Current.WingSpeed; set => Current.WingSpeed=value; }

    [Range(0,150), Increment(1), SliderColor(255,219,124)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(43, 80, 94, 224)]
    public int WingAcceleration { get => Current.WingAcceleration; set => Current.WingAcceleration=value; }

    [Range(1000,30000), Increment(1), SliderColor(255,219,124)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(43, 80, 94, 224)]
    [Milliseconds]
    public int FlightTime {
        get => Math.Clamp(Current.ReadTime(Current.FlightTime),1000,30000);
        set => Current.WriteTime(ref Current.FlightTime,Math.Clamp(value,1000,30000));
    }

    [Range(1000,30000), Increment(1), SliderColor(255,219,124)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(43, 80, 94, 224)]
    [Milliseconds]
    public int SoloTime {
        get => Math.Clamp(Current.ReadTime(Current.SoloTime),1000,30000);
        set => Current.WriteTime(ref Current.SoloTime,Math.Clamp(value,1000,30000));
    }

    [Range(50,200), Increment(1), SliderColor(255,219,124)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(43, 80, 94, 224)]
    public int HoverBoost { get => Current.HoverBoost; set => Current.HoverBoost=value; }

    [Range(1,2500), Increment(1), SliderColor(255,219,124)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(43, 80, 94, 224)]
    public int BladeDamage { get => Current.BladeDamage; set => Current.BladeDamage=value; }

    [Range(200,4000), Increment(1), SliderColor(255,219,124)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(43, 80, 94, 224)]
    [Milliseconds]
    public int BladeTicks {
        get => Math.Clamp(Current.ReadTime(Current.BladeTicks),200,4000);
        set => Current.WriteTime(ref Current.BladeTicks,Math.Clamp(value,200,4000));
    }

    [Range(0,200), Increment(1), SliderColor(255,219,124)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(43, 80, 94, 224)]
    public int HealCap { get => Current.HealCap; set => Current.HealCap=value; }

    // No live config references survive cloning for the UI or the network.
    public override ModConfig Clone()
    {
        var copy=(ZenithBalance)base.Clone();
        copy.Vanilla=(Vanilla??GearProfile.Create(ArmoryProfile.Vanilla)).Copy();
        copy.Calamity=(Calamity??new()).Copy();
        copy.Fargo=(Fargo??GearProfile.Create(ArmoryProfile.Fargo)).Copy();
        copy.Custom=(Custom??new()).Copy();
        return copy;
    }
    public override bool AcceptClientChanges(ModConfig pending,int who,ref NetworkText message)
        => CanEdit(who, ref message) && base.AcceptClientChanges(pending, who, ref message);

    internal static bool CanEdit(int who, ref NetworkText message)
    {
        if(Main.netMode==NetmodeID.Server && (uint)who<Main.maxPlayers &&
            who<Main.countsAsHostForGameplay.Length && Main.player[who].active && Main.countsAsHostForGameplay[who])
            return true;
        message=NetworkText.FromKey("Mods.ProjectZenith.HostOnly");
        return false;
    }
    public override void OnChanged()
    {
        if(!Enum.IsDefined(Profile)) Profile=ArmoryProfile.Vanilla;
        if(!Enum.IsDefined(TrialWalls))TrialWalls=TrialBoundary.Always;
        TrialScale=TrialSize.Normalize(TrialScale);
        SpiritOdds=Math.Clamp(SpiritOdds,0,100000);
        SpiritSpeed=Math.Clamp(SpiritSpeed,0,200);
        SpiritDefense=Math.Clamp(SpiritDefense,0,200);
        SpiritEndurance=Math.Clamp(SpiritEndurance,0,50);
        SpiritMinions=Math.Clamp(SpiritMinions,0,20);
        SpiritSentries=Math.Clamp(SpiritSentries,0,20);
        SpiritDamage=Math.Clamp(SpiritDamage,0,100);
        SpiritCrit=Math.Clamp(SpiritCrit,0,100);
        SpiritPierce=Math.Clamp(SpiritPierce,0,200);
        SpiritLife=Math.Clamp(SpiritLife,0,100);
        SpiritGuard=Math.Clamp(SpiritGuard,0,80);
        SpiritDodge=Math.Clamp(SpiritDodge,0,80);
        (Vanilla??=GearProfile.Create(ArmoryProfile.Vanilla)).Clamp();
        (Calamity??=new()).Clamp();
        (Fargo??=GearProfile.Create(ArmoryProfile.Fargo)).Clamp();
        (Custom??=new()).Clamp();
        Tuning.Apply(Profile, Profile switch {
            ArmoryProfile.Vanilla=>Vanilla, ArmoryProfile.Calamity=>Calamity,
            ArmoryProfile.Fargo=>Fargo, _=>Custom
        });
    }
}

internal static class Tuning
{
    internal static GearProfile Endgame { get; private set; } = new();
    internal static GearProfile Gear => Ascent.At(Ascent.Rank);
    internal static ArmoryProfile Active { get; private set; }
    internal static void Apply(ArmoryProfile mode,GearProfile profile)
    {
        Active=mode;
        Endgame=profile.Copy();
        ZenithRelease.RefreshIfReady();
    }
}

public sealed class GearProfile
{
    // A new tML config may populate only the envelope. Its initialized
    // presets must not be mistaken for serialized legacy data.
    internal bool LoadedFromJson { get; private set; }
    [OnDeserializing]
    private void BeginRead(StreamingContext context) => LoadedFromJson=true;

    // LMC edits in 1 ms steps. Remember only non-representable inputs, so
    // repeated nudges accumulate. The frame counts remain authoritative.
    public Dictionary<string,int> RequestedMilliseconds { get; set; }
    public bool ShouldSerializeRequestedMilliseconds() => RequestedMilliseconds?.Count>0;

    internal int ReadTime(int frames, [CallerMemberName] string name=null)
    {
        if(RequestedMilliseconds!=null && RequestedMilliseconds.TryGetValue(name,out int ms) && Duration.Frames(ms)==frames)
            return ms;
        return Duration.Milliseconds(frames);
    }

    internal void WriteTime(ref int frames, int ms, [CallerMemberName] string name=null)
    {
        frames=Duration.Frames(ms);
        if(Duration.Milliseconds(frames)!=ms)
            (RequestedMilliseconds??=new())[name]=ms;
        else if(RequestedMilliseconds!=null && RequestedMilliseconds.Remove(name) && RequestedMilliseconds.Count==0)
            RequestedMilliseconds=null;
    }

    internal GearProfile Copy()
    {
        var copy=(GearProfile)MemberwiseClone();
        if(RequestedMilliseconds!=null)copy.RequestedMilliseconds=new(RequestedMilliseconds);
        return copy;
    }
    public override string ToString() => Language.GetTextValue("Mods.ProjectZenith.ProfileSummary",
        HelmArmor+PlateArmor+LegArmor,HelmPower+PlatePower+LegPower+SetPower,HelmCrit+PlateCrit+LegCrit);
    internal static GearProfile Create(ArmoryProfile mode) => mode switch {
        ArmoryProfile.Vanilla=>new() {
            HelmArmor=36, PlateArmor=48, LegArmor=36, HelmPower=20,
            PlatePower=25, LegPower=15, SetPower=30, HelmCrit=12,
            PlateCrit=12, LegCrit=12, Life=80, LifeRate=20,
            WardLow=35, WardHigh=55, BladeScale=150, ReturnScale=50,
            OtherScale=100, MeleeSpeed=25, DragonPower=110, Impact=225, PhasePower=20,
            Mana=180, ManaSave=35, MagicBase=20, HelmMinions=3,
            SetMinions=5, LegSentries=1, SetSentries=2, BladeDamage=150,
            HealCap=18, ZenithScale=85,
        },
        ArmoryProfile.Fargo=>new() {
            HelmArmor=70, PlateArmor=95, LegArmor=70, HelmPower=31,
            PlatePower=38, LegPower=25, SetPower=62, HelmCrit=20,
            PlateCrit=20, LegCrit=20, Life=188, LifeRate=38,
            WardLow=50, WardHigh=81, BladeScale=281, ReturnScale=94,
            OtherScale=188, MeleeSpeed=44, MeleeSize=44, DragonPower=275, Impact=563,
            AmmoSave=38, Mirror=63, PhaseMirror=81, PhasePower=31,
            PhaseCrit=19, PhaseVelocity=25, Mana=375, ManaSave=56,
            MagicBase=31, MagicMax=63, SizeBase=44, SizeMax=63,
            MagicHP=4, MagicMP=12, HelmMinions=6, SetMinions=13,
            SetSentries=6, WhipReach=44, WhipPower=94, MixedPower=63,
            Stealth=163, StealthRegen=25, RogueSpeed=19, StealthPower=31,
            Pulse=19, StealthPulse=38, Collapse=119, StealthCollapse=271,
            BladeDamage=250, HealCap=30, ZenithScale=188,
        },
        _=>new()
    };

    // The attributes below are the 0.9.0.7 wire defaults. Keep them
    // stable so an omitted key round-trips even when another profile's
    // initializer changes. Initializers and Create define the live defaults.
    [DefaultValue(48)]
    public int HelmArmor = 56;
    [DefaultValue(64)]
    public int PlateArmor = 76;
    [DefaultValue(48)]
    public int LegArmor = 56;
    [DefaultValue(20)]
    public int HelmPower = 25;
    [DefaultValue(25)]
    public int PlatePower = 30;
    [DefaultValue(15)]
    public int LegPower = 20;
    [DefaultValue(40)]
    public int SetPower = 50;
    [DefaultValue(12)]
    public int HelmCrit = 16;
    [DefaultValue(10)]
    public int PlateCrit = 16;
    [DefaultValue(10)]
    public int LegCrit = 16;
    [DefaultValue(100)]
    public int Life = 150;
    [DefaultValue(20)]
    public int LifeRate = 30;
    [DefaultValue(35)]
    public int Stride = 35;
    [DefaultValue(60)]
    public int Acceleration = 60;
    [DefaultValue(150)]
    public int WardTicks = 150;
    [DefaultValue(35)]
    public int WardLow = 40;
    [DefaultValue(60)]
    public int WardHigh = 65;
    [DefaultValue(30)]
    public int DodgeSeconds = 30;
    [DefaultValue(150)]
    public int BladeScale = 225;
    [DefaultValue(150)]
    public int ZenithScale = 150;
    [DefaultValue(50)]
    public int ReturnScale = 75;
    [DefaultValue(100)]
    public int OtherScale = 150;
    [DefaultValue(12)]
    public int BladeWait = 12;
    [DefaultValue(24)]
    public int BladeChannel = 24;
    [DefaultValue(30)]
    public int OtherWait = 30;
    [DefaultValue(40)]
    public int OtherChannel = 40;
    [DefaultValue(45)]
    public int CompanionWait = 45;
    [DefaultValue(25)]
    public int SwordBoost = 25;
    [DefaultValue(6)]
    public int SwordPeriod = 6;
    [DefaultValue(4)]
    public int CalSwordPeriod = 4;
    [DefaultValue(1375)]
    public int EarthPermille = 1150;
    [DefaultValue(20)]
    public int GauntletBonus = 25;
    [DefaultValue(20)]
    public int SigilBoost = 25;
    [DefaultValue(10)]
    public int SigilInterval = 10;
    [DefaultValue(8)]
    public int CalSigilInterval = 8;
    [DefaultValue(25)]
    public int HasteLimit = 25;
    [DefaultValue(10)]
    public int ZenithRecovery = 10;
    [DefaultValue(25)]
    public int MeleeSpeed = 35;
    [DefaultValue(35)]
    public int MeleeSize = 35;
    [DefaultValue(300)]
    public int Impact = 450;
    [DefaultValue(36)]
    public int DashWait = 36;
    [DefaultValue(16)]
    public int SunIFrames = 16;
    [DefaultValue(22)]
    public int RiftIFrames = 22;
    // Revision 3 migrates the old 9 s wire default. Save an explicit 9 s from now on.
    [DefaultValue(4)]
    public int RiftSeconds = 4;
    [DefaultValue(30)]
    public int AmmoSave = 30;
    [DefaultValue(25)]
    public int Mirror = 50;
    [DefaultValue(40)]
    public int PhaseMirror = 65;
    [DefaultValue(25)]
    public int PhasePower = 25;
    [DefaultValue(15)]
    public int PhaseCrit = 15;
    [DefaultValue(20)]
    public int PhaseVelocity = 20;
    [DefaultValue(1200)]
    public int PhaseAggro = 1200;
    [DefaultValue(220)]
    public int Mana = 300;
    [DefaultValue(30)]
    public int ManaSave = 45;
    [DefaultValue(25)]
    public int MagicBase = 25;
    [DefaultValue(50)]
    public int MagicMax = 50;
    [DefaultValue(35)]
    public int SizeBase = 35;
    [DefaultValue(50)]
    public int SizeMax = 50;
    [DefaultValue(100)]
    public int PrismSize = 100;
    [DefaultValue(10)]
    public int PrismCrit = 10;
    [DefaultValue(1)]
    public int CrimsonBottles = 1;
    [DefaultValue(0)]
    public int CrimsonDelay = 0;
    [DefaultValue(1)]
    public int AzureBottles = 1;
    [DefaultValue(15)]
    public int AzureDelay = 15;
    [DefaultValue(90)]
    public int MagicTicks = 90;
    [DefaultValue(60)]
    public int MagicGrace = 60;
    [DefaultValue(30)]
    public int MagicDecay = 30;
    [DefaultValue(3)]
    public int MagicHP = 3;
    [DefaultValue(10)]
    public int MagicMP = 10;
    [DefaultValue(4)]
    public int HelmMinions = 5;
    [DefaultValue(8)]
    public int SetMinions = 10;
    [DefaultValue(2)]
    public int LegSentries = 2;
    [DefaultValue(4)]
    public int SetSentries = 4;
    [DefaultValue(35)]
    public int WhipReach = 35;
    [DefaultValue(70)]
    public int WhipPower = 75;
    [DefaultValue(220)]
    public int DragonPower = 220;
    [DefaultValue(35)]
    public int MixedPower = 50;
    [DefaultValue(100)]
    public int WhipInterval = 100;
    [DefaultValue(100)]
    public int HybridInterval = 100;
    [DefaultValue(1600)]
    public int RogueRange = 1600;
    [DefaultValue(2200)]
    public int StealthRange = 2200;
    [DefaultValue(130)]
    public int Stealth = 130;
    [DefaultValue(20)]
    public int StealthRegen = 20;
    [DefaultValue(15)]
    public int RogueSpeed = 15;
    [DefaultValue(25)]
    public int StealthPower = 25;
    [DefaultValue(30)]
    public int WardAdvance = 30;
    [DefaultValue(60)]
    public int DodgeAdvance = 60;
    [DefaultValue(10)]
    public int Pulse = 15;
    [DefaultValue(20)]
    public int StealthPulse = 30;
    [DefaultValue(60)]
    public int Collapse = 95;
    [DefaultValue(150)]
    public int StealthCollapse = 217;
    [DefaultValue(GravityWell.DefaultSeconds)]
    public int WellSeconds = GravityWell.DefaultSeconds;
    [DefaultValue(18)]
    public int WingSpeed = 18;
    [DefaultValue(50)]
    public int WingAcceleration = 50;
    [DefaultValue(390)]
    public int FlightTime = 390;
    [DefaultValue(360)]
    public int SoloTime = 360;
    [DefaultValue(100)]
    public int HoverBoost = 100;
    [DefaultValue(180)]
    public int BladeDamage = 200;
    [DefaultValue(60)]
    public int BladeTicks = 60;
    [DefaultValue(20)]
    public int HealCap = 24;

    // Apply identical bounds to sliders, JSON, live configuration and server sync.
    internal void Clamp()
    {
        GauntletBonus=Math.Clamp(GauntletBonus,0,100);
        SigilBoost=Math.Clamp(SigilBoost,0,100);
        SigilInterval=Math.Clamp(SigilInterval,4,45);
        CalSigilInterval=Math.Clamp(CalSigilInterval,4,45);
        HasteLimit=Math.Clamp(HasteLimit,0,45);
        ZenithRecovery=Math.Clamp(ZenithRecovery,0,30);
        HelmArmor=Math.Clamp(HelmArmor,0,150);
        PlateArmor=Math.Clamp(PlateArmor,0,180);
        LegArmor=Math.Clamp(LegArmor,0,150);
        HelmPower=Math.Clamp(HelmPower,0,100);
        PlatePower=Math.Clamp(PlatePower,0,100);
        LegPower=Math.Clamp(LegPower,0,100);
        SetPower=Math.Clamp(SetPower,0,200);
        HelmCrit=Math.Clamp(HelmCrit,0,50);
        PlateCrit=Math.Clamp(PlateCrit,0,50);
        LegCrit=Math.Clamp(LegCrit,0,50);
        Life=Math.Clamp(Life,0,500);
        LifeRate=Math.Clamp(LifeRate,0,100);
        Stride=Math.Clamp(Stride,0,150);
        Acceleration=Math.Clamp(Acceleration,0,200);
        WardTicks=Math.Clamp(WardTicks,30,600);
        WardLow=Math.Clamp(WardLow,0,90);
        WardHigh=Math.Clamp(WardHigh,0,95);
        DodgeSeconds=Math.Clamp(DodgeSeconds,5,120);
        ZenithScale=Math.Clamp(ZenithScale,1,400);
        BladeScale=Math.Clamp(BladeScale,1,400);
        ReturnScale=Math.Clamp(ReturnScale,1,200);
        OtherScale=Math.Clamp(OtherScale,1,300);
        BladeWait=Math.Clamp(BladeWait,4,90);
        BladeChannel=Math.Clamp(BladeChannel,6,120);
        OtherWait=Math.Clamp(OtherWait,6,120);
        OtherChannel=Math.Clamp(OtherChannel,6,180);
        CompanionWait=Math.Clamp(CompanionWait,8,180);
        SwordBoost=Math.Clamp(SwordBoost,0,100);
        SwordPeriod=Math.Clamp(SwordPeriod,2,30);
        CalSwordPeriod=Math.Clamp(CalSwordPeriod,2,30);
        EarthPermille=Math.Clamp(EarthPermille,1000,2500);
        MeleeSpeed=Math.Clamp(MeleeSpeed,0,150);
        MeleeSize=Math.Clamp(MeleeSize,0,150);
        Impact=Math.Clamp(Impact,1,3000);
        DashWait=Math.Clamp(DashWait,24,180);
        SunIFrames=Math.Clamp(SunIFrames,0,24);
        RiftIFrames=Math.Clamp(RiftIFrames,0,36);
        RiftSeconds=Math.Clamp(RiftSeconds,1,60);
        AmmoSave=Math.Clamp(AmmoSave,0,100);
        Mirror=Math.Clamp(Mirror,1,100);
        PhaseMirror=Math.Clamp(PhaseMirror,1,150);
        PhasePower=Math.Clamp(PhasePower,0,100);
        PhaseCrit=Math.Clamp(PhaseCrit,0,60);
        PhaseVelocity=Math.Clamp(PhaseVelocity,0,100);
        PhaseAggro=Math.Clamp(PhaseAggro,0,2500);
        Mana=Math.Clamp(Mana,0,600);
        ManaSave=Math.Clamp(ManaSave,0,95);
        MagicBase=Math.Clamp(MagicBase,0,150);
        MagicMax=Math.Clamp(MagicMax,0,200);
        SizeBase=Math.Clamp(SizeBase,0,150);
        SizeMax=Math.Clamp(SizeMax,0,200);
        PrismSize=Math.Clamp(PrismSize,0,200);
        PrismCrit=Math.Clamp(PrismCrit,0,100);
        CrimsonBottles=Math.Clamp(CrimsonBottles,1,10);
        CrimsonDelay=Math.Clamp(CrimsonDelay,0,120);
        AzureBottles=Math.Clamp(AzureBottles,1,10);
        AzureDelay=Math.Clamp(AzureDelay,0,120);
        MagicTicks=Math.Clamp(MagicTicks,30,240);
        MagicGrace=Math.Clamp(MagicGrace,10,240);
        MagicDecay=Math.Clamp(MagicDecay,5,120);
        MagicHP=Math.Clamp(MagicHP,0,30);
        MagicMP=Math.Clamp(MagicMP,0,60);
        HelmMinions=Math.Clamp(HelmMinions,0,12);
        SetMinions=Math.Clamp(SetMinions,0,25);
        LegSentries=Math.Clamp(LegSentries,0,10);
        SetSentries=Math.Clamp(SetSentries,0,20);
        WhipReach=Math.Clamp(WhipReach,0,150);
        DragonPower=Math.Clamp(DragonPower,1,3000);
        WhipPower=Math.Clamp(WhipPower,1,150);
        MixedPower=Math.Clamp(MixedPower,1,120);
        WhipInterval=Math.Clamp(WhipInterval,50,300);
        HybridInterval=Math.Clamp(HybridInterval,50,300);
        RogueRange=Math.Clamp(RogueRange,0,4000);
        StealthRange=Math.Clamp(StealthRange,0,4000);
        Stealth=Math.Clamp(Stealth,10,300);
        StealthRegen=Math.Clamp(StealthRegen,0,150);
        RogueSpeed=Math.Clamp(RogueSpeed,0,100);
        StealthPower=Math.Clamp(StealthPower,0,150);
        WardAdvance=Math.Clamp(WardAdvance,0,120);
        DodgeAdvance=Math.Clamp(DodgeAdvance,0,300);
        Pulse=Math.Clamp(Pulse,1,100);
        StealthPulse=Math.Clamp(StealthPulse,1,150);
        Collapse=Math.Clamp(Collapse,1,400);
        StealthCollapse=Math.Clamp(StealthCollapse,1,600);
        WellSeconds=Math.Clamp(WellSeconds,GravityWell.MinSeconds,GravityWell.MaxSeconds);
        WingSpeed=Math.Clamp(WingSpeed,0,100);
        WingAcceleration=Math.Clamp(WingAcceleration,0,150);
        FlightTime=Math.Clamp(FlightTime,60,1800);
        SoloTime=Math.Clamp(SoloTime,60,1800);
        HoverBoost=Math.Clamp(HoverBoost,50,200);
        BladeDamage=Math.Clamp(BladeDamage,1,2500);
        BladeTicks=Math.Clamp(BladeTicks,12,240);
        HealCap=Math.Clamp(HealCap,0,200);
        MagicMax=Math.Max(MagicMax,MagicBase);
        SizeMax=Math.Max(SizeMax,SizeBase);
        WardHigh=Math.Max(WardLow,WardHigh);
    }
}

