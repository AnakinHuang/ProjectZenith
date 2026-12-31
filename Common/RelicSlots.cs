using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using ProjectZenith.Items;

namespace ProjectZenith.Common;

// A restored loadout or slot provider can skip the inventory conflict check.
// Ignore only the redundant lower accessory. Do not move, erase or reforge it.
public sealed class RelicSlots : ModSystem
{
    public override void Load()
    {
        On_Player.GrantPrefixBenefits+=Prefix;
        On_Player.GrantArmorBenefits+=Armor;
        On_Player.ApplyEquipFunctional+=Functional;
    }
    public override void Unload()
    {
        On_Player.GrantPrefixBenefits-=Prefix;
        On_Player.GrantArmorBenefits-=Armor;
        On_Player.ApplyEquipFunctional-=Functional;
    }
    private static void Prefix(On_Player.orig_GrantPrefixBenefits orig,Player p,Item item)
    {
        if (!Redundant(p,item)) orig(p,item);
    }
    private static void Armor(On_Player.orig_GrantArmorBenefits orig,Player p,Item item)
    {
        if (!Redundant(p,item)) orig(p,item);
    }
    private static void Functional(On_Player.orig_ApplyEquipFunctional orig,Player p,Item item,bool hide)
    {
        if (Redundant(p,item)) return;
        if (item is not {IsAir:false} || Array.IndexOf(RelicForge.Flowers,item.type)<0 ||
            !Active(p,item.type,true)) {
            orig(p,item,hide);
            return;
        }
        // The four vanilla flowers may still be worn. Keep prefixes, other
        // mods' independent grants and auto-potion. Cap the correction at
        // the known overlap, including Calamity's Arcane Flower bonus.
        float cost=p.manaCost, power=p.GetDamage(DamageClass.Magic).Additive;
        int aggro=p.aggro;
        Item cloak=p.starCloakItem, manaCloak=p.starCloakItem_manaCloakOverrideItem;
        orig(p,item,hide);
        if (p.manaCost<cost) p.manaCost=Math.Min(cost,p.manaCost+ZenithRune.CostSaving);
        if (item.type==ItemID.ArcaneFlower) {
            if (p.aggro<aggro) p.aggro=Math.Min(aggro,p.aggro+400);
            float extra=p.GetDamage(DamageClass.Magic).Additive-power;
            if (Forge.Elemental!=null && extra>0)
                p.GetDamage(DamageClass.Magic)-=MathF.Min(extra,.05f);
        }
        if (item.type==ItemID.ManaCloak) {
            if (cloak?.ModItem is ZenithRune && p.starCloakItem==item) p.starCloakItem=cloak;
            if (manaCloak?.ModItem is ZenithRune && p.starCloakItem_manaCloakOverrideItem==item)
                p.starCloakItem_manaCloakOverrideItem=manaCloak;
        }
    }

    internal static bool Redundant(Player p,Item item) =>
        item is {accessory:true,IsAir:false} && RelicForge.IsBase(item.type) && Active(p,item.type,false);

    private static bool Active(Player p,int lower,bool flower)
    {
        bool Match(Item equipped)
        {
            if (equipped is not {IsAir:false}) return false;
            if (flower) return equipped.ModItem is ZenithRune r && r.FifthFlower;
            return equipped.ModItem is ZenithRelic relic && relic.Replaces(lower);
        }
        for (int i=3;i<10;i++)
            if (Match(p.armor[i]) && p.IsItemSlotUnlockedAndUsable(i)) return true;
        using var current=new Main.CurrentPlayerOverride(p);
        var loader=LoaderManager.Get<AccessorySlotLoader>();
        foreach (var slot in ModContent.GetContent<ModAccessorySlot>())
            if (Match(slot.FunctionalItem) && loader.ModdedIsSpecificItemSlotUnlockedAndUsable(slot.Type,p,false)) return true;
        return false;
    }
}
