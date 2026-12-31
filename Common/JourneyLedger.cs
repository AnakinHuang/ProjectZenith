using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using ProjectZenith.Items;
using Part=ProjectZenith.Common.Forge.Part;

namespace ProjectZenith.Common;

// A receipt is a tree of recipe keys and group-choice indices.
// Amounts and returnable items are always resolved from registered recipes.
// A changed or unavailable recipe disables recovery, never guesses a payment.
internal static class Ledger
{
    private sealed record Plan(int Type, int Key, Part[] Ingredients);
    private static readonly Dictionary<Recipe,Plan> byRecipe=new();
    private static readonly Dictionary<(int,int),Plan> plans=new();
    internal const int Max=256;
    internal static void Clear(){byRecipe.Clear(); plans.Clear();}
    private static string Name(int id) => id<ItemID.Count?ItemID.Search.GetName(id):ItemLoader.GetItem(id).FullName;
    internal static int Add(Recipe recipe,List<Part> items) {
        var plan=Remember(recipe.createItem.type,items);
        byRecipe.Add(recipe,plan);
        return plan.Key;
    }
    internal static int Archive(int type,List<Part> items)=>Remember(type,items).Key;
    private static Plan Remember(int type,List<Part> items){
        var key=17;
        foreach(var p in items){
            foreach(int id in p.Types)
                foreach(char ch in Name(id)+"|")key=unchecked(key*31+ch);
            key=unchecked(key*31+p.Stack);
        }
        if(plans.TryGetValue((type,key),out var old))return old;
        Plan plan=new(type,key,items.ToArray());
        plans.Add((type,key),plan);
        int opposite=TrialForge.Other(type);
        if(opposite!=0)plans.TryAdd((opposite,key),plan);
        return plan;
    }
    // Recolouring keeps the original bill and never adds a recursive receipt.
    internal static int Original(int type,int[] history){
        return history is {Length:>0} && plans.TryGetValue((type,history[0]),out var p) ? p.Type : type;
    }
    internal static int[] Record(RecipeItemCreationContext context) {
        if (!byRecipe.TryGetValue(context.Recipe,out var plan)) return null;
        List<int> codes=[plan.Key];
        foreach(var part in plan.Ingredients){
            var item=context.ConsumedItems.FirstOrDefault(v=>part.Types.Contains(v.type));
            if (item==null) return [];
            if (part.Types.Length>1)codes.Add(Array.IndexOf(part.Types,item.type));
            if(item.ModItem is ForgedPiece gear) {
                if(gear.History==null || gear.History.Length==0)return [];
                codes.AddRange(gear.History);
            }
        }
        return codes.Count<=Max?codes.ToArray():[];
    }
    internal static bool TryRead(int type,int[] codes,out List<Item> items,bool materialize=true) {
        items=materialize?new():null;
        if (codes==null || codes.Length==0 || codes.Length>Max)return false;
        int pos=0;
        bool Read(int id,List<Item> result,int depth) {
            if(depth>16 || pos>=codes.Length || !plans.TryGetValue((id,codes[pos++]),out var plan))return false;
            foreach(var part in plan.Ingredients){
                int slot=part.Types.Length==1?0:pos<codes.Length?codes[pos++]:-1;
                if((uint)slot>=part.Types.Length)return false;
                int key=part.Types[slot];
                if(key>=ItemID.Count && ItemLoader.GetItem(key) is ForgedPiece) {
                    if(!Read(key,result,depth+1))return false;
                } else result?.Add(new Item(key,part.Stack));
            }
            return true;
        }
        return Read(type,items,0)&&pos==codes.Length;
    }
}
