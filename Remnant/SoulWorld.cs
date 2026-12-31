using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Microsoft.Xna.Framework;
using ProjectZenith.Items;
using static ProjectZenith.Common.Chapters;

namespace ProjectZenith.Common;

// The world owns the ledger. Only the server mutates it. An account is scoped to
// the character name in this world; no persistent network player index.
internal sealed class Journal {
    internal ulong Crafted;
    // Acquisition never issues forge receipts, shop stock or material unlocks.
    internal ushort FoundArmour;
    // A global collection unlocks VIII. Only local receipts and gear actually
    // seen in this world determine VII. Keep earned legacy victories as a floor.
    internal ulong TrialPieces=>Crafted|((ulong)FoundArmour<<28)|
        (BestVII is >=1 and <=3 ? 7UL<<(28+4*(BestVII-1)) : 0UL);
    internal int BestVII=-1,UnityOwed;
    internal void WinFinal(bool bag=false){
        UnityOwed=checked(UnityOwed+((Wins&256)==0?5:1)-(bag?1:0));
        Wins|=256; Ascended=true;
    }
    internal int Pages,Wins,Claims,Pending,TrialWins;
    internal bool Debut,Ascended,PreviewClaimed,Arrived;
    // Character history lives in UnboundCollection.Pieces. Only mirror its
    // five acquisition bits here. Never use them to unlock recipes or shop stock.
    internal byte Obtained;
    internal ulong TestParts; // temporary, local solo debug only, never saved or synchronized
    internal int Repeat;
    internal readonly List<Journal> Backlog=new();
    internal bool StoredReward; // Client-side indicator only. The host owns all queued items.
    internal readonly List<int> Deliveries=new();
    internal int[] Prizes=new int[9];
    internal bool Done(int rank,int j)=>(Crafted&TrialForge.Bit(rank,j))!=0;
    private ulong PresentBits=>Crafted|((ulong)((Obtained>>1)&15)<<40)|(SoulWorld.DebugItems?TestParts:0UL);
    internal bool HasZenith=>(Obtained&1)!=0;
    internal bool Present(int slot)=>slot==4?HasZenith:(uint)slot<4&&(PresentBits&TrialForge.Bit(11,slot))!=0;
    internal bool Complete=>HasZenith&&(PresentBits&(15UL<<40))==(15UL<<40);
    internal TagCompound Save()=>new(){
        ["deliveries"]=Deliveries.Select(t=>ItemID.Search.GetName(t)).ToList(),["arrival"]=Arrived,["found7"]=(int)FoundArmour,
        ["backlog"]=Backlog.Select(j=>j.Save()).ToList(),["tier7"]=BestVII,["unity"]=UnityOwed,["metal"]=(long)Crafted,["pages"]=Pages,["wins"]=Wins,["claim"]=Claims,["pending"]=Pending,
        ["trial"]=TrialWins,["meet"]=Debut,["ascent"]=Ascended,["preview"]=PreviewClaimed,["repeat"]=Repeat,
        ["prizes"]=Prizes.Select(t=>t<=0?"":t<ItemID.Count?ItemID.Search.GetName(t):ItemLoader.GetItem(t)?.FullName??"").ToList()};
    internal static Journal Load(TagCompound tag){
        var result=new Journal{Arrived=tag.GetBool("arrival"),Crafted=(ulong)tag.GetLong("metal"),Pages=tag.GetInt("pages"),Wins=tag.GetInt("wins"),
            Claims=tag.GetInt("claim"),Pending=tag.GetInt("pending"),TrialWins=tag.GetInt("trial"),Debut=tag.GetBool("meet"),
            Ascended=tag.GetBool("ascent"),PreviewClaimed=tag.GetBool("preview"),Repeat=tag.GetInt("repeat")};
        result.FoundArmour=(ushort)(tag.GetInt("found7")&0x7777);
        result.BestVII=tag.ContainsKey("tier7")?Math.Clamp(tag.GetInt("tier7"),-1,3):((result.Wins&128)!=0?0:-1);
        result.UnityOwed=Math.Max(0,tag.GetInt("unity"));
        foreach(var extra in tag.GetList<TagCompound>("backlog"))result.Backlog.Add(Load(extra));
        foreach(string key in tag.GetList<string>("deliveries"))
            if(ItemID.Search.TryGetId(key,out int type)&&type>0)result.Deliveries.Add(type);
        int n=0;foreach(string s in tag.GetList<string>("prizes")){
            if(n>=9)break;
            if(!string.IsNullOrEmpty(s)){
                if(ItemID.Search.TryGetId(s,out int id))result.Prizes[n]=id;
                else if(ModContent.TryFind<ModItem>(s,out var it))result.Prizes[n]=it.Type;
            }
            n++;
        }
        return result;
    }
    internal void Write(BinaryWriter w){
        w.Write(Crafted);w.Write(Pages);w.Write(Wins);w.Write(Claims);w.Write(Pending);w.Write(TrialWins);w.Write(Debut);w.Write(Ascended);w.Write(PreviewClaimed);w.Write(Repeat);
        foreach(int t in Prizes)w.Write(t);
        w.Write(Backlog.Count!=0||Deliveries.Count!=0);w.Write(Obtained);w.Write((sbyte)BestVII);w.Write(UnityOwed);w.Write(FoundArmour);
    }
    internal void Read(BinaryReader r){
        Crafted=r.ReadUInt64();Pages=r.ReadInt32();Wins=r.ReadInt32();Claims=r.ReadInt32();Pending=r.ReadInt32();TrialWins=r.ReadInt32();
        Debut=r.ReadBoolean();Ascended=r.ReadBoolean();PreviewClaimed=r.ReadBoolean();Repeat=r.ReadInt32();
        for(int j=0;j<9;j++)Prizes[j]=r.ReadInt32();
        StoredReward=r.ReadBoolean();Obtained=(byte)(r.ReadByte()&31);BestVII=r.ReadSByte();UnityOwed=r.ReadInt32();FoundArmour=r.ReadUInt16();
    }
}

