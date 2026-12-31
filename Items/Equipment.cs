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
        if (Rank<11) {
            if(this is ZenithHelm) Item.headSlot=EquipLoader.GetEquipSlot(Mod,nameof(ZenithHelm),EquipType.Head);
            if(this is ZenithPlate) Item.bodySlot=EquipLoader.GetEquipSlot(Mod,nameof(ZenithPlate),EquipType.Body);
            if(this is ZenithGreaves) Item.legSlot=EquipLoader.GetEquipSlot(Mod,nameof(ZenithGreaves),EquipType.Legs);
            Item.value=Item.sellPrice(silver:Rank*Rank*5);
            Item.rare=Math.Min(11, Rank+1);
            return;
        }
        Item.value = Item.sellPrice(gold: 20);
        Item.rare = ModContent.RarityType<ZenithAureate>();
    }
}

[AutoloadEquip(EquipType.Head)]
public class ZenithHelm : ZenithGear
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
        p.Helm = true; p.HeadRank=Rank; p.BloodHead=Crimson;
        player.statDefense += Ascent.At(Rank).HelmArmor - Defense;
        player.GetDamage(DamageClass.Generic) += Ascent.At(Rank).HelmPower / 100f;
        player.GetCritChance(DamageClass.Generic) += Ascent.At(Rank).HelmCrit;
        player.statManaMax2 += Ascent.At(Rank).Mana;
        player.maxMinions += Ascent.At(Rank).HelmMinions;
    }

    public override bool IsArmorSet(Item head, Item body, Item legs) =>
        head.ModItem is ZenithHelm && body.ModItem is ZenithPlate && legs.ModItem is ZenithGreaves;

    public override void UpdateArmorSet(Player player)
    {
        var p = player.GetModPlayer<ZenithPlayer>();
        if (p.Full) return;
        p.CaptureSet();
        player.setBonus = p.Rank<11 ? JourneyText.Set(p.Rank) : GearText.Set();
        // The engine resets this flag each tick. Do not clear other sources.
        if(p.Rank>=6) player.noKnockback=true;
        p.Full = true;
        p.Ward.Limit(p.Rank);
        if (p.Rank>=2) Empyrean.Equip(player);
        ZenithDive.Equip(player,p.Rank);
        player.GetDamage(DamageClass.Generic) += Ascent.At(p.Rank).SetPower / 100f;
        player.maxMinions += Ascent.At(p.Rank).SetMinions;
        player.maxTurrets += Ascent.At(p.Rank).SetSentries;
        player.whipRangeMultiplier += Ascent.At(p.Rank).WhipReach / 100f;
    }
}

[AutoloadEquip(EquipType.Body)]
public class ZenithPlate : ZenithGear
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
        p.Plate = true; p.ChestRank=Rank;
        player.statDefense += Ascent.At(Rank).PlateArmor - Defense;
        player.GetDamage(DamageClass.Generic) += Ascent.At(Rank).PlatePower / 100f;
        player.GetCritChance(DamageClass.Generic) += Ascent.At(Rank).PlateCrit;
        player.GetAttackSpeed(DamageClass.Melee) += Ascent.At(Rank).MeleeSpeed / 100f;
        // Life is applied once in PostUpdateEquips after the set check.
    }
}

[AutoloadEquip(EquipType.Legs)]
public class ZenithGreaves : ZenithGear
{
    protected override int Defense => 56;
    public bool StrideEnabled { get; private set; } = true;
    internal void CopyStride(ZenithGreaves other)=>StrideEnabled=other.StrideEnabled;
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
            ? "Mods.ProjectZenith.StrideOn" : "Mods.ProjectZenith.StrideOff",Ascent.At(Rank).Stride,Ascent.At(Rank).Acceleration)));
    }
    public override void PostDrawInInventory(SpriteBatch spriteBatch, Vector2 position, Rectangle frame,
        Color drawColor, Color itemColor, Vector2 origin, float scale)
        => ModePip.Draw(spriteBatch, position, StrideEnabled);

    public override void SetStaticDefaults() => ArmorIDs.Legs.Sets.HidesBottomSkin[Item.legSlot] = true;
    public override void UpdateEquip(Player player)
    {
        var p = player.GetModPlayer<ZenithPlayer>();
        if (p.Boots) return;
        p.Boots = true; p.LegRank=Rank;
        player.statDefense += Ascent.At(Rank).LegArmor - Defense;
        p.Stride = StrideEnabled;
        if (StrideEnabled) player.moveSpeed += Ascent.At(Rank).Stride / 100f;
        player.GetDamage(DamageClass.Generic) += Ascent.At(Rank).LegPower / 100f;
        player.GetCritChance(DamageClass.Generic) += Ascent.At(Rank).LegCrit;
        player.maxTurrets += Ascent.At(Rank).LegSentries;
    }
}

