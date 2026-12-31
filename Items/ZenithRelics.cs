using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria.DataStructures;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using ProjectZenith.Common;

namespace ProjectZenith.Items;

public abstract class ZenithRelic : ForgedPiece
{
    internal abstract Affinity Form { get; }
    internal ModItem Inherited => RelicForge.Inherited(this);
    internal int Basis => Inherited?.Type ?? (this switch {
        ZenithMirage => ItemID.ReconScope,
        ZenithRune rune => rune.Flower,
        ZenithPact => ItemID.PapyrusScarab,
        ZenithScroll => ModContent.ItemType<DuskbloodMirror>(),
        _ => throw new InvalidOperationException()
    });
    // A standalone Rune is a fifth flower. The receipt still controls refunds.
    internal bool FifthFlower => this is ZenithRune && Inherited==null;
    internal bool Replaces(int type) => !FifthFlower && type==Basis;

    public sealed override bool CanEquipAccessory(Player player,int slot,bool modded) =>
        ItemLoader.CanEquipAccessory(player,ContentSamples.ItemsByType[Basis],slot,modded);

    public sealed override bool CanAccessoryBeEquippedWith(Item equippedItem,Item incomingItem,Player player)
    {
        if (equippedItem.IsAir || incomingItem.IsAir) return true;
        // Map both operands before calling back into ItemLoader, including when
        // two different Zenith accessories are paired. Never re-enter a relic.
        var a=equippedItem.ModItem as ZenithRelic;
        var b=incomingItem.ModItem as ZenithRelic;
        if (equippedItem.type==incomingItem.type || a?.Replaces(incomingItem.type)==true ||
            b?.Replaces(equippedItem.type)==true) return false;
        var left=a==null ? equippedItem : ContentSamples.ItemsByType[a.Basis];
        var right=b==null ? incomingItem : ContentSamples.ItemsByType[b.Basis];
        // Mapping the exact crafting flower back to itself would impose the
        // duplicate-item ban on two distinct flowers. The outer loader still
        // checks the actual Rune pair, including other mods' restrictions.
        if (left.type==right.type) return a?.FifthFlower==true || b?.FifthFlower==true;
        return ItemLoader.CanAccessoryBeEquippedWith(player,left,right);
    }
    internal static float Extra => Tuning.Endgame.GauntletBonus/100f;
    public override void SetDefaults()
    {
        Item.width=32; Item.height=34;
        Item.accessory=true;
        Item.value=Item.sellPrice(gold:40);
        Item.rare=ModContent.RarityType<ZenithAureate>();
    }
    public sealed override void UpdateAccessory(Player p,bool hidden)
    {
        var state=p.GetModPlayer<ZenithPlayer>();
        if (!state.Wear(Form)) return;
        Grant(p,hidden,Inherited,state);
    }
    internal abstract void Grant(Player p,bool hidden,ModItem source,ZenithPlayer state);
}

public sealed class ZenithMirage : ZenithRelic
{
    internal override Affinity Form => Affinity.Vortex;
    // Reserve in the same pass and order as Calamity's other accessories.
    public override void UpdateEquip(Player player)
    {
        if (!Main.dedServ && player.whoAmI==Main.myPlayer && !TerraBotWard.Owns(player) &&
            Inherited is {} pouch) CalamityRelics.Reserve(pouch.Item);
    }
    internal override void Grant(Player p,bool hidden,ModItem source,ZenithPlayer state)
    {
        if (source!=null) {
            CalamityRelics.Pouch(source,p,hidden,Extra);
            state.AmmoPouch=source.Item;
            p.GetDamage(DamageClass.Ranged)+=.15f*Extra;
            p.GetCritChance(DamageClass.Ranged)+=7f*Extra;
        } else {
            // Recon Scope only zooms for these ammunition types.
            int ammo=p.HeldItem.useAmmo;
            if (ammo==AmmoID.Bullet || ammo==AmmoID.CandyCorn || ammo==AmmoID.Stake ||
                ammo==ItemID.Gel || ammo==AmmoID.Solution) p.scope=true;
            p.aggro-=400;
            p.GetDamage(DamageClass.Ranged)+=.10f*(1+Extra);
            p.GetCritChance(DamageClass.Ranged)+=10f*(1+Extra);
        }
    }
}