public sealed class SoulWorld : ModSystem {
    internal static ulong Killed,Collected,Offered,Miss,Loose;
    internal static int Beaten,Awakening,FirstLight,WelcomeTicks;
    private static int residentTicks;
    internal static bool DebugItems=>Main.netMode==NetmodeID.SinglePlayer&&ModContent.GetInstance<VortexDisplay>()?.DebugMode==true;
    internal static bool Met,Recalled,RadiantVictory,MechVictory;
    private static bool checkedSave;
    internal static readonly Dictionary<string,Journal> People=new(StringComparer.Ordinal);
    internal static Journal For(Player player){
        string key=player.name??"";
        if(!People.TryGetValue(key,out var r))People[key]=r=new();
        return r;
    }
    internal static bool Host=>Main.netMode!=NetmodeID.MultiplayerClient;
    internal static bool Has(ulong mask,ulong need)=>(mask&need)==need;
    internal static bool Page(int r)=>Has(Offered,Need(r));
    internal static bool Ready(int stage)=>stage>=1&&stage<=7 && Met && Page(stage) && JourneyForge.Open(stage)
        && (stage==1 || (Beaten&(1<<(stage-1)))!=0);
    internal static bool End(Journal j)=>j.Complete && JourneyForge.Open(11) && (Beaten&254)==254 &&
        Has(Offered,Need()|B(Sun)|B(Moon));
    public override void PostSetupContent()=>Chapters.Load();
    public override void Unload(){All.Clear();ByType.Clear();TrialForge.Reset();RemnantDesk.Close();Reset();}
    public override void ClearWorld()=>Reset();
    internal static void Reset(){
        Killed=Collected=Offered=Miss=Loose=0;MechanicalQuartet.Reset();MechVictory=RadiantVictory=Met=Recalled=checkedSave=false;Beaten=Awakening=FirstLight=WelcomeTicks=residentTicks=0;People.Clear();
        DefeatBook.Reset();SoulWire.Reset();ZenithArrival.Reset(); DuelField.Reset();DuelHud.Reset(); TrialFight.Clear();RemnantDesk.Close();
    }
    public override void SaveWorldData(TagCompound t){
        t["PZmech"]=MechVictory;t["PZradiant"]=RadiantVictory;t["PZA2"]=1;t["PZdefeat"]=(long)Killed;t["PZheld"]=(long)(Collected|Loose);t["PZgiven"]=(long)Offered;
        t["PZpity"]=(long)Miss;t["PZopened"]=Met||Loose!=0;t["PZtrial"]=Beaten;
        t["PZpeople"]=People.Select(k=>new TagCompound{{"key",k.Key},{"data",k.Value.Save()}}).ToList();
    }
    public override void LoadWorldData(TagCompound t){
        checkedSave=true;
        MechVictory=t.GetBool("PZmech");RadiantVictory=t.GetBool("PZradiant");Killed=(ulong)t.GetLong("PZdefeat");Collected=(ulong)t.GetLong("PZheld");Offered=(ulong)t.GetLong("PZgiven");
        Miss=(ulong)t.GetLong("PZpity");Met=t.GetBool("PZopened");Beaten=t.GetInt("PZtrial");
        foreach(var entry in t.GetList<TagCompound>("PZpeople"))People[entry.GetString("key")]=Journal.Load(entry.GetCompound("data"));
        if(!t.ContainsKey("PZA2"))Recall();
    }
    // Only one-time conversion of an existing world. Never infer a timed Empress kill.
    private static void Recall(){
        if(All.Count<18)return;
        bool[] flags=[NPC.downedBoss1,NPC.downedSlimeKing,NPC.downedBoss2&&!WorldGen.crimson,NPC.downedBoss2&&WorldGen.crimson,
        NPC.downedQueenBee,NPC.downedBoss3,NPC.downedDeerclops,Main.hardMode,NPC.downedQueenSlime,NPC.downedMechBoss1,
        NPC.downedMechBoss2,NPC.downedMechBoss3,NPC.downedPlantBoss,NPC.downedGolemBoss,NPC.downedFishron,NPC.downedEmpressOfLight,NPC.downedAncientCultist,NPC.downedMoonlord];
        for(int i=0;i<flags.Length;i++)if(flags[i])Killed|=B(i);
        if(ModLoader.TryGetMod("CalamityMod",out var m)){
            string[] keys=["desertscourge","crabulon","hivemind","perforators","slimegod","cryogen","aquaticscourge","brimstoneelemental","calamitasclone","leviathan","astrumaureus","plaguebringergoliath","ravager","astrumdeus","guardians","dragonfolly","providence","ceaselessvoid","stormweaver","signus","polterghast","oldduke","devourerofgods","yharon","exomechs","supremecalamitas","primordialwyrm"];
            for(int i=0;i<keys.Length;i++)if(All[i+18].Exists){
                try{if(m.Call("Downed",keys[i]) is true)Killed|=B(i+18);}catch{ /* Mod/version may not expose this flag. */ }
            }
        }
        Collected|=Killed;Met=Recalled=Collected!=0;
    }
    internal static void Write(BinaryWriter w){
        w.Write(Killed);w.Write(Collected);w.Write(Offered);w.Write(Miss);w.Write(Loose);w.Write(Met);w.Write(Beaten);w.Write(Awakening);w.Write(RadiantVictory);w.Write(MechVictory);
        if(Awakening>0)ZenithArrival.Write(w);
    }
    internal static void Read(BinaryReader r){
        Killed=r.ReadUInt64();Collected=r.ReadUInt64();Offered=r.ReadUInt64();Miss=r.ReadUInt64();Loose=r.ReadUInt64();Met=r.ReadBoolean();Beaten=r.ReadInt32();Awakening=r.ReadInt32();RadiantVictory=r.ReadBoolean();MechVictory=r.ReadBoolean();
        if(Awakening>0)ZenithArrival.Read(r);
    }
    public override void NetSend(BinaryWriter w)=>Write(w);
    public override void NetReceive(BinaryReader r)=>Read(r);
    internal static bool Record(Player p,Journal j){
        var found=j.FoundArmour;var old=j.Crafted;int oldPages=j.Pages;
        byte seen=j.Obtained;
        if(Host)j.Obtained=UnboundCollection.Remembered(p);
        bool debug=DebugItems;
        j.TestParts=0;
        void Inspect(Item item){
            if(item==null||item.IsAir)return;
            if(item.ModItem is ForgedPiece g && TrialForge.Locate(item.type,out int rank,out int slot)){
                j.FoundArmour|=TrialScale.Collect(rank,slot);
                bool history=g.History is {Length:>0}&&!g.NoSource;
                bool legacy=rank==11&&g.LegacyForged;
                if((history||legacy)&&TrialForge.Locate(Ledger.Original(item.type,g.History),out rank,out slot)){
                    j.Crafted|=TrialForge.Bit(rank,slot);
                    if(Forge.Extended && rank>=8 && rank<=11)j.Pages|=(1<<(rank-7))-1;
                }else if(debug&&rank==11)j.TestParts|=TrialForge.Bit(11,slot);
            }
            if(Forge.Extended && item.ModItem?.Mod.Name=="CalamityMod"){
                int page=item.ModItem.Name switch{"UelibloomBar" or "TarragonBar"=>0,"CosmiliteBar"=>1,"AuricBar"=>2,"ShadowspecBar"=>3,_=>-1};
                if(page>=0)j.Pages|=1<<page;
            }
        }
        for(int k=0;k<58;k++)Inspect(p.inventory[k]);
        foreach(var item in p.armor)Inspect(item);
        if(Main.netMode==NetmodeID.SinglePlayer)Inspect(Main.mouseItem);
        return found!=j.FoundArmour||old!=j.Crafted||oldPages!=j.Pages||seen!=j.Obtained;
    }
    public override void PostUpdateEverything(){
        ZenithArrival.Step();
        if(FirstLight>0)FirstLight--;
        if(WelcomeTicks>0&&TrialHerald.CanWelcome)WelcomeTicks--;
        if(!Host)return;
        if(!checkedSave){
            checkedSave=true;
            if(Killed==0&&!Met)Recall();
            if(Recalled)SoulWire.Broadcast();
        }
        if(Awakening==ZenithArrival.Duration-246)SoulWire.Voice("Copper");
        if(Awakening==1)SoulWire.Voice("Ready");
        if(Main.GameUpdateCount%30==0){
            // A saved town resident can predate this story. Notify each character
            // after the world has settled, once even on old or shop-only saves.
            if(!NPC.AnyNPCs(ModContent.NPCType<AscentKeeper>()))residentTicks=0;
            else if(residentTicks<3)residentTicks++;
            foreach(var p in Main.ActivePlayers){
                var j=For(p);
                if(residentTicks>=3&&!TrialFight.Active&&Awakening<=0)SoulWire.Welcome(p,j);
                if(Record(p,j))SoulWire.Sync(p);
            }
            if(Loose!=0){
                ulong found=0;
                foreach(var it in Main.ActiveItems)if(it.ModItem is SoulDrop d && (uint)d.Token<62)found|=B(d.Token);
                ulong lost=Loose & ~found;
                if(lost!=0){Loose&=found;Deposit(lost);}
            }
        }
    }
    internal static void Deposit(ulong bits){
        if(bits==0)return;
        Collected|=bits;Loose&=~bits;
        if(!Met){
            Met=true;FirstLight=68;TrialHerald.Meeting();
            SoulWire.Voice("Home");
        }
        SoulWire.Broadcast();
    }
    internal static bool Roll(int index,int value){
        ulong bit=B(index);bool first=Killed==0;
        Killed|=bit;
        if(((Collected|Loose)&bit)!=0)return false;
        if(index==0||first||(Miss&bit)!=0||value<75){Miss&=~bit;return true;}
        Miss|=bit;return false;
    }
    internal static int Special(int npc,bool cal,bool day,bool rage)=>npc==NPCID.HallowBoss?
        (rage?Sun:!day&&!cal?Moon:-1):
        cal && All.Count>44 && All[44].Types.Contains(npc)?Moon:-1;
}

