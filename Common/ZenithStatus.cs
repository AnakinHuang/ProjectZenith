using System;
using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;
using ProjectZenith.Buffs;

namespace ProjectZenith.Common
{
    // Equipment is authoritative. The indicators only report its state.
    public static class ZenithStatus
    {
        public static void Refresh(Player player, bool equipped)
        {
            // Read the current array after each native add/remove. Managers
            // can compact the bar, so never retain slot indices across calls.
            bool full=false;
            var rank=player.GetModPlayer<ZenithPlayer>().Rank;
            void Maintain(int type,int threshold=1)
            {
                int slot=player.buffType.AsSpan().IndexOf(type);
                if (!equipped || rank<threshold) {
                    if (slot>=0) player.DelBuff(slot);
                } else if (slot>=0) {
                    player.buffTime[slot]=3;
                } else if (!full) {
                    full=!player.buffType.AsSpan().Contains(0);
                    if (!full) player.AddBuff(type,3,true);
                }
            }
            Maintain(ModContent.BuffType<ZenithWard>(),2);
            Maintain(ModContent.BuffType<ZenithDodge>(),5);
            Maintain(ModContent.BuffType<ZenithGrace>());
            Maintain(ModContent.BuffType<ZenithApparition>());
            if(player.whoAmI==Main.myPlayer&&!Main.gameMenu)
                Maintain(ModContent.BuffType<RiftCooldown>(),5);
        }
    }
}

namespace ProjectZenith.Buffs
{
    public abstract class EquipmentStatus : ModBuff
    {
        protected static Common.ZenithPlayer State => Main.LocalPlayer.GetModPlayer<Common.ZenithPlayer>();
        protected static Common.Resonance Ward => State.Ward;
        public override void SetStaticDefaults()
        {
            Main.buffNoTimeDisplay[Type] = true;
            Main.buffNoSave[Type] = true;
        }
        public override bool RightClick(int buffIndex) => false;
    }
    public sealed class ZenithWard : EquipmentStatus
    {
        public override void ModifyBuffText(ref string name, ref string description, ref int rarityIndex)
        {
            using var scope=new Common.Ascent.Scope(Main.LocalPlayer);
            var ward = Ward;
            name += $" ({ward.Layers}/{Common.Ascent.Shields(State.Rank)})";
            description = ward.Layers == 0 ? Common.GearText.Text("WardEmpty") : Common.GearText.Text("WardValue",
                (int)System.Math.Round(100 * (1 - ward.Multiplier)));
            if (ward.Layers < Common.Ascent.Shields(State.Rank)) description += "\n" + Language.GetTextValue("Mods.ProjectZenith.WardNext",
                Common.GearText.Seconds(State.RealTicks(Common.Resonance.LayerTicks - ward.Meter)));
        }
    }
    public sealed class ZenithDodge : EquipmentStatus
    {
        public override void ModifyBuffText(ref string name, ref string description, ref int rarityIndex)
        {
            using var scope=new Common.Ascent.Scope(Main.LocalPlayer);
            if (!Ward.DodgeReady) description = Language.GetTextValue(Ward.Cooldown > 0
                ? "Mods.ProjectZenith.DodgeCooling" : "Mods.ProjectZenith.DodgeCharging",
                (State.RealTicks(Ward.DodgeWait) + 59) / 60);
        }
    }
    public sealed class ZenithApparition : EquipmentStatus
    {
        public override void ModifyBuffText(ref string name, ref string description, ref int rarityIndex)
        {
            if (Common.VortexDisplay.CurrentDetail!=Common.EffectDetail.Full)
                description = Language.GetTextValue("Mods.ProjectZenith.EffectsHidden");
            else if (Common.OpacityLink.Back.Effects<=0)
                description = Language.GetTextValue("Mods.ProjectZenith.EffectsOTC");
            else if (Main.LocalPlayer.GetModPlayer<Common.ZenithPlayer>().Hidden)
                description = Language.GetTextValue("Mods.ProjectZenith.ApparitionHidden");
        }
    }
    public sealed class ZenithGrace : EquipmentStatus
    {
        public override void ModifyBuffText(ref string name, ref string description, ref int rarityIndex)
        {
            if(State.Rank<11){description=Common.JourneyText.Set(State.Rank);return;}
            var g=Common.Tuning.Gear;
            description=Common.GearText.Text("GraceValues",g.MeleeSize,g.WhipReach,g.AmmoSave,g.ManaSave,
                Common.GearText.Text(Common.ZenithDive.BreathKey))+Common.ZenithDive.Describe(State.Rank);
        }
    }
}
