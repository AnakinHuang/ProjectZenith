using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using ProjectZenith.Items;
using Part = ProjectZenith.Common.Forge.Part;

namespace ProjectZenith.Common;

// Rebuild both bills whenever Calamity is available. Only the selected
// forge route is craftable. A switch of presets cannot rewrite a receipt.
internal static class RelicForge
{
    internal static readonly int[] Flowers = [ItemID.ManaFlower, ItemID.ArcaneFlower, ItemID.MagnetFlower, ItemID.ManaCloak];
    internal static readonly int[] Sentries = [ItemID.ApprenticeScarf, ItemID.SquireShield, ItemID.HuntressBuckler, ItemID.MonkBelt];
    private static readonly Dictionary<Affinity, ModItem> upgrades = new();
    private static readonly HashSet<int> native = new(), extended = new();
    private const string FlowerGroup="RelicFlower", SentryGroup="RelicSentry";

    // A direct base can belong to either bill even after changing presets.
    private static readonly HashSet<int> bases = new();
    internal static bool IsBase(int type)=>bases.Contains(type);
    internal static void Clear() { bases.Clear(); upgrades.Clear(); native.Clear(); extended.Clear(); CalamityRelics.Clear(); }
    internal static void Groups()
    {
        Clear();
        bases.Add(ItemID.ReconScope);
        bases.Add(ItemID.PapyrusScarab);
        bases.Add(ModContent.ItemType<DuskbloodMirror>());
        void Group(string key,int[] ids) => RecipeGroup.RegisterGroup("ProjectZenith:"+key,
            new RecipeGroup(()=>GearText.Text(key), ids));
        Group(FlowerGroup,Flowers);
        Group(SentryGroup,Sentries);
        if (!ModLoader.TryGetMod("CalamityMod",out var cal)) return;
        void Find(Affinity form,string name) {
            if (cal.TryFind<ModItem>(name,out var piece)) { upgrades[form]=piece; bases.Add(piece.Type); }
            else cal.Logger.Warn($"Project Zenith cannot find {name}. Using the standalone accessory.");
        }
        Find(Affinity.Vortex,"PlanebreakersPouch");
        Find(Affinity.Nebula,"EtherealTalisman");
        Find(Affinity.Stardust,"Nucleogenesis");
        Find(Affinity.Empyrean,"Nanotech");
        CalamityRelics.Bind(cal);
    }

    internal static ModItem Inherited(ZenithRelic item)
    {
        if (!upgrades.TryGetValue(item.Form,out var piece)) return null;
        if (item.History is {Length:>0} bill) {
            if (native.Contains(bill[0])) return null;
            if (extended.Contains(bill[0])) return piece;
        }
        return Forge.Extended ? piece : null;
    }
    internal static int Flower(int[] bill) => bill is {Length:>1} && native.Contains(bill[0]) &&
        (uint)bill[1]<Flowers.Length ? Flowers[bill[1]] : ItemID.ManaFlower;

    internal static void Make(int station)
    {
        static Part One(int id)=>new(null,[id]);
        void Register<T>(Affinity form,Part solo) where T:ZenithRelic {
            int type=ModContent.ItemType<T>();
            bool has=upgrades.TryGetValue(form,out var upgrade);
            void Plan(bool cal,bool gel) {
                List<Part> price=[cal ? One(upgrade.Type) : solo];
                if (form==Affinity.Stardust) price.Add(new(SentryGroup,Sentries));
                price.Add(One(ItemID.Zenith));
                if (gel) price.Add(One(TrialForge.Gel(8)));
                int key;
                if (cal==(Forge.Extended && has) && gel!=TrialForge.Free) {
                    var recipe=Recipe.Create(type);
                    foreach(var part in price) part.Add(recipe);
                    recipe.AddTile(station).AddCondition(JourneyForge.Gate(11)).Register();
                    key=Ledger.Add(recipe,price);
                } else key=Ledger.Archive(type,price);
                (cal?extended:native).Add(key);
            }
            Plan(false,false); Plan(false,true);
            if (has) { Plan(true,false); Plan(true,true); }
        }
        Register<ZenithMirage>(Affinity.Vortex,One(ItemID.ReconScope));
        Register<ZenithRune>(Affinity.Nebula,new(FlowerGroup,Flowers));
        Register<ZenithPact>(Affinity.Stardust,One(ItemID.PapyrusScarab));
        Register<ZenithScroll>(Affinity.Empyrean,One(ModContent.ItemType<DuskbloodMirror>()));
    }
}

