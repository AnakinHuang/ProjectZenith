using Terraria.ModLoader;
using ProjectZenith.Common;

namespace ProjectZenith.Items;

// Catalogue entries only. No upgrade chain, loot, recipes, research or passive stats.
public abstract class ZenithRelic : ModItem
{
    public override void SetDefaults()
    {
        Item.width=32;
        Item.height=34;
        Item.accessory=true;
        Item.rare=ModContent.RarityType<ZenithAureate>();
        Item.value=0;
    }
    public override bool CanReforge() => false;
    public override bool AllowPrefix(int pre) => false;
}
public sealed class ZenithMirage : ZenithRelic { }
public sealed class ZenithRune : ZenithRelic { }
public sealed class ZenithPact : ZenithRelic { }
public sealed class ZenithScroll : ZenithRelic { }
