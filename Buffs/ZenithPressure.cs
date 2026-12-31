using Terraria;
using Terraria.ModLoader;
using ProjectZenith.Common;

namespace ProjectZenith.Buffs;

// A shared icon with separate player and NPC clocks. No per-target state here.
public sealed class ZenithPressure : ModBuff
{
    public override void SetStaticDefaults()
    {
        Main.debuff[Type] = true;
        Main.buffNoSave[Type] = true;
    }

    public override void Update(Player player, ref int buffIndex) =>
        player.GetModPlayer<TrialPressure>().Tick();

    public override void ModifyBuffText(ref string name, ref string description, ref int rarityIndex)
    {
        if (Main.gameMenu || Main.LocalPlayer is not {active:true} player) return;
        string status=player.GetModPlayer<TrialPressure>().Status();
        if (status.Length>0) description=status;
    }

    public override void Update(NPC npc, ref int buffIndex) =>
        npc.GetGlobalNPC<PressureState>().Advance(npc);

    public override bool ReApply(NPC npc, int time, int buffIndex) =>
        npc.GetGlobalNPC<PressureState>().Unbound && time < PressureState.UnboundTime;
}
