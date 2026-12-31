using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ObjectData;
using ProjectZenith.Common;

namespace ProjectZenith.Keepsakes;

internal static class TrialMementos
{
    // The sheet and the saved world style use the same zero-based row.
    // Both faces of Blight and both faces of Hero use their parent's stage.
    internal const int Playable=8;
    internal static (int trophy,int lore) Pair(int row)=>row switch {
        0=>(ModContent.ItemType<RemnantPrototypeTrophy>(), ModContent.ItemType<RemnantPrototypeLore>()),
        1=>(ModContent.ItemType<RemnantBlightTrophy>(), ModContent.ItemType<RemnantBlightLore>()),
        2=>(ModContent.ItemType<RemnantNightfallTrophy>(), ModContent.ItemType<RemnantNightfallLore>()),
        3=>(ModContent.ItemType<RemnantHallowedTrophy>(), ModContent.ItemType<RemnantHallowedLore>()),
        4=>(ModContent.ItemType<RemnantHeroTrophy>(), ModContent.ItemType<RemnantHeroLore>()),
        5=>(ModContent.ItemType<RemnantTerraTrophy>(), ModContent.ItemType<RemnantTerraLore>()),
        6=>(ModContent.ItemType<RemnantZenithTrophy>(), ModContent.ItemType<RemnantZenithLore>()),
        7=>(ModContent.ItemType<ZenithGodTrophy>(), ModContent.ItemType<ZenithGodLore>()),
        _=>throw new ArgumentOutOfRangeException(nameof(row))
    };

    internal static void Register(NPCLoot loot,int stage){
        if(stage<1 || stage>Playable)return;
        loot.Add(new DropBasedOnExpertMode(ItemDropRule.DropNothing(),new TrialPayout.Drop(stage)));
        var (trophy,lore)=Pair(stage-1);
        loot.Add(new CommonDropNotScalingWithLuck(trophy,10,1,1));
        var first=new LeadingConditionRule(new FirstClear(stage));
        first.OnSuccess(new WorldLore(lore));
        loot.Add(first);
    }

    // NPCLoot_DropItems runs before TrialAvatar.OnKill commits TrialFight.Award.
    // Read the same persisted flag as the trial log, including on existing saves.
    internal sealed class FirstClear(int stage) : IItemDropRuleCondition {
        public bool CanDrop(DropAttemptInfo info)=>info.npc?.ModNPC is not ZenithGod {Rush:true}&&stage>=1 && stage<=Playable &&
            (SoulWorld.Beaten & (1<<stage))==0;
        public bool CanShowItemDropInUI()=>true;
        public string GetConditionDescription()=>Language.GetTextValue("Mods.ProjectZenith.Remnant.FirstTrialWin");
    }

    // The engine handles a private pickup per online player. Calamity lore
    // includes players who did not tag the boss. Preserve other mods' coin edits.
    internal sealed class WorldLore(int id) : CommonDrop(id,1,1,1) {
        public override ItemDropAttemptResult TryDroppingItem(DropAttemptInfo info){
            float coins=info.npc.value;
            try{
                CommonCode.DropItemLocalPerClientAndSetNPCMoneyTo0(info.npc,itemId,1,interactionRequired:false);
            }finally{info.npc.value=coins;}
            return new ItemDropAttemptResult{State=ItemDropAttemptResultState.Success};
        }
    }
}

public abstract class TrialTrophy : ModItem
{
    internal abstract int Row {get;}
    public sealed override void SetStaticDefaults()=>Item.ResearchUnlockCount=Row<TrialMementos.Playable?1:0;
    public sealed override void SetDefaults(){
        Item.DefaultToPlaceableTile(ModContent.TileType<RemnantPlaque>(),Row);
        Item.width=30; Item.height=30;
        Item.rare=ItemRarityID.Blue;
        Item.value=Item.sellPrice(gold:1);
    }
}

