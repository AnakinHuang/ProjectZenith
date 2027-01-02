using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using static ProjectZenith.Common.Chapters;
namespace ProjectZenith.Common;

public sealed partial class RemnantDesk {
    internal const int Tiles=24;
    private static List<RemnantTrade.Row> catalog;
    private static (ulong slots,ulong killed,int progress,int beaten,bool radiant,int world,bool calls,int filter,RemnantMode mode) stamp;
    private static string Coins(long copper){
        var parts=new List<string>(4);
        if(copper>=1000000)parts.Add(copper/1000000+T(" 铂","p"));
        if(copper/10000%100>0)parts.Add(copper/10000%100+T(" 金","g"));
        if(copper/100%100>0)parts.Add(copper/100%100+T(" 银","s"));
        if(copper%100>0||parts.Count==0)parts.Add(copper%100+T(" 铜","c"));
        return string.Join(" ",parts);
    }
    internal static List<RemnantTrade.Row> Catalog(Journal j,bool calls,int filter){
        int unlocked=0;
        for(int i=1;i<=7;i++)if(JourneyForge.Open(i))unlocked|=1<<i;
        if(Forge.Extended&&JourneyForge.Open(11))unlocked|=1<<11;
        var next=(j.Crafted,SoulWorld.Killed,unlocked,SoulWorld.Beaten,SoulWorld.RadiantVictory,SummonStock.Stamp,calls,filter,TrialForge.Mode);
        if(catalog==null||stamp!=next){
            catalog=RemnantTrade.Offers(j,calls);
            if(filter!=0)catalog.RemoveAll(entry=>entry.Stage!=filter);
            catalog.Sort((a,b)=>a.Stage==b.Stage?a.Key.CompareTo(b.Key):a.Stage.CompareTo(b.Stage));
            cursor.Cancel();stamp=next;
        }
        return catalog;
    }
    private static void Shop(Journal j){
        bool calls=cursor.View==DeskView.Summons;
        if(Button(29,102,182,40,T("材料回购","Materials"),!calls))cursor.Select(DeskView.Materials);
        if(Button(218,102,182,40,T("首领召唤物","Summons"),calls))cursor.Select(DeskView.Summons);
        calls=cursor.View==DeskView.Summons;
        string counter=TrialForge.Sold?T("手札 · 凝胶 · 出售","Notes · Gel · Sell"):T("手札 · 出售","Notes · Sell");
        if(Button(671,102,200,40,counter,false,false,true)){
            ReturnToKeeper(true);return;
        }
        if(Over(671,102,200,40))HoverItem(ModContent.ItemType<Items.ZenithFieldNotes>(),1);
        Text(T("按凝胶筛选","Gel tier"),409,122,87,muted,.8f);
        int filters=calls?9:8;
        if(Button(495,103,42,37,"<"))cursor.Select(cursor.View,(cursor.Filter+filters-1)%filters);
        if(Button(542,103,52,37,cursor.Filter==0?T("全部","All"):Roman[cursor.Filter],cursor.Filter!=0))
            cursor.Select(cursor.View);
        if(Button(599,103,42,37,">"))cursor.Select(cursor.View,(cursor.Filter+1)%filters);
        var rows=Catalog(j,calls,cursor.Filter);
        string group=cursor.Filter==0?T("全部阶位","All tiers"):Title(cursor.Filter);
        Text(group+"    /    "+rows.Count+T(" 种"," items"),45,180,300,gold,.91f);
        Pages(rows.Count,Tiles);
        int start=cursor.Page*Tiles,end=Math.Min(start+Tiles,rows.Count);
        if(rows.Count==0){
            bool filtered=cursor.Filter!=0;
            Center(filtered?T("此阶暂无商品","No items at this tier"):calls?T("尚未解锁召唤物","No summons unlocked"):
                T("尚未解锁回购","No materials unlocked"),48,280,472,gold,1.07f);
            Center(calls?T("击败对应首领后，即可在此兑换召唤物。","Defeat a boss to unlock its summon."):
                T("完成装备锻造后，即可在此回购对应材料。","Craft a piece of gear to unlock its materials."),46,320,480,pale);
            if(filtered&&Button(195,355,180,38,T("重置筛选","Show all tiers")))cursor.Select(cursor.View);
            Portrait(AscentKeeper.CurrentStage());
            Caption(T("天顶残魂","Zenith Remnant"),gold);
            Center(TrialForge.Sold?T("可前往凝胶柜台补充凝胶","Buy gel at the gel counter"):
                Main.expertMode?T("打开宝藏袋可获得对应凝胶","Open your bag for matching gel"):T("赢得试炼后，记得领取奖励","Collect your rewards after each trial"),571,411,282,sky,.85f);
            Footer(T("材料与召唤物各自解锁。","Materials and summons unlock separately."),
                T("邪染装备可在铁砧或铅砧处，用一枚邪染凝胶互转。","Swap evil variants at an anvil with one Blight Gel."),pale);
            return;
        }
        int ix=rows.FindIndex(start,end-start,r=>r.Key==cursor.Selected);
        if(ix<0){ix=start;cursor.Pick(rows[ix].Key);}
        for(int k=start;k<end;k++){
            int cell=k-start,x=42+82*(cell%6),y=203+63*(cell/6);
            var r=rows[k];
            bool hover=Over(x,y,77,58);
            if(Press(hover)){cursor.Pick(r.Key);ix=k;}
            Frame(x,y,77,58,k==ix?2:hover?1:0);
            Icon(r.Item,x+38,y+26,38);
            Text(Roman[r.Stage],x+6,y+45,25,k==ix?gold:pale,.66f);
            if(r.Count>1)Text(r.Count.ToString(),x+38,y+45,32,Color.White,.76f,1);
            if(hover)HoverItem(r.Item,r.Count);
        }
        InspectItem(rows[ix]);
    }
    private static void HoverItem(int type,int stack){
        Main.HoverItem=Terraria.ID.ContentSamples.ItemsByType[type].Clone();
        Main.HoverItem.stack=stack;
        Main.hoverItemName=Main.HoverItem.Name;
    }
    private static void InspectItem(RemnantTrade.Row row){
        int y=238+(int)(MathF.Sin(Main.GlobalTimeWrappedHourly*2.15f)*4);
        Icon(row.Item,713,y,86,2.5f);
        if(Over(663,191,100,100))HoverItem(row.Item,row.Count);
        int gel=TrialForge.Gel(row.Stage);
        var funds=RemnantTrade.Inspect(Main.LocalPlayer,row);
        bool can=funds.Enough(row);
        string item=Lang.GetItemNameValue(row.Item)+(row.Count>1?"  ×"+row.Count:"");
        Caption(item,Color.White);
        Icon(gel,587,366,27);
        Text(Lang.GetItemNameValue(gel)+"  ×"+row.Cost,606,367,167,funds.Held>=row.Cost?sky:warning,.84f);
        Text(T("持有 ","Have ")+funds.Held,774,367,79,pale,.75f,1);
        Icon(Terraria.ID.ItemID.GoldCoin,587,398,23);
        Text(Coins(row.Coins),606,398,177,funds.Money>=row.Coins?gold:warning,.92f);
        Text(T("单价","Price"),788,398,65,pale,.77f,1);
        bool confirm=cursor.Is(DeskIntent.Purchase,0,row);
        if(!can)cursor.Cancel();
        string missing=funds.Held<row.Cost?T("凝胶不足","Need gel"):funds.Money<row.Coins?T("钱币不足","Need coins"):T("需要找零空位","Need room for change");
        string action=!can?missing:confirm?T("确认购买","Confirm purchase"):T("购买","Buy");
        if(Button(574,418,279,35,action,confirm,!can,true)&&cursor.Accept(DeskIntent.Purchase,Main.GameUpdateCount,0,row))
            Request(SoulAction.Purchase,row.Key,row.Stage);
        string hint=!can?missing:confirm?T("再点一次，买下这一份。","Click again to buy one lot."):
            T("选择商品查看价格，悬停查看详情。","Select an item for the price. Hover for details.");
        Footer(T("背包余额   ","Carried coins   ")+Coins(funds.Money)+"    /    "+hint,
            cursor.View==DeskView.Summons?T("特殊召唤物只在对应世界出售。节日首领击败一次，全年有货。","Special summons require the right world. Beat a holiday boss once for year-round stock."):
            T("只收随身钱币和凝胶，货物送到脚边。滚轮翻页。","Pay with coins and gel in your inventory. Items drop at your feet. Scroll for more."),can?sky:warning);
    }
}
