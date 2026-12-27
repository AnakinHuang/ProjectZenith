using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System.Collections.Generic;
using Terraria.ModLoader.IO;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.DataStructures;
using ProjectZenith.Common;

namespace ProjectZenith.Items;

public abstract class ZenithGear : ForgedPiece
{
    protected abstract int Defense { get; }
    internal int BaseDefense => Defense;
    public override void SetDefaults()
    {
        Item.width = 28;
        Item.height = 26;
        Item.defense = Defense;
        Item.value = Item.sellPrice(gold: 20);
        Item.rare = ModContent.RarityType<ZenithAureate>();
    }
}

[AutoloadEquip(EquipType.Head)]
public sealed class ZenithHelm : ZenithGear
{
    protected override int Defense => 56;
    public override void SetStaticDefaults()
    {
        ArmorIDs.Head.Sets.DrawHead[Item.headSlot] = false;
        // The item cycles through D, T, A, B, C. The equipped head uses the
        // separate _Head texture and the player's local visor selection.
        Main.RegisterItemAnimation(Type, new DrawAnimationVertical(2 * 60, 5));
        ItemID.Sets.AnimatesAsSoul[Type] = true;
    }

    public override void UpdateEquip(Player player)
    {
        var p = player.GetModPlayer<ZenithPlayer>();
        if (p.Helm) return;
        p.Helm = true;
        player.statDefense += Tuning.Gear.HelmArmor - Defense;
        player.GetDamage(DamageClass.Generic) += Tuning.Gear.HelmPower / 100f;
        player.GetCritChance(DamageClass.Generic) += Tuning.Gear.HelmCrit;
        player.statManaMax2 += Tuning.Gear.Mana;
        player.maxMinions += Tuning.Gear.HelmMinions;
    }

    public override bool IsArmorSet(Item head, Item body, Item legs) =>
        head.type == Type && body.type == ModContent.ItemType<ZenithPlate>() &&
        legs.type == ModContent.ItemType<ZenithGreaves>();

    public override void UpdateArmorSet(Player player)
    {
        var p = player.GetModPlayer<ZenithPlayer>();
        player.setBonus = GearText.Set();
        // The engine resets this flag each tick. Do not clear other sources.
        player.noKnockback = true;
        if (p.Full) return;
        p.Full = true;
        Empyrean.Equip(player);
        // Worlds with inverted Gills retain the native breath rules. Never
        // clear breathing from another item or write to the oxygen counters.
        if (!Main.getGoodWorld) player.gills = true;
        player.GetDamage(DamageClass.Generic) += Tuning.Gear.SetPower / 100f;
        player.maxMinions += Tuning.Gear.SetMinions;
        player.maxTurrets += Tuning.Gear.SetSentries;
        player.whipRangeMultiplier += Tuning.Gear.WhipReach / 100f;
    }
}

[AutoloadEquip(EquipType.Body)]
public sealed class ZenithPlate : ZenithGear
{
    protected override int Defense => 76;
    public override void SetStaticDefaults()
    {
        ArmorIDs.Body.Sets.HidesTopSkin[Item.bodySlot] = true;
        ArmorIDs.Body.Sets.HidesArms[Item.bodySlot] = true;
        ArmorIDs.Body.Sets.HidesHands[Item.bodySlot] = true;
        // The jump torso has a collar, but both pauldrons are separate cells.
        ArmorIDs.Body.Sets.showsShouldersWhileJumping[Item.bodySlot] = true;
    }
    public override void UpdateEquip(Player player)
    {
        var p = player.GetModPlayer<ZenithPlayer>();
        if (p.Plate) return;
        p.Plate = true;
        player.statDefense += Tuning.Gear.PlateArmor - Defense;
        player.GetDamage(DamageClass.Generic) += Tuning.Gear.PlatePower / 100f;
        player.GetCritChance(DamageClass.Generic) += Tuning.Gear.PlateCrit;
        player.GetAttackSpeed(DamageClass.Melee) += Tuning.Gear.MeleeSpeed / 100f;
        // Life is applied once in PostUpdateEquips after the set check.
    }
}