public sealed class ZenithRune : ZenithRelic
{
    internal override Affinity Form => Affinity.Nebula;
    internal int Flower => RelicForge.Flower(History);
    internal bool AutoMana {get; private set;}=true;
    public override void OnCreated(ItemCreationContext context)
    {
        base.OnCreated(context);
        // Use the actual talisman that paid for this craft, never the content sample.
        if (context is not RecipeItemCreationContext craft || Inherited is not {} source) return;
        foreach (var input in craft.ConsumedItems) {
            if (input.type!=source.Type || input.ModItem is not {} paid) continue;
            var settings=new TagCompound();
            paid.SaveData(settings);
            if (settings.ContainsKey("manaFlower")) AutoMana=settings.GetBool("manaFlower");
            break;
        }
    }
    public override void PostDrawInInventory(SpriteBatch spriteBatch, Vector2 position, Rectangle frame,
        Color drawColor, Color itemColor, Vector2 origin, float scale)
        => ModePip.Draw(spriteBatch, position, AutoMana);
    public override bool CanRightClick()=>Main.keyState.PressingShift();
    public override bool ConsumeItem(Player player)=>false;
    public override void RightClick(Player player) { AutoMana=!AutoMana; Item.NetStateChanged(); }
    public override void SaveData(TagCompound tag) { base.SaveData(tag); if(!AutoMana) tag["ManaOff"]=true; }
    public override void LoadData(TagCompound tag) { base.LoadData(tag); AutoMana=!tag.GetBool("ManaOff"); }
    public override void NetSend(BinaryWriter w) { base.NetSend(w); w.Write(AutoMana); }
    public override void NetReceive(BinaryReader r) { base.NetReceive(r); AutoMana=r.ReadBoolean(); }

    // All four flowers contribute the same cost term. The receipt selects
    // the refund only. Never replay the four accessories on the player.
    internal const float CostSaving=.08f, MagicBonus=.15f;
    internal override void Grant(Player p,bool hidden,ModItem source,ZenithPlayer state)
    {
        bool separate=p.manaFlower;
        float cost=p.manaCost, power=p.GetDamage(DamageClass.Magic).Additive;
        if (source!=null) {
            int mana=p.statManaMax2;
            float crit=p.GetCritChance(DamageClass.Magic);
            source.UpdateAccessory(p,hidden);
            p.statManaMax2+=(int)MathF.Round((p.statManaMax2-mana)*Extra);
            p.GetCritChance(DamageClass.Magic)+=(p.GetCritChance(DamageClass.Magic)-crit)*Extra;
        }
        // Take the largest contribution in each channel, then enhance once.
        // Existing bonuses from other slots stay outside this comparison.
        p.manaCost=cost-MathF.Max(CostSaving,cost-p.manaCost)*(1+Extra);
        ref var damage=ref p.GetDamage(DamageClass.Magic);
        float original=damage.Additive-power;
        damage+=MathF.Max(MagicBonus,original)*(1+Extra)-original;
        p.manaFlower=separate || AutoMana;
        p.aggro-=400;
        p.manaMagnet=true;
        p.starCloakItem=p.starCloakItem_manaCloakOverrideItem=Item;
    }
}

public sealed class ZenithPact : ZenithRelic
{
    internal override Affinity Form => Affinity.Stardust;
    internal static int Sentries(bool cal)=>cal?3:2;
    internal override void Grant(Player p,bool hidden,ModItem source,ZenithPlayer state)
    {
        // The Ogre flag resolves once after all accessories (+10% and one sentry).
        p.dd2Accessory=true;
        p.maxTurrets+=Sentries(source!=null)-1;
        p.maxMinions++; // One additional minion on top of Papyrus or Nucleogenesis.
        if (source!=null) {
            CalamityRelics.Equip(source,p,hidden);
            p.GetKnockback(DamageClass.Summon)+=3f*Extra;
            p.GetDamage(DamageClass.Summon)+=.25f*Extra;
        } else {
            // Vanilla minionKB is the flat Base term, unlike Nucleogenesis.
            p.GetKnockback(DamageClass.Summon).Base+=2f*(1+Extra);
            p.GetDamage(DamageClass.Summon)+=.15f+.25f*Extra;
            p.maxMinions++;
        }
    }
}

public sealed class ZenithScroll : ZenithRelic
{
    internal override Affinity Form => Affinity.Empyrean;
    internal override void Grant(Player p,bool hidden,ModItem source,ZenithPlayer state)
    {
        if (source!=null) {
            // Nanotech supplies its own stealth procs, crit window and native
            // Throwing bonus. Top up non-inheriting throws at the weapon hook.
            source.UpdateAccessory(p,hidden);
            state.Nanotech=true;
            if (Empyrean.Available && Extra>0) source.Mod.Call("AddRogueVelocity",p,.15f*Extra);
        } else DuskbloodMirror.Equip(p);
    }
}

// No Calamity dependencies. A held-item-only generic buff would leak into
// minions, old arrows and unrelated spells while holding a throwing knife.
public sealed class DuskbloodMirror : ModItem
{
    public override void SetDefaults()
    {
        Item.width=30; Item.height=32;
        Item.accessory=true;
        Item.rare=ItemRarityID.Yellow;
        Item.value=Item.sellPrice(gold:8);
    }
    public override void AddRecipes()=>CreateRecipe().AddIngredient(ItemID.BlackBelt)
        .AddIngredient(ItemID.DarkShard).AddIngredient(ItemID.Ruby,5).AddIngredient(ItemID.SoulofNight,10)
        .AddTile(TileID.TinkerersWorkbench).Register();
    internal static void Equip(Player p)
    {
        var z=p.GetModPlayer<ZenithPlayer>();
        if (z.Duskblood) return;
        z.Duskblood=true;
        p.aggro-=400;
        p.blackBelt=true;
    }
    public override void UpdateAccessory(Player p,bool hidden)=>Equip(p);
}
