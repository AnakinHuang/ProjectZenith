using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using static ProjectZenith.Common.Chapters;
namespace ProjectZenith.Common;

public sealed partial class RemnantDesk {
    private static int Bits(ulong value)=>System.Numerics.BitOperations.PopCount(value);
    private static List<Chapters.Entry> leaves;
    private static int leafIndex;
    internal static bool ExtraChapter=>All.Any(e=>e.Exists&&e.Page>=8);
    private static void Tiers(Journal j){
        int tier=TrialScale.Reached(j.TrialPieces);
        int mode=TrialAvatar.Mode(),diff=TrialFight.Difficulty;
        if(Button(29,102,182,40,T("材料回购","Materials")))cursor.Select(DeskView.Materials);
        if(Button(218,102,182,40,T("首领召唤物","Summons")))cursor.Select(DeskView.Summons);
        if(Button(407,102,220,40,T("前往第七阶","Open trial VII"),false,false,true))cursor.Chapter(7);
        Text(T("第七阶 · 本世界淬炼记录","VII  /  Your record in this world"),44,176,470,gold,1.05f);
        var slots=new[]{T("战盔","Helm"),T("胸甲","Plate"),T("护胫","Greaves")};
        for(int i=0;i<3;i++){
            int level=TrialScale.Piece(j.TrialPieces,i),x=42+i*163;
            Box(x,201,155,75,new Color(25,44,65));
            Center(slots[i],x,219,155,pale);
            Center(TrialScale.Name(level),x,251,155,level==3?gold:sky,1.05f);
        }
        int party=TrialParty.LifeCount(1);
        string label=party>1?T($"{party} 人生命 ",$"{party}P HP "):T("单人生命 ","Solo HP ");
        for(int i=0;i<4;i++){
            var v=TrialScale.Budget(diff,mode,i,party);
            int y=286+40*i;
            Box(42,y,481,36,i==tier?new Color(29,83,90):new Color(34,34,56));
            Text(TrialScale.Name(i),54,y+18,110,i==tier?gold:pale);
            int rate=TrialAvatar.SuitLifeRate(TrialAvatar.RankOf(7,mode,i));
            int hp=TrialAvatar.ArmouredLife(v.hp,TrialAvatar.SoloEstimate(v.hp),rate);
            Text(label+hp.ToString("N0"),169,y+18,199,pale,.82f);
            Text(i==tier?T("本次挑战","Current"):i<tier?T("已达成","Reached"):T("未达成","Locked"),377,y+18,137,i<=tier?sky:muted,.8f,1);
        }
        Portrait(7);Caption(T("最高通关  ·  ","Best clear  /  ")+(j.BestVII<0?T("暂无","None"):TrialScale.Name(j.BestVII)),gold);
        if(Button(574,402,278,43,T("返回商店","Back to shop")))cursor.Select(DeskView.Materials);
        Footer(TrialScale.Progress(j),T("本世界锻造或拾取即记录。三件取共同档，换装不降档，金源封顶。","Craft or collect here. The lowest of your three best tiers counts, up to Auric."),sky);
    }
    private static void Record(Journal j){
        for(int s=1;s<=8;s++){
            bool win=(SoulWorld.Beaten&(1<<s))!=0;
            int x=29+(s-1)*106;
            string name=s==8?T("终章","Finale"):Title(s);
            if(Button(x,101,100,42,name,stage==s))cursor.Chapter(s);
            if(win)Box(x+23,139,54,3,sky);
        }
        if(stage==8&&cursor.View!=DeskView.Souls&&!ExtraChapter)cursor.Select(DeskView.Souls);
        if(cursor.View==DeskView.Souls){Final(j);return;}
        if(leaves==null||leafIndex!=stage){
            leaves=All.Where(e=>e.Exists&&Math.Min(8,e.Page)==stage).ToList();leafIndex=stage;
        }
        ulong required=0,offer=0;
        foreach(var e in leaves){if(e.Required)required|=e.Bit;offer|=e.Bit;}
        ulong ready=offer&SoulWorld.Collected&~SoulWorld.Offered;
        int left=Bits(required&~SoulWorld.Offered),total=Bits(required);
        Text(T("本章必交","Required")+$"   {total-left} / {total}",46,180,168,gold);
        Box(219,177,126,5,new Color(48,61,90));
        Box(219,177,total==0?126:126*(total-left)/total,5,sky);
        Pages(leaves.Count,5);
        for(int i=0;i<5;i++){
            int ix=cursor.Page*5+i;if(ix>=leaves.Count)break;
            var e=leaves[ix];ulong b=e.Bit;int y=204+50*i;
            bool bank=(SoulWorld.Collected&b)!=0,paid=(SoulWorld.Offered&b)!=0,known=(SoulWorld.Killed&b)!=0;
            Box(41,y,490,45,paid?new Color(24,56,69):bank?new Color(60,43,60):new Color(25,37,64));
            Box(41,y,3,45,paid?sky:bank?gold:new Color(56,74,113));
            Icon(ModContent.ItemType<Psyche>(),65,y+22,26);
            Text(e.Page>=12&&!known?T("深处的来客  ？","Unknown visitor  ?"):e.Name,88,y+22,206,known?Color.White:pale,.92f);
            Center(e.Required?T("必交","Required"):T("额外","Extra"),300,y+22,82,e.Required?gold:muted,.75f);
            string state=paid?T("已交付","Returned"):bank?T("可交付","Collected"):(SoulWorld.Loose&b)!=0?T("待拾取","Pick it up"):
                (SoulWorld.Miss&b)!=0?T("下次必掉","Guaranteed next"):T("尚未击败","Undefeated");
            Text(state,387,y+22,130,paid?sky:bank?gold:pale,.83f,1);
        }
        Portrait(stage);
        bool cleared=(SoulWorld.Beaten&(1<<stage))!=0;
        Caption(stage==8?Title(8):Title(stage)+"   /   "+(cleared?T("已通关","Cleared"):T("残影","Echo")),gold);
        int count=Bits(ready);
        if(Button(573,352,281,41,count==0?T("暂无可交付","Nothing to offer"):(cursor.Is(DeskIntent.Offer,ready)?T("确认交付","Confirm offering"):T("交付本章","Offer chapter"))+"  ×"+count,cursor.Is(DeskIntent.Offer,ready),count==0)){
            if(cursor.Accept(DeskIntent.Offer,Main.GameUpdateCount,ready))Request(SoulAction.Offer,stage);
        }
        if(stage==8){
            if(Button(573,405,281,41,T("前往光与暗","Light & Dark"),false,false,true))cursor.Select(DeskView.Souls);
            Footer(RemnantStory.Finale(j),T("交齐主册神魄后，在「光与暗」核对装备和双魂。","Check your gear and both souls under Light & Dark."),sky);
            return;
        }
        bool can=SoulWorld.Ready(stage)&&!DuelField.Running;
        bool briefing=cursor.Is(DeskIntent.Challenge)&&can;
        string act=briefing?T("进入备战","Prepare trial"):can?T("发起挑战","Challenge"):!SoulWorld.Met?T("先收存一枚神魄","Collect your first spirit"):
            left>0?T("神魄未交齐","Offer all required spirits"):!JourneyForge.Open(stage)?T("世界进度不足","World gate locked"):T("先通过上一场","Clear the previous trial");
        if(!can&&cursor.Is(DeskIntent.Challenge))cursor.Cancel();
        if(Button(573,405,281,41,act,briefing,!can,true)){
            if(cursor.Accept(DeskIntent.Challenge,Main.GameUpdateCount)){
                DuelHud.Prepare(keeper,stage);Close();return;
            }
            briefing=true;
        }
        if(briefing){Briefing();return;}
        string drop=(Main.expertMode?T("袋内 ","Bag · "):"")+Lang.GetItemNameValue(TrialForge.Gel(stage))+" ×"+TrialBag.Count(stage);
        if(stage==7&&Cal){
            string best=j.BestVII<0?T("未通关","None"):TrialScale.Name(j.BestVII);
            Footer(T("本场 ","This trial ")+TrialScale.Name(TrialScale.Reached(j.TrialPieces))+T("    ·    最高通关 ","    /    Best clear ")+best+"    ·    "+drop,
                TrialScale.Progress(j)+T("   ·   按发起人在本世界的记录锁定","   /   The challenger sets this tier"),sky);return;
        }
        Footer(RemnantStory.Say(stage,(j.Wins&(1<<stage))!=0),
            T("通关  ·  ","Victory  ·  ")+drop+(stage==1?T("   /   克苏鲁之眼的神魄首次必得。","   /   The Eye’s first defeat guarantees its Psyche."):
            SoulWorld.Killed==0?T("   /   本世界首枚普通神魄必得。","   /   The first Psyche in this world is guaranteed."):
            T("   /   普通神魄通常为 75%，落空后再胜该首领必得。","   /   Usually 75%. Miss once, then beat the same boss for a guaranteed Psyche.")),sky);
    }
    private static void Briefing(){
        int mode=TrialAvatar.Mode(),difficulty=TrialFight.Difficulty;
        int turns=TrialAvatar.SweepTurns(stage,difficulty==3&&mode==3);
        string spell=Lang.GetItemNameValue(TrialAvatar.SpellType(stage));
        int blocks=Ascent.Shields(stage),dodge=stage>=5?1:0;
        int seconds=TrialPressure.Time(stage)/60;
        string extra=seconds>0?T($"  ·  威压 {seconds} 秒",$"  /  Pressure {seconds}s"):T("  ·  收招后反击","  /  Counter after spin");
        if(stage>=5)extra+=T("  ·  首轮后及回光后 8% 召龙","  /  Dragon after opener & 8% after heal");
        int bracket=mode>0?TrialAvatar.Bracket(Main.LocalPlayer,stage):0;
        if(stage==7&&mode!=0)extra="  ·  "+TrialScale.Name(bracket)+"  ·  "+(bracket switch{
            0=>T("基础剑式","Basic cuts"),1=>T("天顶龙","Dragon"),2=>T("错时双黑洞与反击","Twin wells + counter"),_=>T("完整招式","Full kit")});
        int rank=TrialAvatar.RankOf(stage,mode,bracket);
        int count=TrialParty.LifeCount(1);
        string hpLabel=count>1?T($"{count} 人",$"{count}P"):T("单人","Solo");
        var preview=TrialAvatar.Stats(stage,difficulty,count,mode,bracket);
        preview.hit=TrialDamage.For(stage,mode,bracket).Floor(preview.hit);
        int raw=preview.hp,external=TrialAvatar.SoloEstimate(raw);
        int rate=TrialAvatar.SuitLifeRate(rank),estimate=TrialAvatar.ArmouredLife(raw,external,rate);
        string label=mode switch{3=>T("死亡","Death"),2=>T("复仇","Revengeance"),_=>T("灾厄","Cal")};
        string cal=mode==0?"":$"{label} +{TrialAvatar.BoostPercent():0.##}%  ·  ";
        string suit=estimate>external?T($"套装 +{rate}%  ·  ",$"Suit +{rate}%  /  "):"";
        float percent=100*TrialArmour.ResolveDR(stage,difficulty,mode,bracket);
        string dr=T($"  ·  防御 {preview.armor}  ·  减伤 {percent:0.#}%",$"  /  DEF {preview.armor}  /  DR {percent:0.#}%");
        Footer(T($"格挡 {blocks} 层  ·  闪避 {dodge} 次  ·  星云 {spell} × {turns} 圈（渐快）",
            $"Guard {blocks}  /  Dodge {dodge}  /  {spell} x{turns} (accelerates)")+extra,
            cal+suit+T($"{hpLabel} {estimate:N0}  ·  冲刺 {preview.hit}",$"{hpLabel} {estimate:N0}  /  Dash {preview.hit}")+dr+T("  ·  待选址","  /  Pick arena"),sky);
    }
    private static void Final(Journal j){
        int left=Bits(Need()&~SoulWorld.Offered);
        Text(T("光与暗","Light & Dark"),45,181,165,gold,1.04f);
        Text(T("待交神魄 ","Spirits left ")+left+"   /   "+T("试炼 ","Trials ")+Bits((uint)(SoulWorld.Beaten&254))+"/7",202,181,323,pale,.86f,1);
        for(int i=0;i<5;i++){
            int type=i==4?Terraria.ID.ItemID.Zenith:JourneyForge.Gear[11][i],x=42+99*i;
            bool seen=j.Present(i);
            Frame(x,205,93,72,seen?1:3);Icon(type,x+46,229,35);
            Center((seen?"+ ":"- ")+Lang.GetItemNameValue(type),x+4,261,85,seen?sky:muted,.72f);
        }
        for(int s=0;s<2;s++){
            int n=s==0?Sun:Moon,y=288+s*57;
            bool paid=(SoulWorld.Offered&B(n))!=0,have=(SoulWorld.Collected&B(n))!=0,loose=(SoulWorld.Loose&B(n))!=0;
            Box(42,y,488,52,s==0?new Color(60,42,55):new Color(38,34,71));
            Icon(s==0?ModContent.ItemType<SoulLight>():ModContent.ItemType<SoulDark>(),71,y+25,35,1.18f);
            Text(Chapters.Name(n),100,y+15,225,s==0?gold:violet,.87f);
            Text(s==0?(EmpressDay.LightOpen?T("白天神圣地 · 草蛉引战，全程日间伤害","Daytime Hallow · lacewing, day hits only"):T("光之女皇 · 全部伤害在白天","Empress · all damage in daytime")):Cal?T("始源妖龙","Primordial Wyrm"):
                 T("夜间草蛉 · 黎明前击败第一分形两体","Lacewing at night · both halves by dawn"),100,y+38,298,pale,.77f);
            Text(paid?T("已交付","Returned"):have?T("可交付","Ready"):loose?T("待拾取","Pick it up"):T("未收集","Missing"),405,y+26,110,have?sky:loose?gold:muted,.85f,1);
        }
        bool extra=ExtraChapter;
        bool legacy=EmpressDay.Legacy&&j.Complete;
        if(Button(45,410,legacy?190:482,38,extra?T("返回终章神魄册","Final chapter"):T("返回天顶阶","Back to Zenith")))cursor.Chapter(extra?8:7);
        if(legacy){
            var person=Main.LocalPlayer;
            bool usable=EmpressDay.ValidSite(person)&&!DuelField.Running&&!TrialFight.Busy()&&SoulWorld.Awakening==0&&
                TrialSeal.Find(person,Terraria.ID.ItemID.EmpressButterfly)>=0;
            bool ask=cursor.Is(DeskIntent.Daybreak);
            string title=ask?T("确认消耗 1 只七彩草蛉","Spend one lacewing?"):usable?T("挑战天顶 · 光之女皇","Challenge Zenith Empress"):
                T("神圣地白天 · 携 1 只七彩草蛉","Daytime Hallow · 1 lacewing");
            if(Button(243,410,284,38,title,ask,!usable,true)&&cursor.Accept(DeskIntent.Daybreak,Main.GameUpdateCount)){
                Request(SoulAction.Challenge,TrialSeal.Sunrise);Close();return;
            }
        }
        Portrait(7);
        Caption(Title(8),gold);
        ulong hand=j.Complete?(SoulWorld.Collected&~SoulWorld.Offered)&(B(Sun)|B(Moon)):0;
        if(Button(573,352,281,41,cursor.Is(DeskIntent.Return,hand)?T("确认交还","Confirm return"):T("交还双魂","Return souls"),
            cursor.Is(DeskIntent.Return,hand),hand==0)&&cursor.Accept(DeskIntent.Return,Main.GameUpdateCount,hand))Request(SoulAction.Offer,9);
        bool ready=SoulWorld.End(j);
        if(Button(573,405,281,41,cursor.Is(DeskIntent.Awaken)?T("确认终战","Confirm battle"):T("挑战天顶神","Face the Zenith God"),
            cursor.Is(DeskIntent.Awaken),!ready,true)&&cursor.Accept(DeskIntent.Awaken,Main.GameUpdateCount)){
            DuelHud.Prepare(keeper,8);Close();return;
        }
        int count=TrialParty.LifeCount(1);
        var solo=FinalRules.Current().Budget(count);
        string prompt=(j.Wins&256)==0?T("天人合一凝胶 ×5　·　首次参战获胜","5 Unity Gel on your first victory"):
            T("天人合一凝胶 ×1　·　再次获胜","1 Unity Gel on repeat victories");
        if(Main.expertMode)prompt=(j.Wins&256)==0?T("天人合一凝胶 · 袋内 1，首胜另领 4","Unity Gel · 1 in bag + 4 on first clear"):
            T("天人合一凝胶 · 袋内 1","Unity Gel · 1 in bag");
        if(ready){
            int external=TrialAvatar.SoloEstimate(solo.hp);
            int life=TrialAvatar.ArmouredLife(solo.hp,external,ZenithGod.SuitLifeRate);
            string bonus=life>external?T($" · 套装 +{ZenithGod.SuitLifeRate}%",$" / Suit +{ZenithGod.SuitLifeRate}%"):"";
            string hpLabel=count>1?T($"{count} 人",$"{count}P"):T("单人","Solo");
            prompt+=T($" · {hpLabel} {life:N0}",$" / {hpLabel} {life:N0}")+bonus+
                T($" · 防御 {solo.armor} · 减伤 {solo.dr:P0}",$" / DEF {solo.armor} / DR {solo.dr:P0}");
        }
        Footer(RemnantStory.FinalHint(j),!j.Complete?T("五件装备按角色记录。曾制作或拾取即可，不必带在身上。","Craft or collect all five on this character. You don’t need to keep them."):prompt,ready?sky:gold);
    }
}

