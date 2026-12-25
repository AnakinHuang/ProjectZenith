using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using ProjectZenith.Items;
using static Terraria.ID.ItemID;

namespace ProjectZenith.Common;

// The persistent slot order is independent of both the crafting stages
// and their presentation. Never reorder an existing slot or its choices.
public sealed class Forge : ModSystem
{
    internal sealed record Part(string Group, int[] Types, int Stack = 1)
    {
        internal void Add(Recipe r) {
            if (Group == null) r.AddIngredient(Types[0], Stack);
            else r.AddRecipeGroup("ProjectZenith:" + Group, Stack);
        }
    }
    internal enum Stage { Whole, Start, End }
    internal sealed record Path(Part[] Plain, Part[] Cal, Stage Page, int[] Opening, int[] Arrival, int[] Finish, int HaloSource=0)
    {
        internal bool Final => Page==Stage.Whole;
        internal Part[] Materials(bool cal) => cal && Final ? Cal : Plain;
        internal IEnumerable<int> Section(Stage page,bool old=false) => page switch {
            Stage.Start => old ? Enumerable.Range(0,4) : Opening,
            Stage.End => old ? Enumerable.Range(4,4) : Arrival,
            _ => throw new ArgumentOutOfRangeException(nameof(page))
        };
        internal IEnumerable<int> Closing(bool cal) =>
            Finish.Concat(Enumerable.Range(Plain.Length, Materials(cal).Length-Plain.Length));
    }
    internal static readonly Dictionary<int,Path> Paths = new();
    internal static bool Extended { get; private set; }
    internal static ModItem Elemental { get; private set; }
    internal static DamageClass TrueMelee { get; private set; }
    internal const int ClassicBars = 8;
    private int forge;
    private readonly HashSet<string> groups = new();
    private static Part One(int type,int stack=1) => new(null,[type],stack);
    private Part Either(string key, params int[] ids) {
        if (groups.Add(key)) RecipeGroup.RegisterGroup("ProjectZenith:" + key, new RecipeGroup(
            () => Language.GetTextValue("Mods.ProjectZenith.Groups." + key), ids));
        return new(key,ids);
    }

