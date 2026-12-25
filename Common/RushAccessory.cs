using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

// UpdateAccessory is the functional slot boundary, including EVS. Never scan
// inventory or replay UpdateAccessory (which would double passive bonuses).
public sealed class RushAccessory : GlobalItem
{
    public override void UpdateAccessory(Item item,Player player,bool hideVisual)
    {
        if (item.ModItem?.Mod.Name=="CalamityMod")
            player.GetModPlayer<ZenithRush>().Gear.Equip(item.ModItem.Name);
        else if (item.type is ItemID.EoCShield or ItemID.Tabi or ItemID.MasterNinjaGear)
            player.GetModPlayer<ZenithRush>().Gear.Equip(item.type==ItemID.EoCShield?"EoCShield":
                item.type==ItemID.Tabi?"Tabi":"MasterNinjaGear");
    }
}

// Each family has one winner. Movement and contact are independent: a sash
// doesn't erase a shield, and duplicate scarves never square the reduction.
internal struct RushLoadout
{
    internal int Speed, Bash, ContactFrames;
    internal float Knockback;
    internal bool Fast, Scarf, Evasion, Amber, Pauldron, Diamond, Spirit, Sand, Ruler, Shell, Tortoise;
    private int engine;
    internal bool EngineOnly => engine!=0 && Speed==0;
    internal int Velocity => EngineOnly ? (engine==2?10:6) : Speed;
    internal int Recovery(int ticks) => EngineOnly ? ticks*(engine==2?7:8)/2 : Fast ? ticks*3/4 : ticks;
    internal void Offer(int speed) => Speed=Math.Max(Speed,speed);
    private void Shield(int speed,int bash,float kb,int frames)
    {
        Offer(speed);
        if (bash>Bash) { Bash=bash; Knockback=kb; }
        ContactFrames=Math.Max(ContactFrames,frames);
    }
    internal void Equip(string name)
    {
        switch (name) {
            case "EoCShield": Shield(8,30,9,4); break;
            case "Tabi": Offer(10); break;
            case "MasterNinjaGear": Offer(12); break;
            case "V8Engine": engine=Math.Max(engine,1); break;
            case "V8000Engine": engine=2; break;
            case "DeepDiver": Fast=true; Shield(10,35,.2f,16); break;
            case "CounterScarf": Scarf=true; Offer(10); break;
            case "EvasionScarf": Fast=Scarf=Evasion=true; Offer(15); break;
            case "OrnateShield": Shield(12,50,3,12); break;
            case "AsgardsValor": Shield(12,200,9,12); break;
            case "ShieldoftheHighRuler": Ruler=true; Shield(15,300,12,4); break;
            case "ElysianAegis": Shield(18,500,12,12); break;
            case "AsgardianAegis": Shield(20,1000,15,12); break;
            case "StatisNinjaBelt": Offer(15); break;
            case "StatisVoidSash": Offer(25); break;
            case "LeviathanAmbergris": Amber=true; break;
            case "SlagsplitterPauldron": Pauldron=true; break;
            case "DiamondOfTheDeep": Diamond=true; break;
            case "SeaSpiritAmulet": Spirit=true; break;
            case "SandCloak": Sand=true; break;
            case "GiantShell": Shell=true; break;
            case "GiantTortoiseShell": Tortoise=true; break;
        }
    }

    internal RushLoadout Resolve(int fargo)
    {
        var result=this;
        result.Offer(fargo switch { 1=>20, 2=>25, 4=>12, 5=>10, 6=>15, 7=>8, _=>0 });
        if (result.EngineOnly && engine==2) {
            result.Bash=900; result.Knockback=.4f; result.ContactFrames=14;
        }
        return result;
    }
}
