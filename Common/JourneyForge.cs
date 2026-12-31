using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using ProjectZenith.Items;
using static Terraria.ID.ItemID;
using static Terraria.ModLoader.ModContent;
using Part = ProjectZenith.Common.Forge.Part;
namespace ProjectZenith.Common;

internal static class JourneyForge
{
    internal static readonly int[] Prices={0,25,50,100,200,300,500,1000};
    internal static readonly int[][] Gear=new int[13][], Metal=new int[8][];
    internal static readonly int[] Gel=new int[8];
    private static readonly Dictionary<string,Part> groups=new();
    private static readonly Dictionary<int,int[]> heroCuts=new();
    internal static void Clear(){groups.Clear(); Ledger.Clear();heroCuts.Clear();}
    internal static void Groups() {
        Clear();
        TrialForge.Reset();
        Gear[1]=[ItemType<DawnHelm>(),ItemType<DawnPlate>(),ItemType<DawnGreaves>(),0];
        Gear[2]=[ItemType<BlightHelm>(),ItemType<BlightPlate>(),ItemType<BlightGreaves>(),ItemType<BlightWings>()];
        Gear[3]=[ItemType<NightfallHelm>(),ItemType<NightfallPlate>(),ItemType<NightfallGreaves>(),ItemType<NightfallWings>()];
        Gear[4]=[ItemType<HallowedHelm>(),ItemType<HallowedPlate>(),ItemType<HallowedGreaves>(),ItemType<HallowedWings>()];
        Gear[5]=[ItemType<HeroHelm>(),ItemType<HeroPlate>(),ItemType<HeroGreaves>(),ItemType<HeroWings>()];
        Gear[6]=[ItemType<TerraHelm>(),ItemType<TerraPlate>(),ItemType<TerraGreaves>(),ItemType<TerraWings>()];
        Gear[7]=[ItemType<LunarHelm>(),ItemType<LunarPlate>(),ItemType<LunarGreaves>(),ItemType<LunarWings>()];
        Gear[8]=[ItemType<TarragonHelm>(),ItemType<TarragonPlate>(),ItemType<TarragonGreaves>(),ItemType<TarragonWings>()];
        Gear[9]=[ItemType<CosmiliteHelm>(),ItemType<CosmilitePlate>(),ItemType<CosmiliteGreaves>(),ItemType<CosmiliteWings>()];
        Gear[10]=[ItemType<AuricHelm>(),ItemType<AuricPlate>(),ItemType<AuricGreaves>(),ItemType<AuricWings>()];
        Gear[11]=[ItemType<ZenithHelm>(),ItemType<ZenithPlate>(),ItemType<ZenithGreaves>(),ItemType<ZenithWings>()];
        Gear[12]=[ItemType<BloodHelm>(),ItemType<BloodPlate>(),ItemType<BloodGreaves>(),ItemType<BloodWings>()];
        Metal[1]=[ItemType<Scale1Crown>(),ItemType<Scale1Coat>(),ItemType<Scale1Leg>(),0]; Gel[1]=ItemType<DawnGel>();
        Metal[2]=[ItemType<Scale2Crown>(),ItemType<Scale2Coat>(),ItemType<Scale2Leg>(),ItemType<Scale2Pinion>()]; Gel[2]=ItemType<BlightGel>();
        Metal[3]=[ItemType<Scale3Crown>(),ItemType<Scale3Coat>(),ItemType<Scale3Leg>(),ItemType<Scale3Pinion>()]; Gel[3]=ItemType<NightfallGel>();
        Metal[4]=[ItemType<Scale4Crown>(),ItemType<Scale4Coat>(),ItemType<Scale4Leg>(),ItemType<Scale4Pinion>()]; Gel[4]=ItemType<SanctumGel>();
        Metal[5]=[ItemType<Scale5Crown>(),ItemType<Scale5Coat>(),ItemType<Scale5Leg>(),ItemType<Scale5Pinion>()]; Gel[5]=ItemType<HeroGel>();
        Metal[6]=[ItemType<Scale6Crown>(),ItemType<Scale6Coat>(),ItemType<Scale6Leg>(),ItemType<Scale6Pinion>()]; Gel[6]=ItemType<TerraGel>();
        Metal[7]=[ItemType<Scale7Crown>(),ItemType<Scale7Coat>(),ItemType<Scale7Leg>(),ItemType<Scale7Pinion>()]; Gel[7]=ItemType<CrownGel>();
        void Group(string label,params int[] types){
            string key="Steps"+label;
            RecipeGroup.RegisterGroup("ProjectZenith:"+key,new RecipeGroup(
                ()=>string.Join(" / ",types.Select(Lang.GetItemNameValue)),types));
            groups[label]=new Part(key,types);
        }
        Group("Iron",IronBar,LeadBar);Group("Gold",GoldBar,PlatinumBar);
        Group("Mythril",MythrilBar,OrichalcumBar);Group("Adamant",AdamantiteBar,TitaniumBar);
        Group("Starter0",CopperHelmet,TinHelmet);Group("Starter1",CopperChainmail,TinChainmail);Group("Starter2",CopperGreaves,TinGreaves);
        Group("Cobalt0",CobaltHat,CobaltHelmet,CobaltMask,PalladiumHeadgear,PalladiumHelmet,PalladiumMask);
        Group("Cobalt1",CobaltBreastplate,PalladiumBreastplate);Group("Cobalt2",CobaltLeggings,PalladiumLeggings);
        for(int j=0;j<3;j++)Group("Scarlet"+j,Metal[2][j],Scarlet(j));
        for(int j=0;j<4;j++)Group("Evil"+j,Gear[2][j],Gear[12][j]);
    }
    private static int Scarlet(int j) => j switch {0=>ItemType<RedCrown>(),1=>ItemType<RedCoat>(),_=>ItemType<RedLeg>()};
    private static int Cal(string id) => TryFind<ModItem>("CalamityMod/"+id,out var v)?v.Type:0;
    internal static bool Open(int step) => step switch {
        1=>true,2=>NPC.downedBoss2,3=>Main.hardMode,
        4=>NPC.downedMechBoss1&&NPC.downedMechBoss2&&NPC.downedMechBoss3,
        5=>NPC.downedPlantBoss,6=>NPC.downedGolemBoss,7=>NPC.downedMoonlord,
        11=>NPC.downedMoonlord && (!Forge.Extended || FinalTrial()),_=>false
    };
    private static bool FinalTrial() {
        if (!ModLoader.TryGetMod("CalamityMod",out var m))return false;
        try { return m.Call("Downed","exomechs") is true && m.Call("Downed","supremecalamitas") is true; }
        catch { return false; }
    }
    internal static Condition Gate(int step) => new(Language.GetOrRegister(
        "Mods.ProjectZenith.Journey.Gate"+(step==11 && !Forge.Extended ? 7 : step)),
        ()=>Open(step));
    private static Part One(int type,int count=1) => new(null,[type],count);
    private static Part Group(string id,int count=1) => groups[id] with { Stack=count };
    internal static int Station(int n) => n<=3?TileID.Anvils:n<=6?TileID.MythrilAnvil:TileID.LunarCraftingStation;
    private static int Add(int result,int step,List<Part> parts,int station=0,bool classic=false,bool archive=false) {
        parts=TrialForge.Price(result,parts);
        var recipe=Recipe.Create(result);
        foreach(var part in parts)part.Add(recipe);
        recipe.AddTile(station>0?station:Station(step)).AddCondition(Gate(step));
        if(classic)recipe.AddCondition(new Condition(Language.GetOrRegister("Mods.ProjectZenith.ClassicWorld"),static ()=>Main.GameMode==GameModeID.Normal));
        if(archive)recipe.AddCondition(new Condition(Language.GetOrRegister("Mods.ProjectZenith.Journey.SplitOnly"),static ()=>false));
        recipe.Register();
        TrialForge.Index(result,parts,archive);
        return Ledger.Add(recipe,parts);
    }
    private static void Armor(int j) {
        var path=Forge.Paths[Gear[11][j]];
        var parts=path.Plain;
        int Plate(int step)=>Metal[step][j];
        Add(Plate(1),1,[Group("Starter"+j),Group("Iron",3),Group("Gold")]);
        Add(Plate(2),2,[One(parts[1].Types[0]),One(MeteoriteBar,3),One(HellstoneBar,3)]);
        Add(Scarlet(j),2,[One(parts[1].Types[1]),One(MeteoriteBar,3),One(HellstoneBar,3)]);
        Add(Plate(3),3,[Group("Cobalt"+j),One(SoulofLight,2),One(SoulofNight,2)]);
        Add(Plate(4),4,[parts[10],Group("Mythril",2),Group("Adamant",2),One(ChlorophyteBar,4)]);
        int[] advanced=[4,11,7,6];
        for(int a=0;a<advanced.Length;a++)for(int b=0;b<a;b++)
            Add(Plate(6),6,[parts[advanced[a]],parts[advanced[b]],One(LunarTabletFragment,3)]);
        List<Part> last=[parts[13],parts[14],parts[15],parts[16],parts[12]];
        if(Forge.Extended)last.Add(path.Cal[path.Plain.Length]);
        Add(Plate(7),7,last);
    }
    // One craft consumes two complete sets. Each of the three unpacked plates
    // keeps its old single-slot recipe key so R8 gear and shimmer still agree.
    private static void HeroSets(){
        int[][] choices=[[SpiderMask,SpiderBreastplate,SpiderGreaves],
            [FrostHelmet,FrostBreastplate,FrostLeggings],[TikiMask,TikiShirt,TikiPants]];
        foreach(int[] choice in choices) {
            int[] cuts=new int[3];
            List<Part> set=[];
            for(int j=0;j<3;j++){
                var forbidden=One(Forge.Paths[Gear[11][j]].HaloSource);
                set.Add(forbidden);
                cuts[j]=Add(Metal[5][j],5,[forbidden,One(choice[j]),One(Ectoplasm,4)],archive:true);
            }
            foreach(int armor in choice)set.Add(One(armor));
            set.Add(One(Ectoplasm,12));
            heroCuts.Add(Add(ItemType<HeroPlateSet>(),5,set),cuts);
        }
    }
    internal static bool SplitHero(int[] history,out int[] cuts){
        cuts=null;
        return history is {Length:1} && heroCuts.TryGetValue(history[0],out cuts);
    }
    private static void Wings() {
        var p=Forge.Paths[Gear[11][3]].Plain;
        int Plate(int stage)=>Metal[stage][3];
        Add(Plate(2),2,[p[2],p[9]]);
        Add(Plate(3),3,[p[1]]);
        Add(Plate(4),4,[p[3],p[8]]);
        Add(Plate(5),5,[p[5],p[6],p[7]]);
        Add(Plate(6),6,[p[4],p[0]]);
        Add(Plate(7),7,[p[10],p[11],p[12],p[13],p[14]]);
        Add(Plate(7),7,[p[10],p[11],p[12],p[13],One(Hoverboard),One(LunarBar,Forge.ClassicBars)],classic:true);
    }

