using MonoMod.Cil;
using Terraria;
using Terraria.ModLoader;
using Terraria.UI;
using ProjectZenith.Items;

namespace ProjectZenith.Common;

// Keep vanilla's existing ItemSlot.RightClick and ArmorSwap. Only select a
// destination for this accessory. The normal conflict, locked-item and
// mod-slot checks still run immediately afterwards.
public sealed class WingQuickEquip : ModSystem
{
    public override void Load() => IL_ItemSlot.AccessorySwap += Choose;
    public override void Unload() => IL_ItemSlot.AccessorySwap -= Choose;
    private delegate void SlotChoice(AccessorySlotLoader loader, Item item, ref int slot);
    private void Choose(ILContext il) {
        var cursor=new ILCursor(il);
        if(!cursor.TryGotoNext(i=>i.MatchCallOrCallvirt<AccessorySlotLoader>(nameof(AccessorySlotLoader.ModifyDefaultSwapSlot)))){
            Mod.Logger.Warn("Quick equip will use default accessory routing on this build.");
            return;
        }
        cursor.Remove();
        cursor.EmitDelegate<SlotChoice>(DefaultSlot);
    }

    private static void DefaultSlot(AccessorySlotLoader loader,Item item,ref int slot) {
        if (item.ModItem is not ZenithWings gear) {
            loader.ModifyDefaultSwapSlot(item,ref slot);
            return;
        }
        // A vanilla accessory slot selected by the engine wins. If all are
        // full, prefer the first usable one, exactly as for a regular item.
        if (slot>=0 && slot<7) return;
        var p=Main.LocalPlayer;
        for(int i=3;i<10;i++) {
            if(!p.IsItemSlotUnlockedAndUsable(i)||!ItemLoader.CanEquipAccessory(p,item,i,false))continue;
            slot=i-3;
            return;
        }
        // Some loadouts require a dedicated slot. A type-only boot registry
        // must never steal a flight-enabled pair from a compatible wing slot.
        string preferred=gear.FlightEnabled?"WingSlotExtra":"ShoeSlot";
        foreach(var candidate in ModContent.GetContent<ModAccessorySlot>()){
            int n=candidate.Type;
            if(candidate.Mod.Name!=preferred || !loader.ModdedIsSpecificItemSlotUnlockedAndUsable(n,p,false) ||
               !loader.CanPlayerAcceptItem(p,n,item,-10) || !ItemLoader.CanEquipAccessory(p,item,n,true))continue;
            slot=20+n;
            return;
        }
        if(slot<0)loader.ModifyDefaultSwapSlot(item,ref slot);
    }
}
