using System;
using System.Linq;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using ProjectZenith.Items;
using Part=ProjectZenith.Common.Forge.Part;
namespace ProjectZenith.Common;

public enum RemnantMode { Trials, Shop, NoGel }

internal static class TrialForge
{
    internal static RemnantMode Mode=>ModContent.GetInstance<ZenithBalance>().RemnantRoute;
    internal static bool Sold=>Mode!=RemnantMode.Trials;
    internal static bool Free=>Mode==RemnantMode.NoGel;
    internal static int Gel(int stage)=>stage==8?ModContent.ItemType<UnionGel>():JourneyForge.Gel[stage];
    internal static int Other(int type){
        if(type<=0 || JourneyForge.Gear[12]==null)return 0;
        int a=Array.IndexOf(JourneyForge.Gear[2],type);
        if(a>=0)return JourneyForge.Gear[12][a];
        int b=Array.IndexOf(JourneyForge.Gear[12],type);
        return b>=0?JourneyForge.Gear[2][b]:0;
    }
    internal static void ReverseRecipes(){
        foreach(int rank in new[]{2,12})foreach(int target in JourneyForge.Gear[rank]){
            Recipe.Create(target).AddIngredient(Other(target)).AddIngredient(Gel(2))
                .AddTile(TileID.Anvils).AddCondition(JourneyForge.Gate(2)).Register();
        }
    }
    internal static int Key(int rank,int slot)=>(rank-1)*4+slot;
    internal static ulong Bit(int rank,int slot)=>1UL<<Key(rank,slot);
    internal static bool Locate(int type,out int r,out int column){
        if(type>0)for(r=1;r<=12;r++){
            if(JourneyForge.Gear[r]!=null && (column=Array.IndexOf(JourneyForge.Gear[r],type))>=0)return true;
        }
        r=column=0;return false;
    }
    // Each historical plan stays readable independently of the current server payment mode.
    internal static List<Part> Price(int result,List<Part> r11){
        if(!Locate(result,out int r,out int j))return r11;
        var cost=new List<Part>(r11);
        if(Forge.Extended && r>=7 && r<=11){
            bool direct=r==11 && cost.Any(i=>i.Types.Contains(Gel(2)));
            if(r!=11)cost.Add(new(null,[Gel(7)]));
            if(direct){
                int q=cost.FindIndex(x=>x.Types.Contains(Gel(7)));
                cost[q]=cost[q] with{Stack=5};
            }
        }
        var free=cost.Where(x=>x.Group!=null || !JourneyForge.Gel.Contains(x.Types[0])).ToList();
        Ledger.Archive(result,r11);Ledger.Archive(result,cost);Ledger.Archive(result,free);
        return Free?free:cost;
    }
    internal static void Seal(Recipe recipe,int tile,Part[] paid){
        var normal=paid.ToList();
        var union=new List<Part>(normal){new(null,[Gel(8)])};
        Ledger.Archive(recipe.createItem.type,normal);Ledger.Archive(recipe.createItem.type,union);
        if(!Free)recipe.AddIngredient(Gel(8));
        recipe.AddTile(tile).AddCondition(JourneyForge.Gate(11)).Register();
        Ledger.Add(recipe,Free?normal:union);
    }
    // Rebuild this catalogue from the loaded recipes. Never trust client-supplied prices or item types.
    internal readonly record struct Offer(int Type,int Stack,int Stage,int Slot,int Rank,int Cost,int Copper,bool Weapon);
    internal static readonly List<Offer> Stock=new();
    internal static void Reset()=>Stock.Clear();
    internal static int Step(int rank)=>rank==12?2:Math.Min(7,rank);
    internal static void Index(int result,List<Part> parts,bool archive){
        bool gear=Locate(result,out int r,out int col);
        if(!gear){
            for(r=1;r<=7;r++)if((col=Array.IndexOf(JourneyForge.Metal[r],result))>=0)break;
            if(r>7){
                int[] red=[ModContent.ItemType<RedCrown>(),ModContent.ItemType<RedCoat>(),ModContent.ItemType<RedLeg>()];
                col=Array.IndexOf(red,result);if(col<0)return;r=12;
            }
        }
        // Direct forging includes all earlier plates. Re-offer only components belonging to this tier.
        int stage=Step(r);
        foreach(var part in parts)foreach(int type in part.Types){
            if(type<=0 || type==ItemID.Zenith || type==ItemID.TerraBlade || JourneyForge.Gel.Contains(type) ||
                ItemLoader.GetItem(type) is ForgedPiece)continue;
            bool sword=col==3 && gear && stage==7;
            int count=Math.Max(1,part.Stack);
            if(Stock.Any(o=>o.Type==type&&o.Rank==r&&o.Slot==col))continue;
            int value=ContentSamples.ItemsByType.TryGetValue(type,out var sample)?sample.value:0;
            int price=(int)Math.Clamp(Math.Max(1000L*stage, (long)value*count),1000,2000000);
            Stock.Add(new(type,count,stage,col,r,1,price,sword));
        }
    }
}