    // Upgrading builds one set of Terraspark Boots inside the wings.
    // The direct routes keep Scale6Pinion (Beetle Wings + assembled boots).
    // Keep the exact A5 receipt keys for upgrades, recolours and shimmer.
    internal static int BootPart(int step)=>step switch {
        2=>WaterWalkingBoots,3=>FrostsparkBoots,4=>ObsidianSkull,
        5=>LavaCharm,6=>ObsidianRose,_=>0
    };
    private static void WingStep(int target,int stage,List<Part> parts){
        int boot=BootPart(stage);
        if(boot==0)return;
        // Price also archives both paid and gel-free historical plans.
        TrialForge.Price(target,parts);
        if(stage==6)parts[0]=One(BeetleWings);
        parts.Add(One(boot));
    }
    // Reuse the live sword recipe amounts, including mods that change souls or bars.
    private static int Cost(int weapon,int material,int fallback) {
        for(int i=0;i<Recipe.numRecipes;i++){
            var r=Main.recipe[i];
            if(!r.Disabled && r.createItem.type==weapon)
                foreach(var part in r.requiredItem) if(part.type==material)return part.stack;
        }
        return fallback;
    }
    private static void Edges(List<Part> p,int stage,bool crimson=false) {
        void Extra(int result,string name,int cost) {
            int id=Cal(name);
            if(id>0 && ModLoader.HasMod("CalamityMod"))p.Add(One(id,Cost(result,id,cost)));
        }
        switch(stage) {
            case 2:p.Add(One(crimson?BloodButcherer:LightsBane));break;
            case 3:
                p.AddRange([One(Muramasa),One(BladeofGrass),One(FieryGreatsword)]);
                Extra(NightsEdge,"PurifiedGel",10);break;
            case 4:p.Add(One(Excalibur));break;
            case 5:
                foreach(int soul in new[]{SoulofMight,SoulofSight,SoulofFright})
                    p.Add(One(soul,Cost(TrueNightsEdge,soul,20)));
                p.Add(One(ChlorophyteBar,Cost(TrueExcalibur,ChlorophyteBar,24)));break;
            case 6:
                p.Add(One(BrokenHeroSword));
                Extra(TerraBlade,"LivingShard",12);break;
            case 7:
                foreach(int id in new[]{CopperShortsword,EnchantedSword,Starfury,BeeKeeper,Seedler,TheHorsemansBlade,InfluxWaver,Meowmere,StarWrath})
                    p.Add(One(id));
                Extra(Zenith,"AuricBar",5);break;
        }
    }
    private static Part Ingot(int rank,int column){
        int[][] bars=[[3,4,3,2],[2,4,2,2],[3,7,5,5],[4,6,5,5]];
        string[] names=[Cal("UelibloomBar")>0?"UelibloomBar":"TarragonBar","CosmiliteBar","AuricBar","ShadowspecBar"];
        return One(Cal(names[rank-8]),bars[rank-8][column]);
    }
    private static void Combine(List<Part> parts) {
        for(int i=0;i<parts.Count;i++)for(int k=parts.Count-1;k>i;k--)
            if(parts[i].Group==null && parts[k].Group==null && parts[i].Types[0]==parts[k].Types[0]){
                parts[i]=One(parts[i].Types[0],parts[i].Stack+parts[k].Stack);parts.RemoveAt(k);
            }
    }
    internal static void Make(int forge) {
        HeroSets();
        TrialForge.ReverseRecipes();
        for(int j=0;j<4;j++){
            bool wing=j==3;
            if(wing)Wings();else Armor(j);
            int first=wing?2:1;
            List<Part> direct=[];
            for(int s=first;s<=7;s++) {
                List<Part> step=[One(Metal[s][j])];
                if (s!=7 || !Forge.Extended)step.Add(One(Gel[s]));
                direct.AddRange(step);
                if(!wing && s==2)direct[direct.Count-step.Count]=Group("Scarlet"+j);
                if(s>first)step.Add(s==3?Group("Evil"+j):One(Gear[s-1][j]));
                if(s==2){
                    List<Part> alternative=new(step);
                    if(wing){Edges(alternative,s,true);WingStep(Gear[12][j],s,alternative);}else alternative[0]=One(Scarlet(j));
                    Add(Gear[12][j],2,alternative);
                }
                if(wing && !(s==7&&Forge.Extended)){
                    Edges(step,s);
                    WingStep(Gear[s][j],s,step);
                }
                Add(Gear[s==7&&!Forge.Extended?11:s][j],s,step);
            }
            if(Forge.Extended) {
                for(int r=8;r<=11;r++){
                    var ingot=Ingot(r,j);
                    direct.Add(ingot);
                    List<Part> refine=[One(Gear[r-1][j]),ingot];
                    if(r==11) {
                        refine.Add(One(Gel[7]));direct.Add(One(Gel[7]));
                        if(wing)Edges(refine,7);
                    }
                    int station=r==11?forge:r==8?TileID.AdamantiteForge:r==10&&TryFind<ModTile>("CalamityMod/CosmicAnvil",out var anvil)?anvil.Type:TileID.LunarCraftingStation;
                    Add(Gear[r][j],r==11?11:7,refine,station);
                }
            }
            if(wing) {
                List<Part> whole=new(direct){One(Zenith)};
                Add(Gear[11][j],11,whole,forge);
                direct.Add(One(TerraBlade));
                Edges(direct,7);
                Combine(direct);
            }
            Add(Gear[11][j],11,direct,forge);
        }
    }
}
