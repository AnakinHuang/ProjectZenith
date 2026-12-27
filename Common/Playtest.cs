using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using ProjectZenith.Items;

namespace ProjectZenith.Common;

public sealed class Playtest : ModCommand
{
    public override CommandType Type => CommandType.Chat;
    public override string Command => "pz";
    // Resolve the active client configuration at dispatch, including after a live edit.
    private static bool Enabled => ModContent.GetInstance<VortexDisplay>()?.DebugMode == true;
    private static string DisabledHint => Language.GetTextValue("Mods.ProjectZenith.DebugDisabled");
    public override string Usage => !Enabled ? DisabledHint : "/pz | /pz hide | /pz lens | /pz turn [a|b] | /pz point [a|b] | /pz opacity [0-100|default] | /pz jump | /pz kit";
    public override string Description => !Enabled ? DisabledHint : Language.GetTextValue("Mods.ProjectZenith.Help");

    public override void Action(CommandCaller caller, string input, string[] args)
    {
        if (!Enabled) {
            caller.Reply(DisabledHint);
            return;
        }

        static string Toggle(bool on) => GearText.Text(on?"Enabled":"Disabled");
        var player = caller.Player;
        var p = player.GetModPlayer<ZenithPlayer>();
        string LensLabel() => Language.GetTextValue(p.OffsetLens
            ? "Mods.ProjectZenith.OffsetLens" : "Mods.ProjectZenith.CenteredLens");
        string TurnLabel() => Language.GetTextValue(p.LinkedTurn
            ? "Mods.ProjectZenith.TurnLinked" : "Mods.ProjectZenith.TurnBody");
        string PointLabel() => Language.GetTextValue(p.RearPoint
            ? "Mods.ProjectZenith.PointRear" : "Mods.ProjectZenith.PointClassic");
        string OpacityLabel() => Language.GetTextValue("Mods.ProjectZenith.BodyOpacity",p.BodyOpacity);
        if (args.Length == 0) {
            var g=Tuning.Gear;
            caller.Reply(GearText.ProfileName+" · "+g,new Color(243,215,153));
            caller.Reply(Language.GetTextValue("Mods.ProjectZenith.Status",
                Toggle(p.Full), p.Ward.Charge, GearText.Seconds(p.Ward.DodgeReady ? g.WardTicks : p.Ward.Meter), player.statLifeMax2,
                player.maxMinions, player.maxTurrets, Toggle(p.Wings), Toggle(!p.Hidden), (p.RealTicks(p.Ward.DodgeWait) + 59) / 60,GearText.Seconds(g.WardTicks)), Color.Aquamarine);
            caller.Reply(LensLabel(), Color.Aquamarine);
            caller.Reply(TurnLabel(), Color.Aquamarine);
            caller.Reply(OpacityLabel(),Color.Aquamarine);
            if (p.Full) {
                var phase = player.GetModPlayer<VortexPlayer>();
                caller.Reply(Language.GetTextValue(phase.Active ? "Mods.ProjectZenith.PhaseOn" : "Mods.ProjectZenith.PhaseOff",phase.Active?g.PhaseMirror:g.Mirror,g.PhasePower,g.PhaseCrit,g.PhaseVelocity),
                    new Color(99,237,192));
                var dash=player.GetModPlayer<ZenithRush>();
                int boost=dash.GearBonus;
                caller.Reply(Language.GetTextValue("Mods.ProjectZenith.RushInfo",boost.ToString("+0;-0;0"),
                    GearText.Seconds(p.RealTicks(dash.Wait)),dash.WallSeconds,RiftPath.Allowance(boost)),new Color(228,235,159));
                var (life, mana) = p.Nebula.Recovery(player, p.Full);
                caller.Reply(Language.GetTextValue("Mods.ProjectZenith.NebulaStatus",
                    p.Nebula.Stage, (int)MathF.Round(p.Nebula.Damage*100), (int)MathF.Round(p.Nebula.Size*100),
                    life, mana), new Color(235,180,255));
            }
            if (p.Wings) {
                var wing = p.Volley;
                string phase = wing.Flight.Active ? "Flight" : wing.Ready ? "Ready" : "Charge";
                caller.Reply(Language.GetTextValue("Mods.ProjectZenith.VolleyStatus",
                    Language.GetTextValue("Mods.ProjectZenith.Volley" + phase), wing.LastHeal), new Color(255, 220, 142));
            }
            // Use the real held instance. Inventory tooltips can be based on a
            // preview clone with the same item ID and different modifiers.
            var weapon = player.HeldItem;
            if (p.Full && Empyrean.Weapon(weapon)) {
                caller.Reply(PointLabel(),new Color(255,179,193));
                var well=player.GetModPlayer<EmpyreanPlayer>().Well;
                caller.Reply(Language.GetTextValue("Mods.ProjectZenith.GravityStatus",
                    (int)MathF.Round(Empyrean.Charge(player)*100),well.Time>0?well.Growth:0,
                    well.Time>0?well.Absorbed:0,GearText.Seconds(well.Time),GearText.Seconds(p.RealTicks(well.Lock)),
                    (well.Time>0?well.Radius/16f:0).ToString("0.##")),
                    new Color(255,151,169));
            }
            if (weapon.type == ItemID.Zenith) {
                string mode = !p.Full || player.dead || !player.active ? "Ordinary" :
                    ZenithRelease.EarthTuning ? "Earth" : "Unbound";
                caller.Reply(Language.GetTextValue("Mods.ProjectZenith.SwordStats",
                    Language.GetTextValue("Mods.ProjectZenith.Sword" + mode),
                    player.GetWeaponDamage(weapon), player.GetWeaponCrit(weapon),
                    player.GetWeaponKnockback(weapon, weapon.knockBack).ToString("0.###"),
                    player.GetAdjustedItemScale(weapon).ToString("0.####")), Color.Aquamarine);
            }
            return;
        }
        if (args[0].Equals("opacity",StringComparison.OrdinalIgnoreCase)) {
            if (args.Length == 1) p.SetOpacity(p.BodyOpacity switch { 100=>85, 85=>75, 75=>55, _=>100 });
            else if (args.Length==2 && args[1].Equals("default",StringComparison.OrdinalIgnoreCase)) p.ResetOpacity();
            else if (args.Length == 2 && int.TryParse(args[1].TrimEnd('%'), out int n) && n is >=0 and <=100)
                p.SetOpacity(n);
            else { caller.Reply(Usage); return; }
            caller.Reply(OpacityLabel(),new Color(201,187,255));
            return;
        }
        if (args[0].Equals("point",StringComparison.OrdinalIgnoreCase)) {
            if (args.Length==1) p.SetPoint(!p.RearPoint);
            else if (args.Length==2 && args[1].Equals("a",StringComparison.OrdinalIgnoreCase)) p.SetPoint(false);
            else if (args.Length==2 && args[1].Equals("b",StringComparison.OrdinalIgnoreCase)) p.SetPoint(true);
            else { caller.Reply(Usage); return; }
            caller.Reply(PointLabel(),new Color(255,179,193));
            return;
        }
        if (args[0].Equals("turn", StringComparison.OrdinalIgnoreCase)) {
            if (args.Length == 1) p.SetTurn(!p.LinkedTurn);
            else if (args.Length == 2 && args[1].Equals("a", StringComparison.OrdinalIgnoreCase)) p.SetTurn(false);
            else if (args.Length == 2 && args[1].Equals("b", StringComparison.OrdinalIgnoreCase)) p.SetTurn(true);
            else { caller.Reply(Usage); return; }
            caller.Reply(TurnLabel(),Color.Aquamarine);
            return;
        }
        if (args.Length == 1 && args[0].Equals("jump",StringComparison.OrdinalIgnoreCase)) {
            var jump=p.obstacleJump;
            caller.Reply(Language.GetTextValue("Mods.ProjectZenith.JumpReport",Toggle(p.Wings && LedgeInput.Enabled),jump.Launches,(jump.LastRise/16f).ToString("0.##"),
                (Player.jumpSpeed*60f/16f).ToString("0.##"),(player.gravity*3600f/16f).ToString("0.##")),Color.Aquamarine);
            return;
        }
        if (args.Length == 1 && args[0].Equals("lens", StringComparison.OrdinalIgnoreCase)) {
            p.ToggleLens();
            caller.Reply(LensLabel(), Color.Aquamarine);
            return;
        }
        if (args.Length == 1 && args[0].Equals("hide", StringComparison.OrdinalIgnoreCase)) { p.Toggle(); return; }
        if (args.Length != 1 || !args[0].Equals("kit", StringComparison.OrdinalIgnoreCase)) { caller.Reply(Usage); return; }
        if (Main.netMode != NetmodeID.SinglePlayer || player.dead) {
            caller.Reply(Language.GetTextValue("Mods.ProjectZenith.LocalOnly"));
            return;
        }
        int[] types = { ModContent.ItemType<ZenithHelm>(), ModContent.ItemType<ZenithPlate>(),
            ModContent.ItemType<ZenithGreaves>(), ModContent.ItemType<ZenithWings>(), ModContent.ItemType<ZenithSigil>() };
        int free = 0;
        for (int slot = 0; slot < 50; slot++) if (player.inventory[slot].IsAir) free++;
        if (free < types.Length) { caller.Reply(Language.GetTextValue("Mods.ProjectZenith.Space")); return; }
        foreach (int type in types) player.QuickSpawnItem(player.GetSource_Misc("ProjectZenith.Playtest"), type);
        caller.Reply(Language.GetTextValue("Mods.ProjectZenith.Kit"), Color.Aquamarine);
    }
}
