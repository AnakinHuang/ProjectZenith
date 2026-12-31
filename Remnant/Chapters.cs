using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

// Append only. The index is the on-disk number, never a content type from this mod load.
internal static class Chapters {
    internal const int Sun=60, Moon=61;
    internal static string T(string zh,string en)=>JourneyText.CN?zh:en;
    internal static readonly string[] Roman=["","I","II","III","IV","V","VI","VII","VIII"];
    internal static string Title(int chapter)=>chapter==8?T("旅途尽头的你","You at Journey’s End"):
        Roman[chapter]+"  "+(JourneyText.CN?new[]{"","雏形","邪染","永夜","神圣","英雄","泰拉","天顶"}:
        new[]{"","Prototype","Blight","Nightfall","Hallowed","Hero","Terra","Zenith"})[chapter];
    internal static bool Cal=>ModLoader.HasMod("CalamityMod");
    internal static ulong B(int i)=>1UL<<i;
    internal sealed record Entry(int Id,int Page,int[] Types,int Call,string Home,bool Bonus=false){
        internal ulong Bit=>B(Id);
        internal bool Exists=>Types.Length>0;
        internal bool Required=>Exists && !Bonus && (Home=="" || (Home=="red")==WorldGen.crimson);
        internal string Name=>!Exists?"—":Types[0] switch {
            NPCID.Retinazer=>T("双子魔眼","The Twins"),
            NPCID.MoonLordCore=>T("月亮领主","Moon Lord"),
            NPCID.EaterofWorldsHead=>T("世界吞噬怪","Eater of Worlds"),
            _ when Types.Length==4&&Page==11=>T("星流巨械","Exo Mechs"),
            _ when Types.Length==2&&Page==6=>T("阿娜希塔与利维坦","Anahita & Leviathan"),
            _=>Lang.GetNPCNameValue(Types[0])
        };
        internal int Section=>Page>7?7:Page;
    }
    internal static readonly List<Entry> All=new();
    internal static readonly Dictionary<int,Entry> ByType=new();
    internal static int CalItem(string name)=>ModContent.TryFind<ModItem>("CalamityMod/"+name,out var i)?i.Type:0;
    internal static void Load(){
        All.Clear();ByType.Clear();
        void Add(int page,int[] types,int call=0,string home="",bool bonus=false){
            var e=new Entry(All.Count,page,types,call,home,bonus);
            All.Add(e);foreach(int key in types)ByType[key]=e;
        }
        void ModBoss(int page,string keys,string summon="",string home="",bool bonus=false){
            var ids=new List<int>();
            foreach(string k in keys.Split(' '))if(ModContent.TryFind<ModNPC>("CalamityMod/"+k,out var boss))ids.Add(boss.Type);
            Add(page,ids.ToArray(),summon.Length==0?0:CalItem(summon),home,bonus);
        }
        Add(1,[NPCID.EyeofCthulhu],ItemID.SuspiciousLookingEye);
        Add(2,[NPCID.KingSlime],ItemID.SlimeCrown);
        Add(2,[NPCID.EaterofWorldsHead,NPCID.EaterofWorldsBody,NPCID.EaterofWorldsTail],ItemID.WormFood,"purple");
        Add(2,[NPCID.BrainofCthulhu],ItemID.BloodySpine,"red");
        Add(3,[NPCID.QueenBee],ItemID.Abeemination);
        Add(3,[NPCID.SkeletronHead],ItemID.ClothierVoodooDoll);
        Add(3,[NPCID.Deerclops],ItemID.DeerThing);
        Add(3,[NPCID.WallofFlesh],ItemID.GuideVoodooDoll);
        Add(4,[NPCID.QueenSlimeBoss],ItemID.QueenSlimeCrystal);
        Add(4,[NPCID.TheDestroyer],ItemID.MechanicalWorm);
        Add(4,[NPCID.Retinazer,NPCID.Spazmatism],ItemID.MechanicalEye);
        Add(4,[NPCID.SkeletronPrime],ItemID.MechanicalSkull);
        Add(5,[NPCID.Plantera],CalItem("Portabulb"));
        Add(6,[NPCID.Golem],ItemID.LihzahrdPowerCell);
        Add(7,[NPCID.DukeFishron],ItemID.TruffleWorm);
        Add(7,[NPCID.HallowBoss],ItemID.EmpressButterfly);
        Add(7,[NPCID.CultistBoss],CalItem("EidolonTablet"));
        Add(7,[NPCID.MoonLordCore],ItemID.CelestialSigil);
        ModBoss(2,"DesertScourgeHead","DesertMedallion");
        ModBoss(2,"Crabulon","DecapoditaSprout");
        ModBoss(3,"HiveMind","Teratoma","purple");
        ModBoss(3,"PerforatorHive","BloodyWormFood","red");
        ModBoss(3,"SlimeGodCore","OverloadedSludge");
        ModBoss(4,"Cryogen","CryoKey");
        ModBoss(4,"AquaticScourgeHead","Seafood");
        ModBoss(4,"BrimstoneElemental","CharredIdol");
        ModBoss(5,"CalamitasClone","EyeofDesolation");
        ModBoss(6,"Anahita Leviathan","NaiadsWarhorn");
        ModBoss(6,"AstrumAureus","AstralChunk");
        ModBoss(7,"PlaguebringerGoliath","Abombination");
        ModBoss(7,"RavagerBody","DeathWhistle");
        ModBoss(7,"AstrumDeusHead","Starcore");
        ModBoss(8,"ProfanedGuardianCommander","ProfanedShard");
        ModBoss(8,"Dragonfolly","ExoticPheromones");
        ModBoss(8,"Providence","ProfanedCore");
        ModBoss(9,"CeaselessVoid","RuneofKos");
        ModBoss(9,"StormWeaverHead","RuneofKos");
        ModBoss(9,"Signus","RuneofKos");
        ModBoss(9,"Polterghast","NecroplasmicBeacon");
        ModBoss(9,"OldDuke","BloodwormItem");
        ModBoss(9,"DevourerofGodsHead","CosmicWorm");
        ModBoss(10,"Yharon","YharonEgg");
        ModBoss(11,"AresBody ThanatosHead Artemis Apollo");
        ModBoss(11,"SupremeCalamitas","CeremonialUrn");
        ModBoss(12,"PrimordialWyrmHead");
        // Optional crossover/event entities never gate a normal-world save.
        ModBoss(12,"THELORDE","NO","",true);
        Add(7,[NPCID.MartianSaucerCore],CalItem("MartianDistressRemote"),"",true);
        Add(7,[NPCID.Pumpking],ItemID.PumpkinMoonMedallion,"",true);
        Add(7,[NPCID.IceQueen],ItemID.NaughtyPresent,"",true);
        Add(7,[NPCID.DD2Betsy],0,"",true);
        Add(7,[NPCID.LunarTowerSolar],0,"",true);
        Add(7,[NPCID.LunarTowerVortex],0,"",true);
        Add(7,[NPCID.LunarTowerNebula],0,"",true);
        Add(7,[NPCID.LunarTowerStardust],0,"",true);
        if(All.Count>Sun)throw new InvalidOperationException("Psyche storage exhausted");
    }
    internal static ulong Need(int page=0){
        ulong mask=0;foreach(var e in All)if(e.Required&&(page==0||e.Page==page))mask|=e.Bit;return mask;
    }
    internal static ulong Applicable(){
        ulong mask=0;foreach(var e in All)if(e.Exists)mask|=e.Bit;return mask;
    }
    internal static string Name(int i)=>i==Sun?T("神魂 · 光","Divine Soul · Light"):i==Moon?T("神魂 · 暗","Divine Soul · Dark"):All[i].Name;
    internal static int[] Ingots=>[CalItem("UelibloomBar") is int id&&id>0?id:CalItem("TarragonBar"),CalItem("CosmiliteBar"),CalItem("AuricBar"),CalItem("ShadowspecBar")];
}
