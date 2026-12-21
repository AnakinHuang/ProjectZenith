using System.Runtime.Serialization;

namespace ProjectZenith.Common;

public sealed partial class ZenithBalance
{
    // tML writes each preset as a delta against GearProfile, i.e. the
    // Calamity baseline. 0.9.0.7 therefore persisted even untouched Vanilla
    // and Fargo values. Never reinterpret a newly saved legacy-looking value.
    [DataMember(Name="PresetRevision")]
    private int revision=3;

    [OnDeserializing]
    private void BeginLoad(StreamingContext context) => revision=0;

    [OnDeserialized]
    private void FinishLoad(StreamingContext context)
    {
        if (revision<2) {
            Rebase(Vanilla,ArmoryProfile.Vanilla);
            Rebase(Calamity,ArmoryProfile.Calamity);
            Rebase(Fargo,ArmoryProfile.Fargo);
            Rebase(Custom,ArmoryProfile.Custom);
        }
        if (revision<3) {
            foreach (var profile in new[] { Vanilla, Calamity, Fargo, Custom })
                if (profile?.RiftSeconds==9) profile.RiftSeconds=4;
        }
        revision=3;
    }

    private static void Rebase(GearProfile saved, ArmoryProfile id)
    {
        if (saved==null || !saved.LoadedFromJson) return;
        bool vanilla=id==ArmoryProfile.Vanilla, fargo=id==ArmoryProfile.Fargo;
        var next=GearProfile.Create(id);
        // A tuned primary slash used to govern both kinds of echo.
        // Copy it before the two controls become independent.
        int oldSlash=vanilla ? 85 : fargo ? 175 : 150;
        if (saved.ZenithScale==150)
            saved.ZenithScale=saved.BladeScale==oldSlash ? next.ZenithScale : saved.BladeScale;
        // Keep explicit overrides, including ones equal to another
        // preset's old or new default. Cadence settings never migrate.
        if (saved.HelmArmor==(vanilla ? 30 : fargo ? 58 : 48)) saved.HelmArmor=next.HelmArmor;
        if (saved.PlateArmor==(vanilla ? 42 : fargo ? 80 : 64)) saved.PlateArmor=next.PlateArmor;
        if (saved.LegArmor==(vanilla ? 30 : fargo ? 58 : 48)) saved.LegArmor=next.LegArmor;
        if (saved.HelmPower==(vanilla ? 15 : fargo ? 25 : 20)) saved.HelmPower=next.HelmPower;
        if (saved.PlatePower==(vanilla ? 20 : fargo ? 30 : 25)) saved.PlatePower=next.PlatePower;
        if (saved.LegPower==(vanilla ? 10 : fargo ? 20 : 15)) saved.LegPower=next.LegPower;
        if (saved.SetPower==(vanilla ? 20 : fargo ? 50 : 40)) saved.SetPower=next.SetPower;
        if (saved.HelmCrit==(vanilla ? 8 : fargo ? 14 : 12)) saved.HelmCrit=next.HelmCrit;
        if (saved.PlateCrit==(vanilla ? 6 : fargo ? 12 : 10)) saved.PlateCrit=next.PlateCrit;
        if (saved.LegCrit==(vanilla ? 6 : fargo ? 12 : 10)) saved.LegCrit=next.LegCrit;
        if (saved.Life==(vanilla ? 60 : fargo ? 125 : 100)) saved.Life=next.Life;
        if (saved.LifeRate==(vanilla ? 15 : fargo ? 25 : 20)) saved.LifeRate=next.LifeRate;
        if (saved.WardLow==(vanilla ? 30 : fargo ? 40 : 35)) saved.WardLow=next.WardLow;
        if (saved.WardHigh==(vanilla ? 50 : fargo ? 65 : 60)) saved.WardHigh=next.WardHigh;
        if (saved.BladeScale==oldSlash) saved.BladeScale=next.BladeScale;
        if (saved.ReturnScale==(vanilla ? 30 : fargo ? 60 : 50)) saved.ReturnScale=next.ReturnScale;
        if (saved.OtherScale==(vanilla ? 55 : fargo ? 120 : 100)) saved.OtherScale=next.OtherScale;
        if (saved.EarthPermille==1375) saved.EarthPermille=next.EarthPermille;
        if (saved.GauntletBonus==20) saved.GauntletBonus=next.GauntletBonus;
        if (saved.SigilBoost==20) saved.SigilBoost=next.SigilBoost;
        if (saved.MeleeSpeed==(vanilla ? 20 : fargo ? 30 : 25)) saved.MeleeSpeed=next.MeleeSpeed;
        if (saved.MeleeSize==35) saved.MeleeSize=next.MeleeSize;
        if (saved.Impact==(vanilla ? 180 : fargo ? 500 : 300)) saved.Impact=next.Impact;
        if (saved.AmmoSave==30) saved.AmmoSave=next.AmmoSave;
        if (saved.Mirror==(vanilla ? 20 : fargo ? 30 : 25)) saved.Mirror=next.Mirror;
        if (saved.PhaseMirror==(vanilla ? 35 : fargo ? 50 : 40)) saved.PhaseMirror=next.PhaseMirror;
        if (saved.PhasePower==(vanilla ? 20 : fargo ? 30 : 25)) saved.PhasePower=next.PhasePower;
        if (saved.PhaseCrit==15) saved.PhaseCrit=next.PhaseCrit;
        if (saved.PhaseVelocity==20) saved.PhaseVelocity=next.PhaseVelocity;
        if (saved.Mana==(vanilla ? 160 : fargo ? 260 : 220)) saved.Mana=next.Mana;
        if (saved.ManaSave==30) saved.ManaSave=next.ManaSave;
        if (saved.MagicBase==(vanilla ? 20 : fargo ? 30 : 25)) saved.MagicBase=next.MagicBase;
        if (saved.MagicMax==(vanilla ? 40 : fargo ? 60 : 50)) saved.MagicMax=next.MagicMax;
        if (saved.SizeBase==35) saved.SizeBase=next.SizeBase;
        if (saved.SizeMax==50) saved.SizeMax=next.SizeMax;
        if (saved.MagicHP==3) saved.MagicHP=next.MagicHP;
        if (saved.MagicMP==10) saved.MagicMP=next.MagicMP;
        if (saved.HelmMinions==(vanilla ? 2 : fargo ? 5 : 4)) saved.HelmMinions=next.HelmMinions;
        if (saved.SetMinions==(vanilla ? 4 : fargo ? 10 : 8)) saved.SetMinions=next.SetMinions;
        if (saved.LegSentries==(vanilla ? 1 : fargo ? 3 : 2)) saved.LegSentries=next.LegSentries;
        if (saved.SetSentries==(vanilla ? 2 : fargo ? 5 : 4)) saved.SetSentries=next.SetSentries;
        if (saved.WhipReach==35) saved.WhipReach=next.WhipReach;
        if (saved.WhipPower==(vanilla ? 55 : fargo ? 80 : 70)) saved.WhipPower=next.WhipPower;
        if (saved.MixedPower==(vanilla ? 25 : fargo ? 40 : 35)) saved.MixedPower=next.MixedPower;
        if (saved.Stealth==130) saved.Stealth=next.Stealth;
        if (saved.StealthRegen==20) saved.StealthRegen=next.StealthRegen;
        if (saved.RogueSpeed==15) saved.RogueSpeed=next.RogueSpeed;
        if (saved.StealthPower==25) saved.StealthPower=next.StealthPower;
        if (saved.Pulse==10) saved.Pulse=next.Pulse;
        if (saved.StealthPulse==20) saved.StealthPulse=next.StealthPulse;
        if (saved.Collapse==60) saved.Collapse=next.Collapse;
        if (saved.StealthCollapse==150) saved.StealthCollapse=next.StealthCollapse;
        if (saved.BladeDamage==(vanilla ? 120 : fargo ? 300 : 180)) saved.BladeDamage=next.BladeDamage;
        if (saved.HealCap==(vanilla ? 16 : fargo ? 28 : 20)) saved.HealCap=next.HealCap;
    }
}
