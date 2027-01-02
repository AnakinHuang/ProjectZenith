using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using ProjectZenith.Items;
using Terraria.ModLoader;
using Terraria.GameContent.ItemDropRules;

namespace ProjectZenith.Common;

public abstract class TrialBag : ModItem {
    internal abstract int Stage {get;}
    public sealed override string Texture=>"ProjectZenith/Remnant/"+Name;
    internal static int TypeFor(int stage)=>stage switch {
        1=>ModContent.ItemType<DawnBag>(), 2=>ModContent.ItemType<BlightBag>(),
        3=>ModContent.ItemType<NightfallBag>(),4=>ModContent.ItemType<HallowedBag>(),
        5=>ModContent.ItemType<HeroBag>(),6=>ModContent.ItemType<TerraBag>(),
        7=>ModContent.ItemType<CrownBag>(),8=>ModContent.ItemType<UnionBag>(),
        _=>throw new ArgumentOutOfRangeException(nameof(stage))
    };
    // Drop tables are built before JourneyForge.Groups registers the recipe IDs.
    internal static int GelFor(int stage)=>stage switch {
        1=>ModContent.ItemType<DawnGel>(), 2=>ModContent.ItemType<BlightGel>(),
        3=>ModContent.ItemType<NightfallGel>(),4=>ModContent.ItemType<SanctumGel>(),
        5=>ModContent.ItemType<HeroGel>(),6=>ModContent.ItemType<TerraGel>(),
        7=>ModContent.ItemType<CrownGel>(),8=>ModContent.ItemType<UnionGel>(),
        _=>throw new ArgumentOutOfRangeException(nameof(stage))
    };
    internal static int Count(int stage)=>stage==8?1:stage==1?3:4;
    public sealed override void SetStaticDefaults(){
        ItemID.Sets.BossBag[Type]=true;
        ItemID.Sets.PreHardmodeLikeBossBag[Type]=Stage<=3;
        Item.ResearchUnlockCount=3;
    }
    public sealed override void SetDefaults(){
        Item.width=Item.height=34;
        Item.maxStack=Item.CommonMaxStack;
        Item.consumable=true;Item.expert=true;Item.rare=ItemRarityID.Expert;
    }
    public sealed override bool CanRightClick()=>true;
    public sealed override void ModifyItemLoot(ItemLoot loot){
        loot.Add(ItemDropRule.Common(GelFor(Stage),1,Count(Stage),Count(Stage)));
        int coins=Stage switch{1=>1,2=>2,3=>3,4=>5,5=>6,6=>8,7=>12,_=>25};
        loot.Add(ItemDropRule.Common(ItemID.GoldCoin,1,coins,coins));
        if(Stage==8)loot.Add(new SpiritBagRoll());
    }
    public sealed override void PostUpdate(){
        Lighting.AddLight(Item.Center,new Vector3(.19f,.32f,.43f)*(.78f+.18f*MathF.Sin(Main.GlobalTimeWrappedHourly*4)));
    }
}
public sealed class DawnBag:TrialBag{internal override int Stage=>1;}
public sealed class BlightBag:TrialBag{internal override int Stage=>2;}
public sealed class NightfallBag:TrialBag{internal override int Stage=>3;}
public sealed class HallowedBag:TrialBag{internal override int Stage=>4;}
public sealed class HeroBag:TrialBag{internal override int Stage=>5;}
public sealed class TerraBag:TrialBag{internal override int Stage=>6;}
public sealed class CrownBag:TrialBag{internal override int Stage=>7;}
public sealed class UnionBag:TrialBag{
    internal override int Stage=>8;
    public override void ModifyTooltips(List<TooltipLine> lines){
        int odds=SpiritBagRoll.Odds;
        string line=GearText.Text(odds>0?"SoulPet.Chance":"SoulPet.Disabled",odds);
        lines.Add(new TooltipLine(Mod,"PZSoulChance",line){OverrideColor=new Color(131,229,229)});
    }
}

// Native boss bag reporting and instanced pickups. Keep receipts on the dying
// NPC only, never on the shared drop rule. Offline entrants collect at the desk.
public sealed class TrialPayout:GlobalNPC {
    public override bool InstancePerEntity=>true;
    public override bool AppliesToEntity(NPC npc,bool lateInstantiation)=>npc.ModNPC is TrialAvatar or ZenithGod;
    private readonly HashSet<string> issued=new(StringComparer.Ordinal);
    internal static void Settle(NPC n,Journal j,int stage,string name){
        if(!Main.expertMode)return;
        if(stage<8){
            j.Pending&=~(1<<stage);
            if(j.Prizes[stage]>0)j.Deliveries.Add(j.Prizes[stage]);
            j.Prizes[stage]=0;
        }
        if(!n.TryGetGlobalNPC<TrialPayout>(out var ledger)||!ledger.issued.Contains(name))
            j.Deliveries.Add(TrialBag.TypeFor(stage));
    }
    internal sealed class Drop(int stage):DropLocalPerClientAndResetsNPCMoneyTo0(TrialBag.TypeFor(stage),1,1,1,null){
        public override ItemDropAttemptResult TryDroppingItem(DropAttemptInfo info){
            var n=info.npc;
            if(n.ModNPC is ZenithGod {Rush:true})return new ItemDropAttemptResult{State=ItemDropAttemptResultState.DoesntFillConditions};
            if(SoulWorld.Host&&!info.IsInSimulation&&n.TryGetGlobalNPC<TrialPayout>(out var ledger)){
                bool[] original=n.playerInteraction;
                var only=new bool[original.Length];
                try{
                    foreach(var player in Main.ActivePlayers){
                        int id=player.whoAmI;
                        if(player.dead||player.ghost||!DuelField.Allows(id))continue;
                        if(n.ModNPC is ZenithGod god?!god.Enrolled(player):!TrialFight.Names.Contains(player.name)&&!original[id])continue;
                        if(!ledger.issued.Add(player.name))continue;
                        // The sky arena can vanish seconds later. Spawn at the participant.
                        only[id]=true;n.playerInteraction=only;
                        n.DropItemInstanced(player.position,player.Size,itemId,1,true);
                        only[id]=false;
                    }
                }finally{n.playerInteraction=original;}
            }
            return new ItemDropAttemptResult{State=ItemDropAttemptResultState.Success};
        }
    }
}