[AutoloadEquip(EquipType.Legs)]
public sealed class ZenithGreaves : ZenithGear
{
    protected override int Defense => 56;
    public bool StrideEnabled { get; private set; } = true;
    public override bool CanRightClick() => Main.keyState.PressingShift();
    public override bool ConsumeItem(Player player) => false;
    public override void RightClick(Player player)
    {
        StrideEnabled = !StrideEnabled;
        Item.NetStateChanged();
    }
    public override void SaveData(TagCompound tag) { base.SaveData(tag); if (!StrideEnabled) tag["StrideOff"] = true; }
    public override void LoadData(TagCompound tag) { base.LoadData(tag); StrideEnabled = !tag.GetBool("StrideOff"); }
    public override void NetSend(BinaryWriter writer) { base.NetSend(writer); writer.Write(StrideEnabled); }
    public override void NetReceive(BinaryReader reader) { base.NetReceive(reader); StrideEnabled = reader.ReadBoolean(); }
    public override void ModifyTooltips(List<TooltipLine> lines)
    {
        base.ModifyTooltips(lines);
        lines.Add(new TooltipLine(Mod, "ZenithStride", Language.GetTextValue(StrideEnabled
            ? "Mods.ProjectZenith.StrideOn" : "Mods.ProjectZenith.StrideOff",Tuning.Gear.Stride,Tuning.Gear.Acceleration)));
    }
    public override void PostDrawInInventory(SpriteBatch spriteBatch, Vector2 position, Rectangle frame,
        Color drawColor, Color itemColor, Vector2 origin, float scale)
    {
        // Use the same vanilla indicator and inventory scaling as Auric Tesla Cuisses.
        var dot = Terraria.GameContent.TextureAssets.Extra[20].Value;
        var cell = dot.Frame(1, 4, 0, StrideEnabled ? 1 : 2);
        float size = Main.inventoryScale;
        spriteBatch.Draw(dot, position + new Vector2(16f) * size, cell, Color.White,
            0f, cell.Size() * 0.5f, size, SpriteEffects.None, 0f);
    }

    public override void SetStaticDefaults() => ArmorIDs.Legs.Sets.HidesBottomSkin[Item.legSlot] = true;
    public override void UpdateEquip(Player player)
    {
        var p = player.GetModPlayer<ZenithPlayer>();
        if (p.Boots) return;
        p.Boots = true;
        player.statDefense += Tuning.Gear.LegArmor - Defense;
        p.Stride = StrideEnabled;
        if (StrideEnabled) player.moveSpeed += Tuning.Gear.Stride / 100f;
        player.GetDamage(DamageClass.Generic) += Tuning.Gear.LegPower / 100f;
        player.GetCritChance(DamageClass.Generic) += Tuning.Gear.LegCrit;
        player.maxTurrets += Tuning.Gear.LegSentries;
    }
}