public sealed class RemnantPlaque : ModTile
{
    public override void SetStaticDefaults(){
        Main.tileFrameImportant[Type]=true;
        Main.tileLavaDeath[Type]=true;
        Main.tileSpelunker[Type]=true;
        TileID.Sets.DisableSmartCursor[Type]=true;
        TileID.Sets.FramesOnKillWall[Type]=true;
        TileObjectData.newTile.CopyFrom(TileObjectData.Style3x3Wall);
        TileObjectData.newTile.StyleHorizontal=false;
        TileObjectData.newTile.StyleWrapLimit=0;
        TileObjectData.newTile.StyleMultiplier=1;
        TileObjectData.newTile.CoordinateHeights=[16,16,16];
        // The source art is exactly 46 px high. Offset all nine pieces as a unit.
        TileObjectData.newTile.DrawYOffset=1;
        TileObjectData.addTile(Type);
        AddMapEntry(new Color(120,85,60),Language.GetText("MapObject.Trophy"));
        DustType=DustID.WoodFurniture;
    }
}

public abstract class TrialLore : ModItem
{
    internal abstract int Row {get;}
    internal string Memory=>this.GetLocalization("Memory").Value;
    public sealed override void SetStaticDefaults(){
        ItemID.Sets.ItemNoGravity[Type]=true;
        Item.ResearchUnlockCount=Row<TrialMementos.Playable?1:0;
    }
    public sealed override void SetDefaults(){
        Item.width=Item.height=20;
        Item.consumable=false;
        Item.rare=Row switch {
            0=>ItemRarityID.Blue,1=>ItemRarityID.Green,2=>ItemRarityID.LightRed,
            3=>ItemRarityID.Pink,4=>ItemRarityID.Lime,5=>ItemRarityID.Yellow,
            6=>ItemRarityID.Red,_=>ItemRarityID.Purple
        };
    }
    public sealed override void AddRecipes(){
        if(Row>=TrialMementos.Playable)return;
        CreateRecipe().AddIngredient(TrialMementos.Pair(Row).trophy)
            .AddTile(TileID.Bookcases).DisableDecraft().Register();
    }
    public sealed override void ModifyResearchSorting(ref ContentSamples.CreativeHelper.ItemGroup itemGroup){
        // Calamity 2.2.4 CalamityResearchSorting.LoreItems. No assembly dependency.
        if(ModLoader.HasMod("CalamityMod"))itemGroup=(ContentSamples.CreativeHelper.ItemGroup)12000;
    }
    public sealed override Color? GetAlpha(Color lightColor)=>Color.White;
    public sealed override bool CanUseItem(Player player)=>false;
    public sealed override void ModifyTooltips(List<TooltipLine> tooltips){
        if(!Main.keyState.IsKeyDown(Keys.LeftShift) && !Main.keyState.IsKeyDown(Keys.RightShift))return;
        int place=tooltips.FindIndex(IsShort);
        tooltips.RemoveAll(IsShort);
        if(place<0)place=tooltips.Count;
        int index=0;
        foreach(string line in Memory.Split('\n')){
            tooltips.Insert(place+index,new TooltipLine(Mod,"Memory"+index,line));
            index++;
        }
        static bool IsShort(TooltipLine l)=>l.Mod=="Terraria" && l.Name.StartsWith("Tooltip",StringComparison.Ordinal);
    }
}

public sealed class RemnantPrototypeTrophy : TrialTrophy { internal override int Row=>0; }
public sealed class RemnantBlightTrophy : TrialTrophy { internal override int Row=>1; }
public sealed class RemnantNightfallTrophy : TrialTrophy { internal override int Row=>2; }
public sealed class RemnantHallowedTrophy : TrialTrophy { internal override int Row=>3; }
public sealed class RemnantHeroTrophy : TrialTrophy { internal override int Row=>4; }
public sealed class RemnantTerraTrophy : TrialTrophy { internal override int Row=>5; }
public sealed class RemnantZenithTrophy : TrialTrophy { internal override int Row=>6; }
public sealed class ZenithGodTrophy : TrialTrophy { internal override int Row=>7; }

public sealed class RemnantPrototypeLore : TrialLore { internal override int Row=>0; }
public sealed class RemnantBlightLore : TrialLore { internal override int Row=>1; }
public sealed class RemnantNightfallLore : TrialLore { internal override int Row=>2; }
public sealed class RemnantHallowedLore : TrialLore { internal override int Row=>3; }
public sealed class RemnantHeroLore : TrialLore { internal override int Row=>4; }
public sealed class RemnantTerraLore : TrialLore { internal override int Row=>5; }
public sealed class RemnantZenithLore : TrialLore { internal override int Row=>6; }
public sealed class ZenithGodLore : TrialLore { internal override int Row=>7; }

