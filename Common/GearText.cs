using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using ProjectZenith.Items;

namespace ProjectZenith.Common;

// The page belongs to the viewer's hover, never the item, player, or world.
// Track the edge instead of a timer so repeated draws and paused games work.
internal struct PageCursor
{
    private int book, page, before;
    private bool held, visited;
    internal int Read(int group,int count,bool shift,bool click)
    {
        if(group!=book || page>=count) { book=group; page=before=0; }
        visited=true;
        if(shift && !held) { before=page; page=(page+1)%count; }
        // Shift is also used by quick move and our right-click toggles.
        if(shift && click) page=before;
        held=shift;
        return page;
    }
    internal void FinishFrame(bool shift)
    {
        if(!visited) { page=book=before=0; held=shift; }
        visited=false;
    }
}

public sealed class ZenithTooltips : ModSystem
{
    public override void PostDrawInterface(SpriteBatch spriteBatch) =>
        GearText.Cursor.FinishFrame(Main.keyState.PressingShift());
    public override void OnWorldUnload()=>GearText.Cursor=default;
    public override void Unload()=>GearText.Clear();
}

internal static class GearText
{
    internal static PageCursor Cursor;
    private readonly record struct Page(string Title,string Body,Color Accent);
    private static GearProfile cached;
    private static GameCulture language;
    private static bool seed,earth,rogue;
    private static int glove;
    private static string summary;
    private static Page[] armor,wings,seal;
    private static readonly Color Ice=new(131,229,229),Gold=new(227,201,137),Hint=new(170,170,170);
    internal static string Seconds(float ticks)=>(ticks/60f).ToString("0.###");
    internal static string Text(string key,params object[] args)=>Language.GetTextValue("Mods.ProjectZenith."+key,args);
    public static string ProfileName => Text("Configs.ArmoryProfile."+Tuning.Active+".Label");
    internal static void Clear() { Cursor=default; cached=null; language=null; armor=wings=seal=null; summary=null; }
    private static string LockDistance(int value) => value>0 ? Text("LockDistance",value) : Text("LockDisabled");
    internal static string Set()
    {
        var g=Tuning.Gear;
        int gloveType=Forge.Elemental?.Type??ItemID.FireGauntlet;
        if(cached==g && language==Language.ActiveCulture && seed==Main.getGoodWorld &&
            earth==ZenithRelease.EarthTuning && rogue==Empyrean.Available && glove==gloveType)return summary;
        string elementNote=PressureElements.Registered ? "\n"+Text("PressureElements") : "";
        cached=g;language=Language.ActiveCulture;seed=Main.getGoodWorld;glove=gloveType;
        earth=ZenithRelease.EarthTuning;rogue=Empyrean.Available;
        string common=Text("SetBonus",g.SetPower,g.LifeRate,g.SetMinions,g.SetSentries,g.WhipReach,
            Seconds(g.WardTicks),g.WardLow,g.WardHigh,g.DodgeSeconds,g.MeleeSize,g.ManaSave,
            Text(ZenithDive.BreathKey),ProfileName);
        string sword=Text(earth?"EarthPower":"BasePower",g.SwordBoost,ZenithRelease.EarthTarget.ToString("0.###"));
        // Keep the set bonus useful to other mods which read Player.setBonus.
        common+=ZenithDive.Describe(Ascent.Final);
        summary=common+"\n"+sword;
        var tabs=new List<Page>(6) {
            new(Text("Pages.General"),common+"\n"+Text("Pages.CommonEcho",Seconds(g.OtherWait),Seconds(g.OtherChannel),PressureState.DamagePerSecond(false),elementNote),Ice),
            new(Text("Pages.Solar"),Text("Pages.SolarInfo",g.Impact,Seconds(g.SunIFrames),Seconds(g.DashWait),Seconds(g.BladeWait),
                Seconds(g.BladeChannel),Seconds(ZenithRelease.PulsePeriod))+"\n"+sword,new(255,173,99)),
            new(Text("Pages.Vortex"),Text("Pages.VortexInfo",g.Mirror,g.PhaseMirror,g.PhasePower,g.PhaseCrit,
                g.PhaseVelocity,g.PhaseAggro,g.RiftSeconds,Seconds(g.RiftIFrames)),new(116,239,188)),
            new(Text("Pages.Nebula"),Text("Pages.NebulaInfo",g.MagicBase,g.MagicMax,g.SizeBase,g.SizeMax,
                Seconds(g.MagicTicks),Seconds(g.MagicTicks*2),Seconds(g.MagicGrace),Seconds(g.MagicDecay),g.MagicHP,g.MagicMP,
                Seconds(3*g.MagicTicks),Seconds(3*g.MagicDecay),System.Math.Max(g.PrismSize,g.SizeMax),g.PrismCrit,
                g.CrimsonBottles,g.CrimsonDelay,g.AzureBottles,g.AzureDelay),new(226,162,255)),
            new(Text("Pages.Stardust"),Text("Pages.StardustInfo",g.WhipPower,g.MixedPower,Seconds(g.CompanionWait),
                g.WhipReach,g.WhipInterval,g.HybridInterval,g.DragonPower),new(137,201,255))
        };
        tabs.Add(new(Text("Pages.Throws"),Text("Pages.ThrowInfo",LockDistance(g.RogueRange),
            g.Pulse,g.Collapse,Seconds(GravityWell.NormalLife)),new(255,151,170)));
        if(rogue)tabs.Add(new(Text("Pages.Empyrean"),Text("Empyrean",g.Stealth,g.StealthRegen,g.RogueSpeed,g.StealthPower,
            Seconds(g.DodgeAdvance),Seconds(g.WardAdvance),g.Pulse,g.StealthPulse,g.Collapse,g.StealthCollapse,
            g.WellSeconds,GravityWell.Limit,Seconds(GravityWell.NormalLife),Seconds(GravityWell.StealthLife),Seconds(GravityWell.SweepInterval),
            LockDistance(g.RogueRange),LockDistance(g.StealthRange),Seconds(EmpyreanPlayer.WardInterval)),new(255,131,152)));
        if (ModLoader.HasMod("ThoriumMod"))
            tabs.Add(new(Text("Pages.Thorium"),Text("Pages.ThoriumInfo"),new(222,176,252)));
        armor=tabs.ToArray();
        wings=[
            new(Text("Pages.Travel"),Text("Pages.TravelInfo",g.WingSpeed,g.WingAcceleration),Ice),
            new(Text("Pages.Volley"),Text("Pages.VolleyInfo",Seconds(g.BladeTicks*1.25f),Seconds(g.BladeTicks),
                g.HealCap*3/4,g.HealCap,g.BladeDamage,g.ZenithRecovery),Gold)
        ];
        seal=[
            new(Text("Pages.Glove"),Text("SigilGlove",Lang.GetItemNameValue(glove),g.GauntletBonus,PressureState.DamagePerSecond(true),elementNote)+"\n"+
                (SigilGauntlet.Linked ? Text("SigilMix")+"\n" : SigilGauntlet.FireLinked ? Text("SigilFire")+"\n" : "")+
                Text("Pages.GloveInfo",100+g.SigilBoost,g.ZenithRecovery,ZenithPlayer.SwordBonus),Gold),
            new(Text("Pages.Unbound"),Text("SigilRule",100+g.SigilBoost,Seconds(Resonance.SigilPeriod),g.HasteLimit)+"\n"+
                Text("Pages.UnboundInfo",Seconds(Resonance.Hasted(Resonance.SigilPeriod,10000))),new(208,188,255)),
            new(Text("Pages.Link"),Text("SwordLink",g.ZenithRecovery,ZenithPlayer.SwordBonus)+"\n"+
                Text("Pages.LinkInfo",Seconds(ZenithRelease.PulsePeriod)),Ice)
        ];
        return summary;
    }
    private static void Display(ForgedPiece item,List<TooltipLine> lines,Page[] pages,int family)
    {
        var live=Main.HoverItem?.type==item.Type;
        bool expanded=ModContent.GetInstance<VortexDisplay>()?.ExpandedTips==true;
        int current=!expanded && live?Cursor.Read(family,pages.Length,Main.keyState.PressingShift(),Main.mouseRight||Main.mouseLeft):0;
        int index=family==1?lines.FindIndex(l=>l.Mod=="Terraria" && l.Name=="SetBonus"):-1;
        // A still-unworn armor piece can preview the set without claiming
        // its bonuses are active. Leave another mod's lines intact.
        bool active=index>=0 && lines[index].Text.Contains(summary,StringComparison.Ordinal);
        if(!active)index=lines.Count;
        var title=active?"Pages.Set":family==1?"Pages.Preview":"Pages.Accessory";
        for(int n=current;n<(expanded?pages.Length:current+1);n++){
            Page tab=pages[n];
            string header=Text(title,tab.Title,n+1,pages.Length);
            if(active && n==current){
                string original=lines[index].Text;
                int start=original.IndexOf(summary,StringComparison.Ordinal);
                int prefix=original.LastIndexOf('\n',start)+1;
                lines[index].Text=original[..prefix]+header+original[(start+summary.Length)..];
                lines[index++].OverrideColor=tab.Accent;
            }else lines.Insert(index++,new TooltipLine(item.Mod,"PZTitle"+n,header){OverrideColor=tab.Accent});
            lines.Insert(index++,new TooltipLine(item.Mod,"PZPage"+n,tab.Body));
        }
        if(!expanded)lines.Insert(index,new TooltipLine(item.Mod,"PZNext",Text("Pages.Next",pages[(current+1)%pages.Length].Title)){OverrideColor=Hint});
    }
    private static Page[] RelicPages(ZenithRelic piece)
    {
        var g=Tuning.Endgame;
        var source=piece.Inherited;
        bool cal=source!=null;
        float factor=1f+ZenithRelic.Extra;
        static string Num(float v)=>v.ToString("0.##");
        string Stat(int n)=>Num(n*factor);
        int basis=piece.Basis;
        string pairing=piece is ZenithRune && !cal ? Text("FlowerPair")
            : Text("RelicPair",Lang.GetItemNameValue(basis));
        string traits=piece switch {
            ZenithMirage=>Text(cal?"PouchStats":"ScopeStats",Stat(cal?15:10),Stat(cal?7:10),Stat(20))+
                (cal?"\n"+CalamityRelics.AmmoHint(source.Item):""),
            ZenithRune r=>(cal ? Text("TalismanStats",Stat(15),Stat(5),Stat(8),MathF.Round(60*factor)) :
                Text("FlowerStats",Stat(15),Stat(8)))+"\n"+Text("FlowerCalm")+" · "+Text("FlowerMagnet")+
                "\n"+Text("FlowerCloak")+"\n"+Text("FlowerToggle",Text(r.AutoMana?"Enabled":"Disabled")),
            ZenithPact=>Text("PactStats",Stat(25),Stat(cal?3:2),cal?5:2,ZenithPact.Sentries(cal))+
                (cal?"\n"+Text("PactCal"):""),
            _=>cal?Text("NanoStats",Stat(15)):Text("MirrorStats",Stat(12),ZenithPlayer.MirrorCap,Stat(2))
        };
        string path=Text("Relic"+piece.Form);
        return [
            new(Text("RelicSource"),Text("RelicBasis",Lang.GetItemNameValue(basis),g.GauntletBonus)+"\n"+traits+"\n"+pairing+
                "\n"+Text("RelicSummary",path,100+g.SigilBoost),Gold),
            new(Text("Pages.Unbound"),Text("RelicRelease",path,100+g.SigilBoost,
                Seconds(Resonance.SigilPeriod),g.HasteLimit),new(208,188,255)),
            new(Text("PressureUnbound"),Text("RelicPressure",path,PressureState.DamagePerSecond(true))+
                (PressureElements.Registered?"\n"+Text("PressureElements"):""),Ice)
        ];
    }

