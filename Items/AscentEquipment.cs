using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using ProjectZenith.Common;
namespace ProjectZenith.Items;

public sealed class DawnHelm : ZenithHelm {
    internal override int Rank => 1;
    protected override int Defense => Ascent.At(Rank).HelmArmor;
}
public sealed class DawnPlate : ZenithPlate {
    internal override int Rank => 1;
    protected override int Defense => Ascent.At(Rank).PlateArmor;
}
public sealed class DawnGreaves : ZenithGreaves {
    internal override int Rank => 1;
    protected override int Defense => Ascent.At(Rank).LegArmor;
}
public sealed class BlightHelm : ZenithHelm {
    internal override int Rank => 2;
    protected override int Defense => Ascent.At(Rank).HelmArmor;
}
public sealed class BlightPlate : ZenithPlate {
    internal override int Rank => 2;
    protected override int Defense => Ascent.At(Rank).PlateArmor;
}
public sealed class BlightGreaves : ZenithGreaves {
    internal override int Rank => 2;
    protected override int Defense => Ascent.At(Rank).LegArmor;
}
public sealed class BlightWings : ZenithWings {
    internal override int Rank => 2;
}
public sealed class NightfallHelm : ZenithHelm {
    internal override int Rank => 3;
    protected override int Defense => Ascent.At(Rank).HelmArmor;
}
public sealed class NightfallPlate : ZenithPlate {
    internal override int Rank => 3;
    protected override int Defense => Ascent.At(Rank).PlateArmor;
}
public sealed class NightfallGreaves : ZenithGreaves {
    internal override int Rank => 3;
    protected override int Defense => Ascent.At(Rank).LegArmor;
}
public sealed class NightfallWings : ZenithWings {
    internal override int Rank => 3;
}
public sealed class HallowedHelm : ZenithHelm {
    internal override int Rank => 4;
    protected override int Defense => Ascent.At(Rank).HelmArmor;
}
public sealed class HallowedPlate : ZenithPlate {
    internal override int Rank => 4;
    protected override int Defense => Ascent.At(Rank).PlateArmor;
}
public sealed class HallowedGreaves : ZenithGreaves {
    internal override int Rank => 4;
    protected override int Defense => Ascent.At(Rank).LegArmor;
}
public sealed class HallowedWings : ZenithWings {
    internal override int Rank => 4;
}
public sealed class HeroHelm : ZenithHelm {
    internal override int Rank => 5;
    protected override int Defense => Ascent.At(Rank).HelmArmor;
}
public sealed class HeroPlate : ZenithPlate {
    internal override int Rank => 5;
    protected override int Defense => Ascent.At(Rank).PlateArmor;
}
public sealed class HeroGreaves : ZenithGreaves {
    internal override int Rank => 5;
    protected override int Defense => Ascent.At(Rank).LegArmor;
}
public sealed class HeroWings : ZenithWings {
    internal override int Rank => 5;
}
public sealed class TerraHelm : ZenithHelm {
    internal override int Rank => 6;
    protected override int Defense => Ascent.At(Rank).HelmArmor;
}
public sealed class TerraPlate : ZenithPlate {
    internal override int Rank => 6;
    protected override int Defense => Ascent.At(Rank).PlateArmor;
}
public sealed class TerraGreaves : ZenithGreaves {
    internal override int Rank => 6;
    protected override int Defense => Ascent.At(Rank).LegArmor;
}
public sealed class TerraWings : ZenithWings {
    internal override int Rank => 6;
}
public sealed class LunarHelm : ZenithHelm {
    internal override int Rank => 7;
    protected override int Defense => Ascent.At(Rank).HelmArmor;
}
public sealed class LunarPlate : ZenithPlate {
    internal override int Rank => 7;
    protected override int Defense => Ascent.At(Rank).PlateArmor;
}
public sealed class LunarGreaves : ZenithGreaves {
    internal override int Rank => 7;
    protected override int Defense => Ascent.At(Rank).LegArmor;
}
public sealed class LunarWings : ZenithWings {
    internal override int Rank => 7;
}
public sealed class TarragonHelm : ZenithHelm {
    internal override int Rank => 8;
    protected override int Defense => Ascent.At(Rank).HelmArmor;
}
public sealed class TarragonPlate : ZenithPlate {
    internal override int Rank => 8;
    protected override int Defense => Ascent.At(Rank).PlateArmor;
}
public sealed class TarragonGreaves : ZenithGreaves {
    internal override int Rank => 8;
    protected override int Defense => Ascent.At(Rank).LegArmor;
}
public sealed class TarragonWings : ZenithWings {
    internal override int Rank => 8;
}
public sealed class CosmiliteHelm : ZenithHelm {
    internal override int Rank => 9;
    protected override int Defense => Ascent.At(Rank).HelmArmor;
}
public sealed class CosmilitePlate : ZenithPlate {
    internal override int Rank => 9;
    protected override int Defense => Ascent.At(Rank).PlateArmor;
}
public sealed class CosmiliteGreaves : ZenithGreaves {
    internal override int Rank => 9;
    protected override int Defense => Ascent.At(Rank).LegArmor;
}
public sealed class CosmiliteWings : ZenithWings {
    internal override int Rank => 9;
}
public sealed class AuricHelm : ZenithHelm {
    internal override int Rank => 10;
    protected override int Defense => Ascent.At(Rank).HelmArmor;
}
public sealed class AuricPlate : ZenithPlate {
    internal override int Rank => 10;
    protected override int Defense => Ascent.At(Rank).PlateArmor;
}
public sealed class AuricGreaves : ZenithGreaves {
    internal override int Rank => 10;
    protected override int Defense => Ascent.At(Rank).LegArmor;
}
public sealed class AuricWings : ZenithWings {
    internal override int Rank => 10;
}
public sealed class BloodHelm : ZenithHelm {
    internal override int Rank => 2;
    internal override bool Crimson => true;
    protected override int Defense => Ascent.At(Rank).HelmArmor;
}
public sealed class BloodPlate : ZenithPlate {
    internal override int Rank => 2;
    internal override bool Crimson => true;
    protected override int Defense => Ascent.At(Rank).PlateArmor;
}
public sealed class BloodGreaves : ZenithGreaves {
    internal override int Rank => 2;
    internal override bool Crimson => true;
    protected override int Defense => Ascent.At(Rank).LegArmor;
}
public sealed class BloodWings : ZenithWings {
    internal override int Rank => 2;
    internal override bool Crimson => true;
}
