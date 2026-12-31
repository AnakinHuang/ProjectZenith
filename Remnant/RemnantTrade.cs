using System;
using System.Linq;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using ProjectZenith.Items;
using static ProjectZenith.Common.Chapters;
namespace ProjectZenith.Common;

internal static class RemnantTrade {
    internal const int SummonOffset=10000;
    internal readonly record struct Row(int Key,int Item,int Count,int Stage,int Cost,int Coins);
    // Stable Chapter IDs. Mutant 3.4.0.8 / Souls DLC 1.3.0.2, pre-discount
    // gold. Equivalent PZ catalysts share their counterpart's price.
    private static readonly int[] ReferenceGold=[
        8,5,10,10,15,15,12,20,25,40,40,40,50,60,60,60,75,100,
        6,9,11,11,17,30,40,40,45,55,55,60,60,85,110,110,120,
        130,130,130,140,140,200,250,300,300,300,300,75,60,60,60,75,75,75,75
    ];
    internal static int Price(int id)=>Item.buyPrice(gold:ReferenceGold[id])/2;
    internal const int SealOffset=SummonOffset+100;
    internal static bool Unlocked(Journal j,TrialForge.Offer o){
        if(!JourneyForge.Open(o.Stage))return false;
        if(o.Rank>=7 && o.Rank<=11){
            if(o.Weapon)return j.Done(11,3)&&JourneyForge.Open(11);
            if(o.Rank==7&&!Forge.Extended)return j.Done(11,o.Slot);
            return j.Done(o.Rank,o.Slot);
        }
        return j.Done(o.Rank,o.Slot);
    }
    internal static List<Row> Offers(Journal j,bool summons){
        var rows=new List<Row>();
        var seen=new HashSet<int>();
        if(summons){
            foreach(var e in All){
                if(!SummonStock.Show(e)||!seen.Add(e.Call))continue;
                int stage=e.Section;
                while(stage>1 && (TrialForge.Sold?!JourneyForge.Open(stage):(SoulWorld.Beaten&(1<<stage))==0))stage--;
                int price=Price(e.Id);
                rows.Add(new(SummonOffset+e.Id,e.Call,1,stage,1,price));
            }
            if(SummonStock.Mech)
                rows.Add(new(SummonStock.MechKey,ItemID.MechdusaSummon,1,4,1,SummonStock.MechPrice/2));
            for(int k=1;k<=TrialSeal.Sunrise;k++){
                if(!TrialSeal.Unlocked(k))continue;
                // The Light trial precedes Unity Gel, so it uses the VII catalyst.
                rows.Add(new(SealOffset+k,TrialSeal.TypeFor(k),1,k==TrialSeal.Sunrise?7:k,1,TrialSeal.Full(k)/2));
            }
        }else{
            for(int i=0;i<TrialForge.Stock.Count;i++){
                var o=TrialForge.Stock[i];
                if(!Unlocked(j,o)|| !seen.Add(o.Type))continue;
                rows.Add(new(i,o.Type,o.Stack,o.Stage,o.Cost,o.Copper));
            }

        }
        return rows;
    }
    internal static int Count(Player p,int type){
        int count=0;for(int k=0;k<58;k++)if(p.inventory[k]?.type==type)count+=p.inventory[k].stack;
        return count;
    }
    private static readonly int[] Unit=[1,100,10000,1000000];
    internal readonly record struct Balance(int Held,long Money,bool Change){
        internal bool Enough(Row row)=>row.Cost>0&&row.Coins>0&&Held>=row.Cost&&Money>=row.Coins&&Change;
    }
    // Preview the exact slots Pay can use. No bank balances or ammo slots count as cash.
    internal static Balance Inspect(Player p,Row row){
        int free=0;
        long cash=0;
        for(int i=0;i<54;i++){
            var it=p.inventory[i];
            if(it.IsAir){free++;continue;}
            int c=it.type-ItemID.CopperCoin;
            if((uint)c>=4)continue;
            free++;
            cash+=(long)Unit[c]*it.stack;
        }
        long left=cash-row.Coins;
        for(int i=3;left>0&&i>=0;i--){
            long count=left/Unit[i];left%=Unit[i];
            int cap=Math.Max(1,ContentSamples.ItemsByType[ItemID.CopperCoin+i].maxStack);
            free-=(int)((count+cap-1)/cap);
        }
        return new(Count(p,TrialForge.Gel(row.Stage)),cash,free>=0);
    }
    // Inventory only. Plan every coin/change slot before changing either tender.
    internal static bool Pay(Player p,Row row){
        int type=TrialForge.Gel(row.Stage);
        if(row.Coins<=0||row.Cost<=0||Count(p,type)<row.Cost)return false;
        long total=0;var positions=new List<int>();
        for(int i=0;i<54;i++){
            var it=p.inventory[i];int coin=it.type-ItemID.CopperCoin;
            if((uint)coin>=4||it.IsAir)continue;
            total+=(long)Unit[coin]*it.stack;positions.Add(i);
        }
        if(total<row.Coins)return false;
        for(int i=50;i<54;i++)if(p.inventory[i].IsAir)positions.Add(i);
        for(int i=0;i<50;i++)if(p.inventory[i].IsAir)positions.Add(i);
        long change=total-row.Coins;
        var coins=new List<Item>();
        for(int c=3;c>=0;c--){
            long amount=change/Unit[c];change%=Unit[c];
            while(amount>0){
                Item item=new Item(ItemID.CopperCoin+c);
                item.stack=(int)Math.Min(amount,item.maxStack);coins.Add(item);
                amount-=item.stack;
            }
        }
        if(coins.Count>positions.Count)return false;
        var changes=new List<SoulWire.PaidSlot>();
        for(int i=0,left=row.Cost;i<58&&left>0;i++){
            var it=p.inventory[i];if(it.type!=type)continue;
            int n=Math.Min(left,it.stack);it.stack-=n;left-=n;
            int was=it.stack+n;if(it.stack<=0)it.TurnToAir();changes.Add(new(i,type,was));
        }
        // Do not touch empty slots beyond those used by the transaction.
        for(int k=0;k<positions.Count;k++){
            int i=positions[k];
            if(k>=coins.Count&&p.inventory[i].IsAir)continue;
            var before=p.inventory[i];
            p.inventory[i]=k<coins.Count?coins[k]:new Item();
            changes.Add(new(i,before.IsAir?0:before.type,before.stack));
        }
        SoulWire.Payments(p,changes);
        return true;
    }
    internal static void Grant(Player p,int type,int count){
        if(type<=0||count<=0)return;
        int i=p.QuickSpawnItem(p.GetSource_Misc("ZenithRemnant"),type,count);
        if(Main.netMode==NetmodeID.Server&&(uint)i<Main.maxItems){
            Main.item[i].playerIndexTheItemIsReservedFor=p.whoAmI;
            NetMessage.SendData(MessageID.ItemOwner,-1,-1,null,i);
        }
    }
    internal static bool Buy(Player p,Journal j,int key,int expectedStage){
        foreach(var row in Offers(j,key>=SummonOffset)){
            if(row.Key!=key||row.Stage!=expectedStage)continue;
            if(!Pay(p,row))return false;
            Grant(p,row.Item,row.Count);return true;
        }
        return false;
    }
    internal static void Victory(Journal j,int stage,int roll){
        if(stage<1||stage>7)return;
        // Keep the prior roll until explicit pickup, even if this new win pays a bag.
        int bit=1<<stage;
        if((j.Pending&bit)!=0){
            var prior=new Journal{Pending=bit};
            prior.Prizes[stage]=j.Prizes[stage];
            j.Backlog.Add(prior);
        }
        j.Wins|=bit;j.TrialWins++;
        j.Pending|=bit;
        j.Prizes[stage]=0;
        if(roll>=25)return;
        var pool=TrialForge.Stock.Where(o=>o.Stage==stage && (o.Rank<=7||o.Rank==12) &&
          (stage!=7||!Forge.Extended||!o.Weapon) && o.Type!=ItemID.Zenith).ToList();
        var missing=pool.Where(o=>!j.Done(o.Rank,o.Slot)).ToList();
        if(missing.Count>0)pool=missing;
        if(pool.Count>0)j.Prizes[stage]=pool[Main.rand.Next(pool.Count)].Type;
    }
    internal static int Due(Journal j){
        if(!Forge.Extended||!NPC.downedMoonlord||TrialForge.Sold||(j.Wins&128)==0)return 0;
        return j.Pages&~j.Claims&15;
    }
    internal static bool Owed(Journal j)=>j.UnityOwed>0||j.Pending!=0||Due(j)!=0||j.Backlog.Count!=0||j.Deliveries.Count!=0||j.StoredReward;
    internal static bool Claim(Player p,Journal j){
        bool done=false;
        foreach(var extra in j.Backlog)done|=Claim(p,extra);
        j.Backlog.Clear();
        foreach(int type in j.Deliveries){Grant(p,type,1);done=true;}
        j.Deliveries.Clear();
        while(j.UnityOwed>0){
            int n=Math.Min(9999,j.UnityOwed);
            Grant(p,TrialForge.Gel(8),n);
            j.UnityOwed-=n;done=true;
        }
        for(int r=1;r<=7;r++){
            if((j.Pending&(1<<r))==0)continue;
            j.Pending&=~(1<<r);
            Grant(p,TrialForge.Gel(r),TrialBag.Count(r));
            if(j.Prizes[r]>0)Grant(p,j.Prizes[r],1);
            j.Prizes[r]=0;done=true;
        }
        int due=Due(j);
        if(due!=0){
            j.Claims|=due;
            Grant(p,TrialForge.Gel(7),4*System.Numerics.BitOperations.PopCount((uint)due));done=true;
        }
        return done;
    }
}

