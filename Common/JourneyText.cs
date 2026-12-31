using System.Collections.Generic;
using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;
using ProjectZenith.Items;
namespace ProjectZenith.Common;

internal static class JourneyText
{
    internal static bool CN => Language.ActiveCulture.Name.StartsWith("zh");
    private static readonly string[,] descriptions=new string[2,12];
    internal static string Stage(int r) => r switch {
        1=>"I",2=>"II",3=>"III",4=>"IV",5=>"V",6=>"VI",
        7=>CN?"天顶套 · 雏形":"Zenith · Prototype",
        8=>CN?"天顶套 · 龙蒿":"Zenith · Tarragon",
        9=>CN?"天顶套 · 宇宙":"Zenith · Cosmilite",
        10=>CN?"天顶套 · 金源":"Zenith · Auric",
        _=>CN?"天顶套":"Zenith"
    };
    internal static string Set(int r) => (descriptions[CN?0:1,r] ??= Format(r)) + ZenithDive.Describe(r);
    private static string Format(int r) {
        var g=Ascent.At(r);
        var n=Ascent.Shields(r);
        string name=r>=7 ? Stage(r) : CN?$"第 {Stage(r)} 阶":$"Stage {Stage(r)}";
        string s=CN?$"{name} 神影　全伤害 +{g.SetPower}%":$"{name} apparition   +{g.SetPower}% damage";
        if(n==0)return s;
        s+=CN?$"\n格挡 {n} 层，每 {g.WardTicks/60f:0.##} 秒恢复一层，减伤 {g.WardLow}%":$"\n{n} guard charges, {g.WardTicks/60f:0.##}s each, {g.WardLow}% reduction";
        if(n==3)s+=CN?$"（满层 {g.WardHigh}%）":$" ({g.WardHigh}% at full guard)";
        if(r>=5)s+=CN?$"，闪避冷却 {g.DodgeSeconds} 秒":$", dodge every {g.DodgeSeconds}s";
        s+=CN?$"\n近战回响 {g.BladeScale}%　镜射 {g.Mirror}%　星云增幅 {Ascent.Amp(r)} 层":$"\nEcho {g.BladeScale}%   Mirror {g.Mirror}%   Amplifier limit {Ascent.Amp(r)}";
        s+=CN?$"\n挥鞭 {g.WhipPower}%　龙身 {Ascent.Segments(r)} 节　黑洞上限 {Ascent.Well(r)} 层":$"\nLash {g.WhipPower}%   Dragon segments {Ascent.Segments(r)}   Well limit {Ascent.Well(r)}";
        return s;
    }
    internal static void Describe(ForgedPiece piece,List<TooltipLine> lines) {
        int r=piece.Rank;
        var g=Ascent.At(r);
        string s=piece switch {
            ZenithHelm => CN?$"全伤害 +{g.HelmPower}%，暴击 +{g.HelmCrit}%，魔力 +{g.Mana}，仆从 +{g.HelmMinions}":$"+{g.HelmPower}% damage, +{g.HelmCrit}% crit, +{g.Mana} mana, +{g.HelmMinions} minions",
            ZenithPlate => CN?$"全伤害 +{g.PlatePower}%，暴击 +{g.PlateCrit}%，生命 +{g.Life}，近战攻速 +{g.MeleeSpeed}%":$"+{g.PlatePower}% damage, +{g.PlateCrit}% crit, +{g.Life} life, +{g.MeleeSpeed}% melee speed",
            ZenithGreaves => CN?$"全伤害 +{g.LegPower}%，暴击 +{g.LegCrit}%，哨兵 +{g.LegSentries}":$"+{g.LegPower}% damage, +{g.LegCrit}% crit, +{g.LegSentries} sentries",
            ZenithWings w when r==2 => CN?$"双剑随行，雏翼短飞 0.42 秒　Shift + 右键切换飞行（{(w.FlightEnabled?"开启":"关闭")}）":$"Twin blades and 0.42s fledgling flight. Shift + right-click to toggle flight ({w.FlightEnabled})",
            ZenithWings w => CN?$"{Ascent.PairCount(r)*2} 柄剑翼，飞行 {g.FlightTime/60f:0.#} 秒，单剑伤害 {g.BladeDamage}\n每柄充能 {g.BladeTicks/60f:0.##} 秒，治疗上限 {g.HealCap}　Shift + 右键切换飞行（{(w.FlightEnabled?"开启":"关闭")}）":$"{Ascent.PairCount(r)*2} blades, {g.FlightTime/60f:0.#}s flight, {g.BladeDamage} damage per blade\n{g.BladeTicks/60f:0.##}s per charge, healing cap {g.HealCap}. Shift + right-click to toggle flight ({w.FlightEnabled})",
            _=>""
        };
        if(piece is ZenithWings)s+="\n"+WingBootSupport.Travel(r);
        lines.Add(new TooltipLine(piece.Mod,"AscentLevel",$"[c/E8CA89:{Stage(r)}]  "+s));
        if(piece is ZenithGear && Terraria.Main.keyState.PressingShift())lines.Add(new TooltipLine(piece.Mod,"AscentSet",Set(r)));
    }
}
