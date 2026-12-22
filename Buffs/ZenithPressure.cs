using Terraria;
using Terraria.ModLoader;
using ProjectZenith.Common;

namespace ProjectZenith.Buffs;

// One native slot. The potency and continuous exposure belong to this NPC,
// never to the shared ModBuff singleton or the last player to hit the enemy.
public sealed class ZenithPressure : ModBuff
{
    public override void SetStaticDefaults()
    {
        Main.debuff[Type] = true;
        Main.buffNoSave[Type] = true;
    }

    public override void Update(NPC npc, ref int buffIndex) =>
        npc.GetGlobalNPC<PressureState>().Advance(npc);

    public override bool ReApply(NPC npc, int time, int buffIndex) =>
        npc.GetGlobalNPC<PressureState>().Unbound && time < PressureState.UnboundTime;
}
