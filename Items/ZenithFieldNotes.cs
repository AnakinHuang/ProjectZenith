using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using ProjectZenith.Common;

namespace ProjectZenith.Items;

// Every copy is a normal grab bag, including copies bought after the first one.
public sealed class ZenithFieldNotes : ModItem
{
    private static readonly (int Type,int Count)[] Supplies=[
        (ItemID.Torch,20),(ItemID.Rope,40),(ItemID.LesserHealingPotion,3),(ItemID.RecallPotion,2)
    ];

    public override void SetStaticDefaults(){
        ItemID.Sets.OpenableBag[Type]=true;
        Item.ResearchUnlockCount=3;
    }

    public override void SetDefaults(){
        Item.width=32;
        Item.height=36;
        Item.maxStack=Item.CommonMaxStack;
        Item.rare=ItemRarityID.Blue;
        Item.consumable=true;
        Item.value=0;
    }

    public override void OnCreated(ItemCreationContext context){
        // A coin shop can leave the display price on its purchased clone.
        if(context is BuyItemCreationContext)Item.shopCustomPrice=null;
    }

    public override void ModifyItemLoot(ItemLoot loot){
        foreach(var (type,count) in Supplies)
            loot.Add(ItemDropRule.Common(type,1,count,count));
    }

    // The loose book has no sale value. Price the counter copy from the
    // loaded supplies, allowing for a discount card and best happiness.
    internal static Item Stock(){
        long basket=0;
        foreach(var (type,count) in Supplies)
            basket+=(long)Math.Max(0,new Item(type).value)*count;
        // At least 3 times normal resale, rounded up to a whole silver.
        int price=(int)Math.Clamp((3*basket+499)/500*100,Item.buyPrice(silver:30),int.MaxValue);
        return new Item(ModContent.ItemType<ZenithFieldNotes>()){shopCustomPrice=price};
    }

    private static readonly string Contents=string.Join("    ",Array.ConvertAll(Supplies,s=>$"[i:{s.Type}] ×{s.Count}"));
    private static readonly string[] Pages=["Door","Record","Forge","Travel","Combat","Unbound","Finale"];
    internal static string Text(string key,params object[] args)=>GearText.Text("FieldNotes."+key,args);

    // Read only the shared record. Hovering a sample in a shop or recipe
    // browser must never create a journal or reveal a hidden boss.
    private static string NextTrial(){
        int stage=RemnantStory.Next();
        if(stage==8)return Text((SoulWorld.Beaten&256)!=0?"Cleared":"LastDoor");
        string chapter=Chapters.Title(stage);
        foreach(var spirit in Chapters.All){
            if(spirit.Page!=stage || !spirit.Required || (SoulWorld.Offered&spirit.Bit)!=0)continue;
            if((SoulWorld.Collected&spirit.Bit)!=0)continue;
            string action=(SoulWorld.Loose&spirit.Bit)!=0?"Pickup":(SoulWorld.Miss&spirit.Bit)!=0?"Again":"Hunt";
            return Text(action,chapter,spirit.Name);
        }
        if(!SoulWorld.Page(stage))return Text("Offer",chapter);
        if(!JourneyForge.Open(stage))return Text("Gate",chapter,GearText.Text("Journey.Gate"+stage));
        return Text("Ready",chapter);
    }

    public override void ModifyTooltips(List<TooltipLine> lines){
        int page=Main.HoverItem?.type==Type
            ?GearText.Cursor.Read(-1,Pages.Length,Main.keyState.PressingShift(),Main.mouseRight||Main.mouseLeft):0;
        string tab=Pages[page];
        bool readingHere=Item.isAShopItem || Item.shopCustomPrice.HasValue || RemnantDesk.InShop;
        // The first line belongs to this item. Read the live translation just
        // like the pages, including while the old tooltip is still cached.
        var action=lines.Find(line=>line.Name=="Tooltip0");
        if(action!=null){
            action.Text=readingHere?Text("AtShop"):Tooltip.Value;
            action.OverrideColor=new Color(227,201,137);
        }
        void Add(string name,string value,Color? tint=null)=>
            lines.Add(new TooltipLine(Mod,"PZNotes"+name,value){OverrideColor=tint});
        Add("Title",Text("Heading",page+1,Pages.Length,Text(tab)),new Color(131,229,229));
        Add("Page",Text(tab+"Body"));
        if(page==0 && !Main.gameMenu)Add("Next",NextTrial(),new Color(227,201,137));
        if(tab=="Forge")Add("Route",Text(TrialForge.Mode.ToString()),new Color(227,201,137));
        if(tab=="Finale"){
            Add("Dark",Text(Chapters.Cal?"Abyss":"Night"));
            Add("Gate",Text("FinalGate",GearText.Text(Forge.Extended?"Journey.Gate11":"Journey.Gate7")),new Color(227,201,137));
        }
        Add("Flip",GearText.Text("Pages.Next",Text(Pages[(page+1)%Pages.Length])));
        if(page==0){
            Add("Supplies",Text("Packed")+"   "+Contents,new Color(227,201,137));
            if(!readingHere)Add("Shop",Text("Counter"),new Color(186,191,215));
        }
    }
}

// Only delivery is per character. Never consume a free delivery on the
// server, on a remote player or while the backpack has no space.
internal sealed class FieldNotesDelivery : ModPlayer
{
    private bool delivered,notified;
    private int retry;
    public override void Initialize(){
        delivered=notified=false;
        retry=0;
    }
    public override void SaveData(TagCompound tag){
        if(delivered)tag["received"]=true;
    }
    public override void LoadData(TagCompound tag)=>delivered=tag.GetBool("received");
    private bool Local=>Main.netMode!=NetmodeID.Server && Player.whoAmI==Main.myPlayer && ReferenceEquals(Player,Main.LocalPlayer);
    public override void OnEnterWorld(){
        notified=false;
        retry=!delivered && Local?15:0;
    }
    public override void PostUpdate(){
        if(retry<=0 || --retry>0 || !Local || delivered)return;
        retry=30;
        if(Main.gameMenu || !Player.active || Player.dead || Player.ghost)return;
        int type=ModContent.ItemType<ZenithFieldNotes>();
        for(int i=0;i<50;i++){
            var slot=Player.inventory[i];
            if(!slot.IsAir && (slot.type!=type || slot.stack>=slot.maxStack))continue;
            var book=new Item(type){newAndShiny=true};
            if(Player.GetItem(Player.whoAmI,book,GetItemSettings.NPCEntityToPlayerInventorySettings).IsAir){
                delivered=true;
                retry=0;
            }
            return;
        }
        if(!notified){
            notified=true;
            Main.NewText(ZenithFieldNotes.Text("Space"),new Color(131,229,229));
        }
    }
}
