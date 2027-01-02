using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework.Graphics;
using Terraria.ModLoader.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using ProjectZenith.Common;

namespace ProjectZenith.Items
{
    public sealed class ZenithSoul : ModItem
    {
        internal bool Steering { get; private set; } = true;
        public override bool CanRightClick()=>Main.keyState.PressingShift();
        public override bool ConsumeItem(Player player)=>false;
        public override void RightClick(Player player){
            Steering=!Steering;
            Item.NetStateChanged();
        }
        public override void SaveData(TagCompound tag){
            if(!Steering)tag["SteeringOff"]=true;
        }
        public override void LoadData(TagCompound tag)=>Steering=!tag.GetBool("SteeringOff");
        public override void NetSend(BinaryWriter writer)=>writer.Write(Steering);
        public override void NetReceive(BinaryReader reader)=>Steering=reader.ReadBoolean();
        public override void PostDrawInInventory(SpriteBatch spriteBatch, Vector2 position, Rectangle frame,
            Color drawColor, Color itemColor, Vector2 origin, float scale)
            =>ModePip.Draw(spriteBatch,position,Steering);
        public override void SetStaticDefaults(){
            Item.ResearchUnlockCount=1;
            ItemID.Sets.ItemNoGravity[Type]=true;
            ItemID.Sets.ItemIconPulse[Type]=true;
        }
        public override void SetDefaults(){
            // The apparition is rendered by the player's back layer. It does
            // not need an invisible projectile or a slot in the summon queue.
            Item.DefaultToVanitypet(ProjectileID.None,ModContent.BuffType<Buffs.ZenithCompanion>());
            Item.width=Item.height=42;
            Item.value=Item.sellPrice(gold:5);
            Item.rare=ItemRarityID.Expert;
            Item.expert=true;
        }
        public override void UseStyle(Player player,Rectangle heldItemFrame){
            if(player.itemTime==0)player.GetModPlayer<SpiritBond>().UsedSoul=this;
            if(player.whoAmI==Main.myPlayer && player.itemTime==0)
                player.AddBuff(Item.buffType,3600);
        }
        public override void ModifyTooltips(List<TooltipLine> lines){
            if(Main.gameMenu || Main.myPlayer>=Main.maxPlayers || !Main.LocalPlayer.TryGetModPlayer<SpiritBond>(out var bond))return;
            lines.Add(new TooltipLine(Mod,"PZSoulSteering",GearText.Text(Steering?"SoulPet.SteerOn":"SoulPet.SteerOff")));
            lines.Add(new TooltipLine(Mod,"PZSoulCount",bond.Status()){OverrideColor=new Color(131,229,229)});
            if(Main.keyState.PressingShift()){
                lines.Add(new TooltipLine(Mod,"PZSoulGrowth",bond.Summary(true)));
            }else{
                if(bond.Bonded || bond.Kills==SpiritBond.Cap)
                    lines.Add(new TooltipLine(Mod,"PZSoulCurrent",bond.Summary(false)));
                else
                    lines.Add(new TooltipLine(Mod,"PZSoulNext",bond.Next()){OverrideColor=new Color(227,201,137)});
                if(!bond.Bonded)lines.Add(new TooltipLine(Mod,"PZSoulAway",GearText.Text("SoulPet.Away")){OverrideColor=new Color(177,182,206)});
                lines.Add(new TooltipLine(Mod,"PZSoulShift",GearText.Text("SoulPet.Shift")){OverrideColor=new Color(177,182,206)});
            }
        }
    }
}

namespace ProjectZenith.Buffs
{
    public sealed class ZenithCompanion : ModBuff
    {
        public override void SetStaticDefaults(){
            Main.vanityPet[Type]=true;
            Main.buffNoTimeDisplay[Type]=true;
        }
        public override void Update(Player player,ref int buffIndex)=>player.buffTime[buffIndex]=18000;
        public override void ModifyBuffText(ref string name,ref string description,ref int rarityIndex){
            if(Main.gameMenu || Main.myPlayer>=Main.maxPlayers || !Main.LocalPlayer.TryGetModPlayer<SpiritBond>(out var bond))return;
            description+="\n"+bond.Status()+"\n"+bond.Summary(false);
        }
    }
}