    internal static void Describe(ForgedPiece piece,List<TooltipLine> lines)
    {
        // Auric Tesla body and leg tooltips can delegate their own lines to
        // the equipped helmet. Only edit those lines for a real helm hover.
        if (piece is ZenithHelm && Main.HoverItem?.type != piece.Type &&
            ReferenceEquals(Main.LocalPlayer?.armor?[0]?.ModItem, piece))
            return;

        if(piece.Rank<11){
            JourneyText.Describe(piece,lines);
            if(Main.keyState.PressingShift() && !piece.NoSource)
                lines.Add(new TooltipLine(piece.Mod,"PZReturn",Text("Recycling")){OverrideColor=Hint});
            return;
        }
        if(piece is Component){
            // Every old fragment already explains Shimmer. Only pre-journey receipts need a note.
            if(piece.ArchivedFragment)
                lines.Add(new TooltipLine(piece.Mod,"PZLegacy",Text("LegacyFragment")){OverrideColor=Hint});
            return;
        }
        Set();
        var g=Tuning.Gear;
        if(piece is ZenithGear gear){
            int change=(piece switch { ZenithHelm=>g.HelmArmor, ZenithPlate=>g.PlateArmor, _=>g.LegArmor }) - gear.BaseDefense;
            if(change!=0 && lines.Find(t=>t.Mod=="Terraria"&&t.Name=="Defense") is {} def){
                int value=piece.Item.defense;
                def.Text=def.Text.Replace(value.ToString(),Math.Max(0,value+change).ToString());
            }
            string stats=piece switch {
                ZenithHelm=>Text("HelmStats",g.HelmPower,g.HelmCrit,g.Mana,g.HelmMinions),
                ZenithPlate=>Text("PlateStats",g.PlatePower,g.PlateCrit,g.Life,g.MeleeSpeed),
                _=>Text("LegStats",g.LegPower,g.LegCrit,g.LegSentries,g.AmmoSave)
            };
            int at=lines.FindIndex(t=>t.Mod=="Terraria" && (t.Name.StartsWith("Tooltip")||t.Name=="SetBonus"));
            lines.Insert(at<0?lines.Count:at,new TooltipLine(piece.Mod,"PZStats",stats));
            Display(piece,lines,armor,1);
        }else if(piece is ZenithWings)Display(piece,lines,wings,2);
        else if(piece is ZenithSigil)Display(piece,lines,seal,3);
        else if(piece is ZenithRelic relic)Display(piece,lines,RelicPages(relic),4+(int)relic.Form);
        if(piece.MissingMaterials || !piece.NoSource && Main.keyState.PressingShift())
            lines.Add(new TooltipLine(piece.Mod,"PZReturn",Text(piece.MissingMaterials?"NeedCal":"Recycling")){OverrideColor=Hint});
    }
}
