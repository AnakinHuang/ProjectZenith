using Terraria;
using ProjectZenith.Common;

namespace ProjectZenith.Buffs;

// Same lifetime and number placement as Zenith Dodge. Neither the
// vanilla last-second rounding nor a buff-duration modifier drives it.
public sealed class RiftCooldown : EquipmentStatus
{
    private static int Seconds=>Main.LocalPlayer.GetModPlayer<ZenithRush>().WallSeconds;
    public override void ModifyBuffText(ref string name,ref string description,ref int rarityIndex)
    {
        int wait=Seconds;
        description=wait>0 ? GearText.Text("RiftWaiting",wait)
            : GearText.Text("RiftReady",RiftPath.Allowance(Main.LocalPlayer.GetModPlayer<ZenithRush>().GearBonus));
    }
}