[AutoloadEquip(EquipType.Wings)]
public class ZenithWings : ForgedPiece
{
    private static int wingId = -1;
    internal static int RegisteredSlot => wingId;
    private static WingStats Solo => new(Tuning.Endgame.SoloTime, 11.5f, 2.9f, true, 11.5f, 2.9f);
    public override void Load() { if(Rank==11) On_Player.GetWingStats += StatsFor; }
    public override void Unload() {
        if(Rank!=11) return;
        On_Player.GetWingStats -= StatsFor;
        wingId = -1;
    }
    public override void SetStaticDefaults() {
        if(Rank!=11) return;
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
        int rank=(p.equippedWings?.ModItem as ZenithWings)?.Rank ?? p.GetModPlayer<ZenithPlayer>().WingRank;
        if (rank<11 && primary) {
            var g=Ascent.At(rank);
            return new WingStats(full?g.FlightTime:g.SoloTime, Math.Min(12f,4f+rank), Math.Min(3f,.6f+.28f*rank),
                rank>=4,ZenithFlight.HoverSpeed*g.HoverBoost/100f,ZenithFlight.HoverAcceleration*g.HoverBoost/100f);
        }
        if (primary && !full) return Solo;
        if (primary && Tuning.Endgame.FlightTime == 390 && Tuning.Endgame.HoverBoost == 100) return active;
        var maneuver = full ? new WingStats(Tuning.Endgame.FlightTime, 12f, 3.05f, true,
            ZenithFlight.HoverSpeed * Tuning.Endgame.HoverBoost / 100f,
            ZenithFlight.HoverAcceleration * Tuning.Endgame.HoverBoost / 100f) : Solo;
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
        if (Rank<11) {
            Item.wingSlot=EquipLoader.GetEquipSlot(Mod,nameof(ZenithWings),EquipType.Wings);
            Item.value=Item.sellPrice(silver:Rank*Rank*7);
            Item.rare=Math.Min(11, Rank+1);
            return;
        }
        Item.rare = ModContent.RarityType<ZenithAureate>();
        Item.value = Item.sellPrice(gold: 30);
    }
    // Keep the setting on the individual item, including its modded save and
    // inventory sync. Ground mode frees the wing slot for a different pair.
    public bool FlightEnabled => Rank>=2 && Item.wingSlot > 0;
    // Registration is by type. Decide whether the particular copy in
    // the player's hand may use this shoe slot at equip time.
    public override bool CanEquipAccessory(Player player, int slot, bool modded)
    {
        if (!modded || slot < 0 || !FlightEnabled || !ModLoader.HasMod("ShoeSlot")) return true;
        return LoaderManager.Get<AccessorySlotLoader>().Get(slot, player)?.Mod?.Name != "ShoeSlot";
    }
    private void Flight(bool enabled) => Item.wingSlot = enabled && Rank>=2
        ? EquipLoader.GetEquipSlot(Mod, nameof(ZenithWings), EquipType.Wings) : -1;
    public override bool CanRightClick() => Rank>=2 && Main.keyState.PressingShift();
    public override bool ConsumeItem(Player player) => false;
    public override void RightClick(Player player)
    {
        Flight(!FlightEnabled);
        Item.NetStateChanged();
    }
    public override void PostDrawInInventory(SpriteBatch spriteBatch, Vector2 position, Rectangle frame,
        Color drawColor, Color itemColor, Vector2 origin, float scale)
    {
        if (Rank>=2) ModePip.Draw(spriteBatch, position, FlightEnabled);
    }
    public override void SaveData(TagCompound tag) { base.SaveData(tag); if (!FlightEnabled) tag["Ground"] = true; }
    public override void LoadData(TagCompound tag) { base.LoadData(tag); Flight(!tag.GetBool("Ground")); }
    public override void NetSend(BinaryWriter writer) { base.NetSend(writer); writer.Write(FlightEnabled); }
    public override void NetReceive(BinaryReader reader) { base.NetReceive(reader); Flight(reader.ReadBoolean()); }
    public override void ModifyTooltips(List<TooltipLine> tooltips)
    {
        base.ModifyTooltips(tooltips);
        if(Rank<11) return;
        tooltips.Add(new TooltipLine(Mod, "ZenithTravel", Language.GetTextValue(FlightEnabled
            ? "Mods.ProjectZenith.FlightMode" : "Mods.ProjectZenith.GroundMode", GearText.Seconds(Tuning.Endgame.SoloTime), GearText.Seconds(Tuning.Endgame.FlightTime))));
        if (FlightEnabled && tooltips.Exists(l=>l.Name=="PZPage0" && l.Mod==Mod.Name))
            tooltips.Add(new TooltipLine(Mod, "ZenithHover", Language.GetTextValue("Mods.ProjectZenith.HoverHelp")));
    }

    public override void UpdateAccessory(Player player, bool hideVisual)
    {
        var state = player.GetModPlayer<ZenithPlayer>();
        if (state.Wings) return;
        if (FlightEnabled) state.FlightPair = this;
        state.Wings = true;
        state.WingRank=Rank;
        state.BloodWing=Crimson;
        state.ShowPair=Rank==2 && !hideVisual;
        WingBootSupport.Equip(player,Rank,FlightEnabled,hideVisual);
    }
    // The Empress wing slot normally supplies its own airborne brake.
    // Our shared slot still respects the native one-second dash grace.
    public override void HorizontalWingSpeeds(Player player, ref float speed, ref float acceleration)
    {
        if (Rank>=7 && FlightEnabled && player.wingsLogic==wingId && player.timeSinceLastDashStarted>=60)
            player.runSlowdown *= 6f;
    }
    public override void VerticalWingSpeeds(Player player, ref float ascentWhenFalling,
        ref float ascentWhenRising, ref float maxCanAscendMultiplier, ref float maxAscentMultiplier, ref float constantAscend)
    {
        if (Rank<6 && (Rank<4 || !player.TryingToHoverDown)) {
            ascentWhenFalling=.85f; ascentWhenRising=.1f;
            maxCanAscendMultiplier=1f; maxAscentMultiplier=1.3f+Rank*.22f; constantAscend=.1f;
            return;
        }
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
