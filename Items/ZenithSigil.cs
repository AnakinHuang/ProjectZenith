using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using ProjectZenith.Common;

namespace ProjectZenith.Items;

public sealed class ZenithSigil : ForgedPiece
{
    public override void SetDefaults()
    {
        Item.width=32; Item.height=34;
        Item.accessory=true;
        Item.value=Item.sellPrice(gold:40);
        Item.rare=ModContent.RarityType<ZenithAureate>();
    }
    public override void UpdateAccessory(Player player,bool hideVisual)
    {
        var z=player.GetModPlayer<ZenithPlayer>();
        if(z.Sigil)return;
        z.Sigil=true;
        float extra=Tuning.Gear.GauntletBonus/100f;
        if(Forge.Elemental is {} elemental){
            // 2.2.4 applies eGauntlet, true melee and gloveLevel here, then
            // resolves speed and crit. SigilGauntlet replaces just its Mix proc.
            elemental.UpdateAccessory(player,hideVisual);
            player.GetDamage(DamageClass.Melee)+=.15f*extra;
            player.GetAttackSpeed(DamageClass.Melee)+=.15f*extra;
            player.GetCritChance(DamageClass.Melee)+=5f*extra;
            if(Forge.TrueMelee!=null)player.GetDamage(Forge.TrueMelee)+=.10f*extra;
        }else{
            // Defer the Magma Stone flag until all other accessories have run.
            // PressureContact can then preserve an independent source of fire.
            player.autoReuseGlove=player.meleeScaleGlove=player.kbGlove=true;
            player.GetAttackSpeed(DamageClass.Melee)+=.12f*(1f+extra);
            player.GetDamage(DamageClass.Melee)+=.12f*(1f+extra);
        }
    }
}
