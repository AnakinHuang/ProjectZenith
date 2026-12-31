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
    public override string Usage => !Enabled ? DisabledHint : "/pz | /pz hide | /pz lens | /pz turn [a|b] | /pz point [a|b] | /pz opacity [0-100|default] | /pz jump | /pz replay | /pz opening [stop] | /pz ending win|loss|stop | /pz kit | /pz relics | /pz sword | /pz tier 1..7 [red] | /pz tier moon|tarragon|cosmilite|auric";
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
        using var scope=new Ascent.Scope(player);
        if(args.Length==1&&args[0].Equals("sword",StringComparison.OrdinalIgnoreCase)){
            caller.Reply(player.GetModPlayer<SwordTrace>().BeginTrace(),Color.Aquamarine);
            return;
        }
        if(args.Length>0&&args[0].Equals("ending",StringComparison.OrdinalIgnoreCase)){
            string mode=args.Length==2?args[1].ToLowerInvariant():"";
            caller.Reply(mode is "win" or "loss" or "stop"?ZenithFarewell.Rehearse(player,mode):Usage);
            return;
        }
        if(args.Length>0&&args[0].Equals("opening",StringComparison.OrdinalIgnoreCase)){
            bool stop=args.Length==2&&args[1].Equals("stop",StringComparison.OrdinalIgnoreCase);
            caller.Reply(args.Length==1||stop?ZenithArrival.Rehearse(player,stop):Usage);
            return;
        }
        if(args.Length==1&&args[0].Equals("replay",StringComparison.OrdinalIgnoreCase)){
            var cfg=ModContent.GetInstance<VortexDisplay>();
            caller.Reply(cfg.DisableEffects||cfg.StageAnimation==AscensionPlayback.Off
                ?Chapters.T("请先打开特效与升阶动画。","Enable effects and ascension playback.")
                :player.GetModPlayer<Ascension>().Replay()
                    ?Chapters.T("已安排重播。关闭聊天与背包后开始。","Replay queued. Close chat and inventory to start.")
                    :Chapters.T("请穿齐战盔、胸甲和护胫。","Equip helm, chestplate and greaves."));
            return;
        }
        if(args.Length>0 && args[0].Equals("tier",StringComparison.OrdinalIgnoreCase)) {
            if(Main.netMode!=NetmodeID.SinglePlayer){caller.Reply("/pz tier · Single player only / 仅限单人模式");return;}
            int level=args.Length<2 ? 0 : args[1].ToLowerInvariant() switch {
                "moon"=>7,"tarragon"=>8,"cosmilite"=>9,"auric"=>10,
                "7"=>11,"2" when args.Length>2 && args[2]=="red"=>12,
                _=>int.TryParse(args[1],out int n) && n is >0 and <7?n:0
            };
            if(level==0){caller.Reply(Usage);return;}
            foreach(int item in JourneyForge.Gear[level]) if(item>0) player.QuickSpawnItem(player.GetSource_GiftOrReward(),item);
            return;
        }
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
            if(Main.netMode==NetmodeID.SinglePlayer&&ZenithGod.Active is {Live:true} god){
                caller.Reply(god.VeilReport(),new Color(149,229,255));
                caller.Reply(player.GetModPlayer<GodMotion>().Review(god),Color.LightCyan);
            }
            if(DuelField.Fighting&&Main.netMode==NetmodeID.SinglePlayer&&TrialParty.Available){
                int target=Main.npc[DuelField.Boss].target;
                if(DuelField.Member(target))caller.Reply(Language.GetTextValue("Mods.ProjectZenith.TrialTarget",Main.player[target].name),Color.LightCyan);
                foreach(var ally in Main.ActivePlayers){
                    if(!TrialParty.IsBot(ally.whoAmI))continue;
                    bool inFight=DuelField.Member(ally.whoAmI);
                    var role=Language.GetTextValue("Mods.ProjectZenith."+(inFight?"AllyIn":DuelField.Awaiting(ally.whoAmI)?"AllyReturn":"AllyOut"));
                    var stats=ally.GetModPlayer<ZenithPlayer>();
                    caller.Reply(Language.GetTextValue("Mods.ProjectZenith.AllyStatus",ally.name,role,
                        ally.statLife,ally.statLifeMax2,(int)ally.statDefense,stats.Full?stats.Ward.Charge:0,
                        Math.Max(0,ally.immuneTime)),inFight?Color.Aquamarine:Color.Silver);
                    if(inFight&&ZenithGod.Active is {Live:true} duel)
                        caller.Reply(ally.GetModPlayer<GodMotion>().Review(duel),Color.LightCyan);
                }
            }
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
                caller.Reply(Language.GetTextValue(Empyrean.Native(weapon)?"Mods.ProjectZenith.GravityStatus":"Mods.ProjectZenith.ThrowStatus",
                    (int)MathF.Round(Empyrean.Charge(player)*100),well.Time>0?well.Growth:0,
                    well.Time>0?well.Absorbed:0,GearText.Seconds(well.Time),GearText.Seconds(p.RealTicks(well.Lock)),
                    (well.Time>0?well.Radius/16f:0).ToString("0.##")),
                    new Color(255,151,169));
            }
            if (weapon.type == ItemID.Zenith) {
                string mode = !p.Crowned || player.dead || !player.active ? "Ordinary" :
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
        bool relics=args.Length==1 && args[0].Equals("relics",StringComparison.OrdinalIgnoreCase);
        if (!relics && (args.Length != 1 || !args[0].Equals("kit", StringComparison.OrdinalIgnoreCase))) { caller.Reply(Usage); return; }
        if (Main.netMode != NetmodeID.SinglePlayer || player.dead) {
            caller.Reply(Language.GetTextValue("Mods.ProjectZenith.LocalOnly"));
            return;
        }
        int[] types = relics ? [ModContent.ItemType<ZenithMirage>(),ModContent.ItemType<ZenithRune>(),
            ModContent.ItemType<ZenithPact>(),ModContent.ItemType<ZenithScroll>(),ModContent.ItemType<DuskbloodMirror>()]
            : [ModContent.ItemType<ZenithHelm>(), ModContent.ItemType<ZenithPlate>(),
            ModContent.ItemType<ZenithGreaves>(), ModContent.ItemType<ZenithWings>(), ModContent.ItemType<ZenithSigil>()];
        int free = 0;
        for (int slot = 0; slot < 50; slot++) if (player.inventory[slot].IsAir) free++;
        if (free < types.Length) { caller.Reply(Language.GetTextValue("Mods.ProjectZenith.Space")); return; }
        foreach (int type in types) player.QuickSpawnItem(player.GetSource_Misc("ProjectZenith.Playtest"), type);
        caller.Reply(GearText.Text(relics?"RelicKit":"Kit"), Color.Aquamarine);
    }
}