    public override void AddRecipeGroups()
    {
        groups.Clear();
        Paths.Clear();
        bool present = ModLoader.TryGetMod("CalamityMod", out var cal);
        int Find(string name) => present && cal.TryFind<ModItem>(name,out var i) ? i.Type : 0;
        int auric=Find("AuricBar"), shadow=Find("ShadowspecBar");
        int[] rogue=[Find("EmpyreanMask"),Find("EmpyreanCloak"),Find("EmpyreanCuisses")];
        Elemental = present && cal.TryFind<ModItem>("ElementalGauntlet",out var glove) ? glove : null;
        TrueMelee = present && cal.TryFind<DamageClass>("TrueMeleeDamageClass",out var melee) ? melee : null;
        bool complete = Elemental!=null && auric>0 && shadow>0 && rogue.All(i=>i>0) &&
            ModContent.TryFind<ModTile>("CalamityMod/DraedonsForge",out _);
        if (present && !complete) Mod.Logger.Warn("Calamity forge material missing. Using the vanilla route.");
        Extended=complete && ModContent.GetInstance<ZenithBalance>().CalamityForge;
        forge=Extended ? cal.Find<ModTile>("DraedonsForge").Type : TileID.LunarCraftingStation;

        Part[] baseSigil=[One(FireGauntlet),One(Zenith)];
        Part[] calSigil=complete?[One(Elemental.Type),One(Zenith),One(auric,3),One(shadow,4)]:null;
        Paths.Add(ModContent.ItemType<ZenithSigil>(),new(baseSigil,calSigil,Stage.Whole,[],[],[0,1]));

        // A final, fixed ingredient, outside the 20 legacy receipt slots.
        // Keep all existing world-alternative and Calamity indices stable.
        int[] forbidden=[AncientBattleArmorHat, AncientBattleArmorShirt, AncientBattleArmorPants];
        int[] CopperArmor=[CopperHelmet,CopperChainmail,CopperGreaves];
        int[] EvilArmor=[ShadowHelmet,ShadowScalemail,ShadowGreaves];
        int[] MeteorArmor=[MeteorHelmet,MeteorSuit,MeteorLeggings];
        int[] BeeArmor=[BeeHeadgear,BeeBreastplate,BeeGreaves];
        int[] BeetleArmor=[BeetleHelmet,BeetleScaleMail,BeetleLeggings];
        int[] ChloroArmor=[ChlorophyteMask,ChlorophytePlateMail,ChlorophyteGreaves];
        int[] DarkArmor=[SpookyHelmet,SpookyBreastplate,SpookyLeggings];
        int[] MushroomArmor=[ShroomiteMask,ShroomiteBreastplate,ShroomiteLeggings];
        int[] MythrilArmor=[MythrilHood,MythrilChainmail,MythrilGreaves];
        int[] AdamantArmor=[AdamantiteHelmet,AdamantiteBreastplate,AdamantiteLeggings];
        int[] HolyArmor=[HallowedMask,HallowedPlateMail,HallowedGreaves];
        int[] GhostArmor=[SpectreMask,SpectreRobe,SpectrePants];
        int[] TavernArmor=[SquireAltHead,SquireAltShirt,SquireAltPants];
        int[] SolarArmor=[SolarFlareHelmet,SolarFlareBreastplate,SolarFlareLeggings];
        int[] VortexArmor=[VortexHelmet,VortexBreastplate,VortexLeggings];
        int[] NebulaArmor=[NebulaHelmet,NebulaBreastplate,NebulaLeggings];
        int[] StardustArmor=[StardustHelmet,StardustBreastplate,StardustLeggings];

        void PathFor<T,A,B>(int column,params Part[] pieces) where T:ModItem where A:ModItem where B:ModItem {
            Part[] longer=null;
            if (complete) {
                // 10/20/15 and 12/18/15 divided by three and rounded to
                // the nearest whole ingot. The boots share the leg budget.
                var list=pieces.ToList();
                if (column<3) list.Add(One(rogue[column]));
                list.Add(One(auric,column==0?3:column==1?7:5));
                list.Add(One(shadow,column==0?4:column==1?6:5));
                longer=list.ToArray();
            }
            // Resolve representative ItemIDs against the original receipt slots.
            // Inspect stage first; an item's numeric ID is not a progression rank.
            // Terraspark is the capstone boot, so it goes in the second pinion.
            int[] Select(params int[] ids) => ids.Select(id=>Array.FindIndex(pieces,
                x=>Array.IndexOf(x.Types,id)>=0)).ToArray();
            int[] opening=column==3 ? Select(CreativeWings,FlyingCarpet) :
                Select(CopperArmor[column],EvilArmor[column],MeteorArmor[column],BeeArmor[column]);
            int[] arrival=column==3 ?
                Select(AngelWings,BeeWings,FlameWings,LeafWings,Hoverboard,SpookyWings,BeetleWings,TerrasparkBoots) :
                Select(MythrilArmor[column],AdamantArmor[column],HolyArmor[column],ChloroArmor[column],
                    MushroomArmor[column],GhostArmor[column],DarkArmor[column],BeetleArmor[column],TavernArmor[column]);
            int[] finish=column==3 ? Select(WingsSolar,WingsVortex,WingsNebula,WingsStardust,LongRainbowTrailWings) :
                Select(SolarArmor[column],VortexArmor[column],NebulaArmor[column],StardustArmor[column]);
            if (!opening.Concat(arrival).Concat(finish).OrderBy(i=>i).SequenceEqual(Enumerable.Range(0,pieces.Length)) ||
                pieces[0].Types.Length!=1 || (longer??pieces).Length>20 || pieces.Any(x=>x.Types.Length>8))
                throw new InvalidOperationException("Invalid Zenith journey or receipt for "+typeof(T).Name);
            Path path=new(pieces,longer,Stage.Whole,opening,arrival,finish,column<3?forbidden[column]:0);
            Paths.Add(ModContent.ItemType<A>(),path with {Page=Stage.Start,Cal=null,HaloSource=0});
            Paths.Add(ModContent.ItemType<B>(),path with {Page=Stage.End,Cal=null,HaloSource=0});
            Paths.Add(ModContent.ItemType<T>(),path);
        }
        PathFor<ZenithHelm,OriginCrown,JourneyCrown>(0,
            One(CopperArmor[0]),Either("EvilHead",EvilArmor[0],CrimsonHelmet),One(MeteorArmor[0]),One(BeeArmor[0]),
            One(BeetleArmor[0]),Either("Chlorophyte",ChloroArmor[0],ChlorophyteHelmet,ChlorophyteHeadgear),
            One(DarkArmor[0]),Either("Shroomite",MushroomArmor[0],ShroomiteHelmet,ShroomiteHeadgear),
            Either("AnvilHead",MythrilArmor[0],MythrilHelmet,MythrilHat,OrichalcumMask,OrichalcumHelmet,OrichalcumHeadgear),
            Either("ForgeHead",AdamantArmor[0],AdamantiteMask,AdamantiteHeadgear,TitaniumHelmet,TitaniumMask,TitaniumHeadgear),
            Either("Sacred",HolyArmor[0],HallowedHeadgear,HallowedHelmet,HallowedHood),
            Either("Spirit",GhostArmor[0],SpectreHood),Either("SentryHead",TavernArmor[0],ApprenticeAltHead,HuntressAltHead,MonkAltHead),
            One(SolarArmor[0]),One(VortexArmor[0]),One(NebulaArmor[0]),One(StardustArmor[0]));
        PathFor<ZenithPlate,OriginPlate,JourneyPlate>(1,
            One(CopperArmor[1]),Either("EvilChest",EvilArmor[1],CrimsonScalemail),One(MeteorArmor[1]),One(BeeArmor[1]),
            Either("Beetle",BeetleArmor[1],BeetleShell),One(ChloroArmor[1]),One(DarkArmor[1]),One(MushroomArmor[1]),
            Either("AnvilChest",MythrilArmor[1],OrichalcumBreastplate),Either("ForgeChest",AdamantArmor[1],TitaniumBreastplate),
            One(HolyArmor[1]),One(GhostArmor[1]),Either("SentryChest",TavernArmor[1],ApprenticeAltShirt,HuntressAltShirt,MonkAltShirt),
            One(SolarArmor[1]),One(VortexArmor[1]),One(NebulaArmor[1]),One(StardustArmor[1]));
        PathFor<ZenithGreaves,OriginLegs,JourneyLegs>(2,
            One(CopperArmor[2]),Either("EvilLegs",EvilArmor[2],CrimsonGreaves),One(MeteorArmor[2]),One(BeeArmor[2]),
            One(BeetleArmor[2]),One(ChloroArmor[2]),One(DarkArmor[2]),One(MushroomArmor[2]),
            Either("AnvilLegs",MythrilArmor[2],OrichalcumLeggings),Either("ForgeLegs",AdamantArmor[2],TitaniumLeggings),
            One(HolyArmor[2]),One(GhostArmor[2]),Either("SentryLegs",TavernArmor[2],ApprenticeAltPants,HuntressAltPants,MonkAltPants),
            One(SolarArmor[2]),One(VortexArmor[2]),One(NebulaArmor[2]),One(StardustArmor[2]));
        PathFor<ZenithWings,OriginPinion,JourneyPinion>(3,
            One(TerrasparkBoots),Either("Angels",AngelWings,DemonWings),Either("Cloud",CreativeWings,BundleofBalloons),One(BeeWings),
            One(BeetleWings),One(LeafWings),One(SpookyWings),One(Hoverboard),
            One(FlameWings),One(FlyingCarpet),One(WingsNebula),One(WingsVortex),One(WingsSolar),One(WingsStardust),One(LongRainbowTrailWings));
    }
    public override void AddRecipes()
    {
        var seal=Recipe.Create(ModContent.ItemType<ZenithSigil>());
        foreach(var part in Paths[ModContent.ItemType<ZenithSigil>()].Materials(Extended))part.Add(seal);
        seal.AddTile(forge);
        seal.Register();
        Assemble<ZenithHelm,OriginCrown,JourneyCrown>();
        Assemble<ZenithPlate,OriginPlate,JourneyPlate>();
        Assemble<ZenithGreaves,OriginLegs,JourneyLegs>();
        Assemble<ZenithWings,OriginPinion,JourneyPinion>();
    }
    private void Assemble<T,A,B>() where T:ModItem where A:ModItem where B:ModItem
    {
        var path=Paths[ModContent.ItemType<T>()];
        var parts=path.Materials(Extended);
        void Add<R>(IEnumerable<int> keys,int tile,bool staged=false,bool classic=false) where R:ModItem {
            var r=Recipe.Create(ModContent.ItemType<R>());
            if(staged) r.AddIngredient<A>().AddIngredient<B>();
            foreach(int j in keys) {
                var part=parts[j];
                // Journey Pinion already paid for the first board. Direct
                // recipes need one combined stack for Terraria's item counter.
                if(classic && part.Types[0]==Hoverboard) r.AddIngredient(Hoverboard,2);
                else if(classic && part.Types[0]==LongRainbowTrailWings) {
                    if(staged) r.AddIngredient(Hoverboard);
                    r.AddIngredient(LunarBar,ClassicBars);
                }else part.Add(r);
            }
            if(classic) r.AddCondition(new Condition(Mod.GetLocalization("ClassicWorld"),
                static () => Main.GameMode==GameModeID.Normal));
            if(typeof(R)==typeof(T) && path.HaloSource!=0)r.AddIngredient(path.HaloSource);
            r.AddTile(tile);
            r.Register();
        }
        Add<T>(path.Opening.Concat(path.Arrival).Concat(path.Closing(Extended)),forge);
        Add<A>(path.Opening,TileID.Anvils);
        Add<B>(path.Arrival,TileID.MythrilAnvil);
        Add<T>(path.Closing(Extended),forge,true);
        if(typeof(T)==typeof(ZenithWings)) {
            Add<T>(path.Opening.Concat(path.Arrival).Concat(path.Closing(Extended)),forge,classic:true);
            Add<T>(path.Closing(Extended),forge,staged:true,classic:true);
        }
    }
    public override void Unload(){ Paths.Clear(); groups.Clear(); Extended=false; Elemental=null; TrueMelee=null; }
}
