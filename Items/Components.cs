using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ProjectZenith.Items;

public abstract class Component : ForgedPiece
{
    public override void SetDefaults()
    {
        Item.width = Item.height = 22;
        Item.maxStack = Item.CommonMaxStack;
        Item.rare = ItemRarityID.LightPurple;
        Item.value = Item.sellPrice(gold: 1);
    }
}
public sealed class OriginCrown : Component { }
public sealed class OriginPlate : Component { }
public sealed class OriginLegs : Component { }
public sealed class OriginPinion : Component { }
public sealed class JourneyCrown : Component { }
public sealed class JourneyPlate : Component { }
public sealed class JourneyLegs : Component { }
public sealed class JourneyPinion : Component { }
