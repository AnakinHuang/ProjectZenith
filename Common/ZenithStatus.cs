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
            void Maintain(int type)
            {
                int slot=player.buffType.AsSpan().IndexOf(type);
                if (!equipped) {
                    if (slot>=0) player.DelBuff(slot);
                } else if (slot>=0) {
                    player.buffTime[slot]=3;
                } else if (!full) {
                    full=!player.buffType.AsSpan().Contains(0);
                    if (!full) player.AddBuff(type,3,true);
                }
            }
            Maintain(ModContent.BuffType<ZenithWard>());
            Maintain(ModContent.BuffType<ZenithDodge>());
            Maintain(ModContent.BuffType<ZenithGrace>());
            Maintain(ModContent.BuffType<ZenithApparition>());
            if(player.whoAmI==Main.myPlayer&&!Main.gameMenu)
                Maintain(ModContent.BuffType<RiftCooldown>());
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
            var ward = Ward;
            name += $" ({ward.Layers}/3)";
            description = ward.Layers == 0 ? Common.GearText.Text("WardEmpty") : Common.GearText.Text("WardValue",
                (int)System.Math.Round(100 * (1 - ward.Multiplier)));
            if (ward.Layers < 3) description += "\n" + Language.GetTextValue("Mods.ProjectZenith.WardNext",
                Common.GearText.Seconds(State.RealTicks(Common.Resonance.LayerTicks - ward.Meter)));
        }
    }
    public sealed class ZenithDodge : EquipmentStatus
    {
        public override void ModifyBuffText(ref string name, ref string description, ref int rarityIndex)
        {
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
            var g=Common.Tuning.Gear;
            description=Common.GearText.Text("GraceValues",g.MeleeSize,g.WhipReach,g.AmmoSave,g.ManaSave,
                Common.GearText.Text(Main.getGoodWorld?"SeedBreath":"Breath"));
        }
    }
}