[AutoloadEquip(EquipType.Wings)]
public sealed class ZenithWings : ForgedPiece
{
    private static int wingId = -1;
    internal static int RegisteredSlot => wingId;
    private static WingStats Solo => new(Tuning.Gear.SoloTime, 11.5f, 2.9f, true, 11.5f, 2.9f);
    public override void Load() => On_Player.GetWingStats += StatsFor;
    public override void Unload() {
        On_Player.GetWingStats -= StatsFor;
        wingId = -1;
    }
    public override void SetStaticDefaults() {
        wingId = Item.wingSlot;
        ArmorIDs.Wing.Sets.Stats[wingId] = new WingStats(390, 12f, 3.05f,
            true, ZenithFlight.HoverSpeed, ZenithFlight.HoverAcceleration);
    }
    // Never mutate the shared slot when alternating between players.
    private static WingStats StatsFor(On_Player.orig_GetWingStats orig, Player p, int id)
    {
        var active = orig(p, id);
        if (id <= 0 || wingId <= 0) return active;
        bool primary = id == wingId;
        if (!primary && (id != p.wingsLogic || !ZenithFlight.Hover(p))) return active;
        bool full = ZenithFlight.Boosted(p);
        if (primary && !full) return Solo;
        if (primary && Tuning.Gear.FlightTime == 390 && Tuning.Gear.HoverBoost == 100) return active;
        var maneuver = full ? new WingStats(Tuning.Gear.FlightTime, 12f, 3.05f, true,
            ZenithFlight.HoverSpeed * Tuning.Gear.HoverBoost / 100f,
            ZenithFlight.HoverAcceleration * Tuning.Gear.HoverBoost / 100f) : Solo;
        // Borrow only horizontal hover. Flight pools and regular speed belong
        // to the selected wings, including when the slot manager changes them.
        return primary ? maneuver : new WingStats(active.FlyTime, active.AccRunSpeedOverride,
            active.AccRunAccelerationMult, true, maneuver.DownHoverSpeedOverride, maneuver.DownHoverAccelerationMult);
    }
    public override void SetDefaults()
    {
        Item.width = 32;
        Item.height = 28;
        Item.accessory = true;
        Item.rare = ModContent.RarityType<ZenithAureate>();
        Item.value = Item.sellPrice(gold: 30);
    }
    // Keep the setting on the individual item, including its modded save and
    // inventory sync. Ground mode frees the wing slot for a different pair.
    public bool FlightEnabled => Item.wingSlot > 0;
    // Registration is by type. Decide whether the particular copy in
    // the player's hand may use this shoe slot at equip time.
    public override bool CanEquipAccessory(Player player, int slot, bool modded)
    {
        if (!modded || slot < 0 || !FlightEnabled || !ModLoader.HasMod("ShoeSlot")) return true;
        return LoaderManager.Get<AccessorySlotLoader>().Get(slot, player)?.Mod?.Name != "ShoeSlot";
    }
    private void Flight(bool enabled) => Item.wingSlot = enabled
        ? EquipLoader.GetEquipSlot(Mod, nameof(ZenithWings), EquipType.Wings) : -1;
    public override bool CanRightClick() => Main.keyState.PressingShift();
    public override bool ConsumeItem(Player player) => false;
    public override void RightClick(Player player)
    {
        Flight(!FlightEnabled);
        Item.NetStateChanged();
    }
    public override void PostDrawInInventory(SpriteBatch spriteBatch, Vector2 position, Rectangle frame,
        Color drawColor, Color itemColor, Vector2 origin, float scale) => ModePip.Draw(spriteBatch, position, FlightEnabled);
    public override void SaveData(TagCompound tag) { base.SaveData(tag); if (!FlightEnabled) tag["Ground"] = true; }
    public override void LoadData(TagCompound tag) { base.LoadData(tag); Flight(!tag.GetBool("Ground")); }
    public override void NetSend(BinaryWriter writer) { base.NetSend(writer); writer.Write(FlightEnabled); }
    public override void NetReceive(BinaryReader reader) { base.NetReceive(reader); Flight(reader.ReadBoolean()); }
    public override void ModifyTooltips(List<TooltipLine> tooltips)
    {
        base.ModifyTooltips(tooltips);
        tooltips.Add(new TooltipLine(Mod, "ZenithTravel", Language.GetTextValue(FlightEnabled
            ? "Mods.ProjectZenith.FlightMode" : "Mods.ProjectZenith.GroundMode", GearText.Seconds(Tuning.Gear.SoloTime), GearText.Seconds(Tuning.Gear.FlightTime))));
        if (FlightEnabled && tooltips.Exists(l=>l.Name=="PZPage0" && l.Mod==Mod.Name))
            tooltips.Add(new TooltipLine(Mod, "ZenithHover", Language.GetTextValue("Mods.ProjectZenith.HoverHelp")));
    }

    public override void UpdateAccessory(Player player, bool hideVisual)
    {
        var state = player.GetModPlayer<ZenithPlayer>();
        if (FlightEnabled) state.FlightPair = this;
        if (state.Wings) return;
        state.Wings = true;
        // Native held-key repeat is independent of the walking assist.
        player.autoJump = true;
        bool boosted = ZenithFlight.Boosted(player);
        player.accRunSpeed = Math.Max(player.accRunSpeed, boosted ? 9.5f : 9f);
        player.moveSpeed += Tuning.Gear.WingSpeed / 100f;
        player.noFallDmg = player.iceSkate = player.fireWalk = true;
        player.waterWalk = player.waterWalk2 = true;
        player.lavaImmune = player.lavaRose = true;
        player.lavaMax += 420;
        player.buffImmune[BuffID.OnFire] = true;
        player.buffImmune[BuffID.Burning] = true;
        int rocket = boosted ? 4 : FlightEnabled ? 0 : 2;
        if (player.rocketBoots == 0) player.rocketBoots = rocket;
        if (!hideVisual && player.vanityRocketBoots == 0) player.vanityRocketBoots = rocket;
        WingBootSupport.Apply(player, !FlightEnabled);
    }
    public override void VerticalWingSpeeds(Player player, ref float ascentWhenFalling,
        ref float ascentWhenRising, ref float maxCanAscendMultiplier, ref float maxAscentMultiplier, ref float constantAscend)
    {
        if (ZenithFlight.Maneuver(player, true, ref ascentWhenFalling, ref ascentWhenRising,
            ref maxCanAscendMultiplier, ref maxAscentMultiplier, ref constantAscend)) return;
        bool boosted = ZenithFlight.Boosted(player);
        ascentWhenFalling = 1f;
        ascentWhenRising = .17f;
        maxCanAscendMultiplier = boosted ? 1.4f : 1.2f;
        maxAscentMultiplier = boosted ? 3.35f : 3.25f;
        constantAscend = boosted ? .19f : .15f;
    }
}
