using System;
using System.Reflection;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

// Observe only the native accessory grants the player really receives.
// Inventory items and inactive vanity slots never contribute. Duplicate
// grants cannot inflate a maximum, even across different slot providers.
public sealed class SigilGloves : GlobalItem
{
    private static Func<bool> stacking;
    internal static bool StackSpeed => stacking?.Invoke()==true;
    public override bool IsLoadingEnabled(Mod mod) => ModLoader.HasMod("CalamityMod");

    public override void SetStaticDefaults()
    {
        // Read EVS's effective switch, including its UnNerfs handoff, rather
        // than duplicating the server setting or overriding another provider.
        if (!ModLoader.TryGetMod("EquipmentVanitySwitch",out var evs)) return;
        var feature=evs.Code.GetType("EquipmentVanitySwitch.Common.Functional.CalamityEquipment");
        var getter=feature?.GetProperty("StackGloves",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic)?.GetMethod;
        if (getter?.ReturnType==typeof(bool)) stacking=getter.CreateDelegate<Func<bool>>();
    }

    public override void Unload()=>stacking=null;

    public override void UpdateAccessory(Item item,Player player,bool hideVisual)
    {
        if (Forge.Elemental==null) return;
        int tier=item.type switch {
            ItemID.FeralClaws=>10,
            ItemID.PowerGlove or ItemID.BerserkerGlove or ItemID.MechanicalGlove=>12,
            ItemID.FireGauntlet=>14,
            _=>item.type==Forge.Elemental.Type ? 15 : 0
        };
        if (tier==0) return;
        var state=player.GetModPlayer<PressureContact>();
        if (item.type==Forge.Elemental.Type) state.SeparateElemental=true;
        state.HighestOtherGlove=Math.Max(tier,state.HighestOtherGlove);
    }
}
