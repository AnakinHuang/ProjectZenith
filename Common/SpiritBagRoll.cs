using System;
using System.Collections.Generic;
using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ModLoader;
using ProjectZenith.Items;

namespace ProjectZenith.Common;

// Resolve the host's live setting at opening time, even for an old unopened
// bag. No luck adjustment, world drop, first-clear roll or Rush payout.
internal sealed class SpiritBagRoll : IItemDropRule
{
    private static readonly Conditions.IsExpert Expert=new();
    internal static int Odds=>Math.Clamp(ModContent.GetInstance<ZenithBalance>().SpiritOdds,0,100000);
    public List<IItemDropRuleChainAttempt> ChainedRules { get; }=new();
    public bool CanDrop(DropAttemptInfo info)=>info.item==ModContent.ItemType<UnionBag>() &&
        (info.IsExpertMode || info.IsMasterMode) && Odds>0;
    public ItemDropAttemptResult TryDroppingItem(DropAttemptInfo info){
        if(!CanDrop(info))return new(){State=ItemDropAttemptResultState.DoesntFillConditions};
        if(info.rng.Next(Odds)!=0)return new(){State=ItemDropAttemptResultState.FailedRandomRoll};
        if(!info.IsInSimulation)CommonCode.DropItem(info,ModContent.ItemType<ZenithSoul>(),1);
        return new(){State=ItemDropAttemptResultState.Success};
    }
    public void ReportDroprates(List<DropRateInfo> drops,DropRateInfoChainFeed rates){
        int odds=Odds;
        if(odds==0)return;
        rates.AddCondition(Expert);
        float chance=1f/odds;
        drops.Add(new DropRateInfo(ModContent.ItemType<ZenithSoul>(),1,1,rates.parentDroprateChance*chance,rates.conditions));
        Chains.ReportDroprates(ChainedRules,chance,drops,rates);
    }
}
