using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

// UpdateAccessory covers enabled mod slots too. Vanity, inventory and a
// duplicate accessory do not grant another move or extend the wall skip.
// These are PZ tuning values, not Calamity stat fields.
public sealed class RushAccessory : GlobalItem
{
    public override void UpdateAccessory(Item item,Player player,bool hideVisual)
    {
        int percent=item.type switch {
            ItemID.EoCShield => 8,
            ItemID.Tabi => 10,
            ItemID.MasterNinjaGear => 12,
            _ when item.ModItem?.Mod.Name=="CalamityMod" => item.ModItem.Name switch {
                "V8Engine" => 6,
                "DeepDiver" or "CounterScarf" or "V8000Engine" => 10,
                "OrnateShield" or "AsgardsValor" => 12,
                "EvasionScarf" or "ShieldoftheHighRuler" or "StatisNinjaBelt" => 15,
                "ElysianAegis" => 18,
                "AsgardianAegis" => 20,
                "StatisVoidSash" => 25,
                _ => 0
            },
            _ => 0
        };
        if(percent!=0)player.GetModPlayer<ZenithRush>().Offer(percent);
    }
}
