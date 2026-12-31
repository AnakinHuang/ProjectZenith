using System;
using Terraria;
using static ProjectZenith.Common.Chapters;
namespace ProjectZenith.Common;
internal static class RemnantStory {
    internal const string Root="Mods.ProjectZenith.Voices.";
    internal static string Say(int i,bool after)=>Terraria.Localization.Language.GetTextValue(
        Root+(after?"Won":"Challenge")+Math.Clamp(i,0,8));
    internal static string Finale(Journal j)=>(j.Wins&256)!=0?Say(8,true):
        j.Ascended?Terraria.Localization.Language.GetTextValue(Root+"Again"):Say(8,false);
    internal static int Next(){int i=1;while(i<=7&&(SoulWorld.Beaten&(1<<i))!=0)i++;return i;}
    internal static string Arrival=>T("天顶残魂已入驻","The Zenith Remnant has moved in");
    internal static string Invitation=>T("「门口那盏灯，是为我留的吗？我有件事，想当面问你。」",
        "“Did you leave that light on for me? There’s something I want to ask you.”");
    internal static string Introduction=>T("「我忘了自己的名字。可你一抬手，我就知道该替你挡哪一边。\n那些神魄里藏着我的记忆。让我看看，好吗？」",
        "“I’ve forgotten my name, but when you raise your hand I still know which side to guard.\nMay I see the spirits you found? They hold my memories.”");
    private static string SpiritHint(ulong bit,string name){
        if((SoulWorld.Collected&bit)!=0)return T("请在神魄册交付  ","Return in the Spirit Record  ")+name;
        if((SoulWorld.Loose&bit)!=0)return T("待拾取  ","Pick up  ")+name;
        if((SoulWorld.Miss&bit)!=0)return T("再胜一次必得神魄  ","Guaranteed next victory  ")+name;
        return T("尚未收集  ","Missing  ")+name;
    }
    internal static string FinalHint(Journal j){
        if(!j.Complete)return T("制作或拾取天顶战盔、胸甲、护胫、翅膀和天顶剑。",
            "Craft or pick up the final helm, plate, greaves, wings and the Zenith.");
        if(!JourneyForge.Open(11))return Forge.Extended?T("还需击败月亮领主、星流巨械和至尊女巫。","Defeat Moon Lord, the Exo Mechs and Supreme Calamitas."):
            T("还需击败月亮领主。","Defeat Moon Lord.");
        if((SoulWorld.Beaten&254)!=254)return T("还有试炼未完成。请在「神魄与试炼」查看七场胜利标记。","Check all seven wins in the spirit record.");
        foreach(var e in All)if(e.Required&&(SoulWorld.Offered&e.Bit)==0)
            return SpiritHint(e.Bit,e.Page>=12&&(SoulWorld.Killed&e.Bit)==0?T("深处的来客  ？","Unknown visitor  ?"):e.Name);
        foreach(int id in new[]{Sun,Moon})if((SoulWorld.Offered&B(id))==0)
            return SpiritHint(B(id),Name(id));
        return Finale(j);
    }
    internal static string Greeting(Player p){
        var j=SoulWorld.For(p);
        if(!SoulWorld.Met){
            if(TrialForge.Sold)return T("需要凝胶的话，来「残魂商店」的柜台找我。路上若捡到神魄，也请带回来给我看看。",
                "Need gel? Visit the counter in my shop. If you find a spirit on the road, bring it back to me.");
            return T("我在等一缕熟悉的光。拾起任意首领的第一枚天顶神魄，我就能想起更多。","Pick up the first Zenith Psyche a boss leaves behind. It may help me remember.");
        }
        if(!j.Debut)return Introduction;
        if(RemnantTrade.Owed(j))return T("给你留着呢。去「神魄与试炼」领奖吧，别让史莱姆先捡了。","Your loot’s safe. Claim it in the Spirit Record before a slime gets ideas.");
        if(j.Ascended)return Finale(j);
        return Say(Next()-1,true);
    }
}
