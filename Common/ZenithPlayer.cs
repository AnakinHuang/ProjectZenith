using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.GameInput;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ProjectZenith.Common;

public sealed class ZenithPlayer : ModPlayer
{
    public bool Helm, Plate, Boots, Full, Wings, Stride, Sigil;
    internal bool Duskblood, Nanotech;
    private int relics;
    internal Item AmmoPouch;
    private ulong nextMirrorHeal;
    internal static int MirrorCap => (int)MathF.Round(4f*(1f+Items.ZenithRelic.Extra));
    internal bool HasRelic => relics!=0;
    internal bool Wears(Affinity form)=>form is >=Affinity.Vortex and <=Affinity.Empyrean &&
        (relics & (1 << (int)form))!=0;
    internal bool Wear(Affinity form)
    {
        if (Wears(form)) return false;
        relics |= 1 << (int)form;
        return true;
    }
    internal bool Unbinds(Item item) => Crowned && SwordAspect.Eligible(item) &&
        item.type!=ItemID.Zenith && (Sigil || Wears(RelicWeapons.Form(item)));
    internal bool StrongEcho(Affinity form) => Crowned && (Sigil || Wears(form));

    // Only UpdateAccessory can grant flight. Boots alone still grant traversal.
    internal Items.ZenithWings FlightPair;
    internal int HeadRank=11, ChestRank=11, LegRank=11, WingRank=11;
    internal bool BloodHead, BloodWing, ShowPair;
    private int setRank;
    internal int Rank => setRank>0?setRank:Math.Min(HeadRank,Math.Min(ChestRank,LegRank));
    internal void CaptureSet() {
        // EVS projects each bag or alternate column into slots 0..2 while
        // applying a set. A set-only callback need not have run UpdateEquip.
        if (Player.armor[0]?.ModItem is Items.ZenithHelm head &&
            Player.armor[1]?.ModItem is Items.ZenithPlate chest &&
            Player.armor[2]?.ModItem is Items.ZenithGreaves legs) {
            setRank=Math.Min(head.Rank,Math.Min(chest.Rank,legs.Rank));
            BloodHead=head.Crimson;
        }
    }
    internal bool Crowned => Full && Rank==Ascent.Final;
    internal GearProfile FlightStats => Ascent.At(WingRank);
    internal bool HoverInput, NativeHover;
    private int flightLogDelay;
    private float incomingFallSpeed;
    // Credit fractional progress only while the sword is actually held.
    // Combat, immunity, echo, active movement and visual clocks remain real-time.
    internal int LinkPercent => Crowned && Sigil && Player.active && !Player.dead && Player.HeldItem.type==ItemID.Zenith
        ? Tuning.Gear.ZenithRecovery : 0;
    private int linkFraction;
    internal int BonusTick { get; private set; }

    // Remaining real ticks at the current rate, accounting for the partial
    // tick already earned. Tooltips re-evaluate immediately on a weapon swap.
    internal int RealTicks(int remaining)
    {
        int rate=Full?LinkPercent:0;
        if (remaining<=0 || rate==0) return System.Math.Max(0,remaining);
        return (remaining*100-linkFraction+99+rate)/(100+rate);
    }
    internal int ShieldETA=>RealTicks(Player.GetModPlayer<SpiritBond>().ShieldTicks(Resonance.LayerTicks-Ward.Meter));
    internal int DodgeETA=>RealTicks(Player.GetModPlayer<SpiritBond>().DodgeTicks(Ward));
    public bool Hidden { get; private set; }
    internal bool HasHiddenChoice { get; private set; }
    internal void SetHidden(bool hidden,bool remember)
    {
        Hidden=hidden;
        HasHiddenChoice=remember;
    }
    public bool OffsetLens { get; private set; } = true;
    public void ToggleLens() => OffsetLens = !OffsetLens;
    public bool LinkedTurn { get; private set; } = true;
    private int? localOpacity;
    public int BodyOpacity
    {
        get {
            var cfg = ModContent.GetInstance<VortexDisplay>();
            // A saved debug override must never mask the normal slider when debug is off.
            if (cfg?.DebugMode == true && localOpacity is int value) return value;
            return System.Math.Clamp(cfg?.BodyVisibility ?? 75, 0, 100);
        }
    }
    public void SetOpacity(int percent) => localOpacity=System.Math.Clamp(percent,0,100);
    internal void ResetOpacity()=>localOpacity=null;
    public NebulaCharge Nebula;
    // A viewer preference like the turn/lens switches. Combat never reads it.
    public bool RearPoint { get; private set; } = true;
    public void SetPoint(bool rear) => RearPoint=rear;
    public void SetTurn(bool linked) => LinkedTurn = linked;
    public readonly Resonance Ward = new();
    public readonly ApparitionFocus Focus = new();
    public readonly StarCycle Whips = new();
    internal readonly ObstacleJump obstacleJump = new();
    public readonly WingVolley Volley = new();
    internal readonly CombatContact Contacts = new();
    internal int RemoteStage;
    internal bool Observer => Main.netMode == NetmodeID.MultiplayerClient && Player.whoAmI != Main.myPlayer;
    // Stamps 3 through 66 are positions on the outer star, all at tier III.
    internal int LensStage => Math.Min(Ascent.Amp(Rank),!Observer ? Nebula.Stage : RemoteStage==67?4:Math.Min(3,RemoteStage));
    internal float Stroke => Rank<7 ? 0 : Observer ? Math.Clamp((RemoteStage-3)/64f,0,1) : Nebula.Ink;
    internal int Flash, BlockSide, Glow;
    private DodgeFade dodgeFade;
    internal int Blink => dodgeFade.ActionLeft;
    internal SolarResponse Sun;
    internal bool SolarBusy => Flash>0 || Blink>0 || Player.GetModPlayer<ZenithRush>().Pose.Visible;
    internal int SolarFrame => Flash>0 ? Flash : Sun.Frame;
    internal float SolarHeat => Math.Max(CelestialRig.BlockHeat(SolarFrame),Sun.Handoff(Flash));
    private ParryDirection incoming;
    internal void BeginBlink()
    {
        Sun.Interrupt();
        Flash = 0;
        Motion.Dash = default;
        dodgeFade = DodgeFade.Start(Player.longInvince);
    }
    internal bool BlockAwake;
    public int BladeCharge { get; private set; }
    public int ParryCharge { get; private set; }
    internal void BeginParry(int side)
    {
        // Latch the blade finish for the entire response, even if the
        // owner's attack finishes while the hands are still recoiling.
        BlockAwake = Glow > 0 || Player.HeldItem.type == ItemID.Zenith && Player.itemAnimation > 0;
        Sun.Interrupt(guard:true);
        ParryCharge = BladeCharge;
        BlockSide = side;
        Flash = ZenithMotion.ParryTicks;
    }
    internal int PreviewLayers, PreviewBloom;
    private int lastBloom;
    internal float WardGrowth => Full ? Resonance.Bloom(OwnsWard ? Ward.BloomTicks : PreviewBloom) : 0;
    internal int VortexFacing {
        get {
            var pose = Player.GetModPlayer<VortexPlayer>().View;
            return pose.Visible && Flash <= 0 && Motion.Cast == 0 ? pose.Facing : Focus.Side;
        }
    }
    private int aimTimer, companionTimer, markRelayTimer;
    private CompanionMark companion;
    internal void ReceiveMark(NPC target)
    {
        if (Full && Player.active && !Player.dead) { companion.Record(Player, target); Focus.Observe(Player,target); }
    }

    // Sent only for verified companion hits. Clients track the moving NPC,
    // so a swarm needs no per-tick direction traffic.
    internal void RelayMark(int victim)
    {
        if (markRelayTimer > 0) return;
        markRelayTimer = 30;
        ZenithMod.CompanionVisual(Player.whoAmI, victim);
    }
    private Vector2 aim;
    private ulong lastAim;
    internal Vector2 AimPoint => lastAim != 0 && Main.GameUpdateCount - lastAim < 90
        ? aim : Player.Center + Vector2.UnitX * Player.direction * 200f;

    internal void RememberAim(Vector2 point)
    {
        if (!(Full || Wings) || !float.IsFinite((point - Player.Center).LengthSquared())) return;
        aim = point;
        lastAim = Main.GameUpdateCount;
    }

    public override void PostItemCheck()
    {
        if (!(Full || Wings) || Player.dead || !(Player.itemAnimation > 0 || Player.channel && Player.controlUseItem)) return;
        if (Main.netMode == NetmodeID.MultiplayerClient) {
            if (Player.whoAmI == Main.myPlayer && aimTimer <= 0) {
                ZenithMod.UpdateAim(Main.MouseWorld);
                aimTimer = 6;
            }
            return;
        }
        if (Wings && Player.HeldItem.channel && Player.channel && Player.controlUseItem)
            Volley.Weapon(Player, Player.HeldItem);
    }

    private void RelicHit(Affinity form, NPC n, bool crit, int damage, int identity=-1)
    {
        if (damage<=0 || !Player.active || Player.dead || !CombatContact.Valid(n)) return;
        if (Wears(form)) PressureContact.ClassHit(Player,n,form,identity);
        if (form!=Affinity.Empyrean || !Duskblood || !crit || Player.whoAmI!=Main.myPlayer ||
            Main.netMode==NetmodeID.Server || n.type==NPCID.TargetDummy || n.immortal || n.lifeMax<=5 ||
            Player.moonLeech || Player.HasBuff(BuffID.MoonLeech) || !float.IsFinite(Player.lifeSteal) ||
            Player.lifeSteal<1 || Main.GameUpdateCount<nextMirrorHeal) return;
        bool scroll=Wears(Affinity.Empyrean);
        int ratio=scroll?100+Tuning.Endgame.GauntletBonus:100;
        int heal=Math.Min(Math.Min(scroll?MirrorCap:4,Math.Max(1,(int)((long)damage*ratio/5000))),
            Math.Min(Player.statLifeMax2-Player.statLife,(int)Player.lifeSteal));
        if (heal<=0) return;
        nextMirrorHeal=Main.GameUpdateCount+60;
        Player.lifeSteal-=heal;
        Player.Heal(heal);
        if (Main.netMode==NetmodeID.MultiplayerClient)
            NetMessage.SendData(MessageID.PlayerLifeMana, number:Player.whoAmI);
    }

    public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (HasRelic || Duskblood) RelicHit(RelicWeapons.Form(item),target,hit.Crit,damageDone);
        if (Full && !Player.dead && damageDone > 0) Focus.Observe(Player,target);
        if (damageDone > 0 && item.type == Player.HeldItem.type) {
            SolarResponse.Hit(this,target);
            Contacts.WeaponHit(this,target);
        }
    }

    public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
    {
        if ((HasRelic || Duskblood) && proj.owner==Player.whoAmI && WeaponOrigin.Accept(proj))
            RelicHit(RelicWeapons.Form(proj),target,hit.Crit,damageDone,proj.identity);
        if (proj.ModProjectile is Projectiles.ZenithDragon soul) {
            // A real dragon hit can call the apparition. It must not feed
            // the echo clock, wing volley or the next dragon's charge.
            if (Full && Player.active && !Player.dead && damageDone>0 && proj.active &&
                proj.friendly && !proj.hostile && proj.owner==Player.whoAmI &&
                Player.whoAmI==Main.myPlayer && soul.CanDamage()!=false &&
                Player.GetModPlayer<StarRite>().Spirit==soul)
                Whips.Mark(Player,target,dragon:true);
            return;
        }
        if (Full && !Player.dead && proj.owner == Player.whoAmI && damageDone > 0 &&
            !proj.trap && proj.type != ProjectileID.ScytheWhipProj &&
            proj.ModProjectile is not Projectiles.FractalEcho && !Projectiles.MirrorSource.Projection(proj) && (proj.aiStyle != -1 || !NativeLash.Own(proj))) {
            Focus.Observe(Player,target);
            if (Player.whoAmI == Main.myPlayer && ZenithStrike.Companion(proj)) Whips.Mark(Player,target);
        }
        if (!(Full || Wings) || Player.dead || damageDone <= 0 || proj.owner != Player.whoAmI ||
            !WeaponOrigin.Accept(proj)) return;
        if (!ZenithStrike.Companion(proj)) {
            SolarResponse.Hit(this,target,proj);
            Contacts.WeaponHit(this,target,proj);
            return;
        }
        bool idle = Player.itemAnimation <= 0 && !Player.controlUseItem;
        if ((!idle && !Wings && !(Full && StarCycle.Specialist(Player.HeldItem))) || (Player.whoAmI != Main.myPlayer && !TerraBotWard.Owns(Player))) return;
        if (idle) ReceiveMark(target);
        if (Main.netMode == NetmodeID.MultiplayerClient) {
            if (companionTimer > 0) return;
            ZenithMod.ReportCompanion(proj.identity, target.whoAmI);
            companionTimer = 1;
        } else ZenithStrike.CompanionHit(Player, proj.identity, target.whoAmI, proj);
    }
    internal float Carrier;
    internal WingMotion Motion;
    internal int NextCut;
    private int sent = -1;
    private int syncTimer;
    // Human players own their ward on the client. TerraPlayerBot runs the
    // same native damage hooks for its registered AI on the world authority.
    private bool OwnsWard => (Main.netMode != NetmodeID.Server && Player.whoAmI == Main.myPlayer)
        || TerraBotWard.Owns(Player);
    private bool SendsWard => Main.netMode != NetmodeID.SinglePlayer && OwnsWard;
    private int ActiveWard => Full && !Player.dead && Player.active ? Ward.Charge : 0;
    internal int VisibleLayers => OwnsWard ? Ward.Charge : PreviewLayers;

    // SetControls precedes ResetEffects. Preserve this update's intent if a
    // later equipment hook consumes Down. Never write to the player's keys.
    public override void PreUpdate() => HoverInput = NativeHover = false;
    public override void SetControls() => HoverInput = Player.controlJump && Player.TryingToHoverDown;

    public override void ResetEffects()
    {
        relics=0; AmmoPouch=null; Duskblood=Nanotech=false;
        setRank=0;
        HeadRank=ChestRank=LegRank=WingRank=11;
        BloodHead=BloodWing=ShowPair=false;
        Helm = Plate = Boots = Full = Wings = Stride = Sigil = false;
        FlightPair = null;
        NativeHover = false;
    }

    private Item boundBlade;
    public int GoldAge { get; private set; }

    internal void ClearRelease()
    {
        if (boundBlade != null && !boundBlade.IsAir)
            SwordAspect.ForItem(boundBlade)?.Restore(boundBlade);
        boundBlade = null;
        GoldAge = 0;
    }

    private void TrackRelease()
    {
        Item selected = Player.HeldItem;
        if (!ReferenceEquals(boundBlade, selected) || !Full || !Player.active || Player.dead) ClearRelease();
        if (!Released(selected) || SwordAspect.ForItem(selected) is not { } aspect) { ClearRelease(); return; }
        boundBlade = selected;
        aspect.Equip(selected);
        GoldAge = selected.type!=ItemID.Zenith?0:GoldAge >= 76 ? 13 : GoldAge + 1;
    }

    public override void PlayerDisconnect() => ResetSession();
    public override void OnEnterWorld()
    {
        ResetSession();
        AppearanceSession.Enter(this);
    }

    private void ResetSession()
    {
        nextMirrorHeal=0;
        ClearRelease();
        ResetOffense();
        Ward.ResetSession();
        Volley.ResetSession();
        Whips.Reset(true);
        Focus.Reset();
        obstacleJump.Reset();
        Motion = default;
        companion = default;
        lastAim = 0;
        aimTimer = companionTimer = markRelayTimer = 0;
        PreviewLayers = PreviewBloom = lastBloom = syncTimer = 0;
        sent = -1;
        Carrier = 0;
        Sun=default;
        linkFraction = BonusTick = NextCut = 0;
        BladeCharge = ParryCharge = Flash = Glow = 0;
        dodgeFade=default;
        BlockAwake = HoverInput = NativeHover = false;
    }

    private void ResetOffense()
    {
        incoming=default;
        Nebula = default;
        Motion.Stardust=default;
        Contacts.Reset();
        RemoteStage = 0;
    }
    public override void PostUpdate()
    {
        Contacts.Resolve(this);
        Nebula.Update(Player, Full && Rank>=2);
        Contacts.Sync(this);
        if (!Main.dedServ)
            Motion.Stardust.Update(Player,Full);
        if (Full && Player.active && !Player.dead && !Main.dedServ && !Main.gameMenu)
            Motion.Wave.Tick(Math.Min(3,LensStage),
                Main.LocalPlayer.GetModPlayer<ZenithPlayer>().Hidden,Stroke>=1,Motion.Charging);
        obstacleJump.FinishStep(Player, Wings && WingRank>=6 && LedgeInput.Enabled);
        Volley.Tick(Player, Wings && WingRank>=3);
        Focus.Tick(Player,Full);
        Whips.Update(Player, Full && Rank>=2);
        if (boundBlade != null && (!ReferenceEquals(boundBlade, Player.HeldItem) || !Released(boundBlade))) ClearRelease();
    }

    // After equipment and buffs, immediately before native life/mana regen.
    public override void PostUpdateMiscEffects() => Nebula.ApplyRecovery(Player, Full);

    public override void PostUpdateEquips()
    {
        // Fallback for slot providers that grant UpdateAccessory without UpdateEquip.
        if (AmmoPouch!=null && !Main.dedServ && Player.whoAmI==Main.myPlayer && !TerraBotWard.Owns(Player))
            CalamityRelics.Reserve(AmmoPouch);
        if(Wings && WingRank<7 && Player.equippedWings?.ModItem is Items.ZenithWings worn && worn.Rank==WingRank && Player.wingTimeMax is 360 or 390)
            Player.wingTimeMax=FlightStats.FlightTime;
        if (Plate)
            Player.statLifeMax2 += Ascent.At(ChestRank).Life + (Full ? Player.statLifeMax2*Ascent.At(Rank).LifeRate/100 : 0);
        incomingFallSpeed = Player.velocity.Y * Player.gravDir;
        TrackRelease();
        Step(!Player.dead && Player.active);
        if (Crowned && Player.itemAnimation > 0 && (Player.HeldItem.type == ItemID.Zenith || Sigil || HasRelic))
            ZenithStrike.Attack(Player, Player.HeldItem, true);
    }
    public override void UpdateDead() { HoverInput = NativeHover = false; ResetOffense(); Whips.Reset(true); Focus.Reset(); obstacleJump.Reset(); ClearRelease(); Volley.Clear(Player); Step(false); }
    private void Step(bool alive)
    {
        Sun.Tick(alive && Full,alive && Full && SolarBusy);
        if (!alive || !Full) Nebula = default;
        int rate=alive && Full ? LinkPercent : 0;
        linkFraction=rate>0 ? linkFraction+rate : 0;
        BonusTick=linkFraction/100;
        linkFraction%=100;
        if (Full) Ward.Limit(Rank);
        Player.GetModPlayer<SpiritBond>().StepWard(Ward,Full,alive,Crowned,1+BonusTick);
        if (!Main.gameMenu && OwnsWard)
            ZenithStatus.Refresh(Player, Full && alive);
        if (alive && Full && !Main.gameMenu) {
            if (!Main.dedServ) Lighting.AddLight(Player.Center, .47f, .75f, .87f);
        }
        if (!Main.dedServ && !Main.gameMenu) {
            var viewer = Main.LocalPlayer.GetModPlayer<ZenithPlayer>();
            bool manifested = Full && !viewer.Hidden;
            Carrier = alive ? MathHelper.Clamp(Carrier + (manifested ? .1f : -.1f), 0f, 1f) : 0f;
            if (!Full || !alive) Motion.CancelCast();
            bool cast = alive && Full && Rank>=2 && (NebulaCharge.UsingSpell(Player) ||
                Player.itemAnimation>0 && !Player.CCed && !Player.noItems && CombatAffinity.HealingCast(Player.HeldItem));
            if (alive && (Full || Wings || Player.wings > 0))
                Motion.Update(Player.direction, Player.velocity.X, Player.velocity.Y * Player.gravDir,
                    Player.velocity.Y != 0 || Player.wingTime > 0 && Player.controlJump, cast, Player.width,
                    Full && viewer.LinkedTurn ? VortexFacing : 0);
            else Motion = default;

            bool shown = manifested && alive && !Player.invis && Flash == 0 && Blink == 0 &&
                VortexDisplay.CurrentDetail==EffectDetail.Full && OpacityLink.Back.Effects>0;
            bool attacking = shown && !Player.CCed && !Player.noItems &&
                (Player.itemAnimation > 0 || Player.channel && Player.controlUseItem) &&
                ZenithStrike.Classify(Player.HeldItem) != EchoSource.None;
            Vector2 aim = new(Player.direction, 0);
            if (attacking) {
                if (TerraBotWard.Autonomous(Player)) aim=TerraBotWard.PoseAim(Player)-Player.MountedCenter;
                else if (TerraBotWard.HasPointer(Player)) aim = Main.MouseWorld - Player.MountedCenter;
                else if (Player.HeldItem.useStyle == ItemUseStyleID.Shoot)
                    aim = Player.itemRotation.ToRotationVector2() * Player.direction;
            }
            Vector2? summonAim = companion.Advance(Player, shown && !Player.CCed && !Player.noItems && !attacking);
            Motion.Dash.Step(shown, attacking, aim,
                new Vector2(Motion.Follow.X, Motion.Follow.Y * Player.gravDir), Player.direction, summonAim);
        }
        if (!alive) NextCut = 0;
        // One clock per apparition, never one per draw or incoming echo.
        // A returning flurry reverses the fade from its current step.
        BladeCharge = ZenithMotion.AdvanceBlade(BladeCharge, Glow > 0);
        if (Flash > 0) {
            ParryCharge = ZenithMotion.AdvanceBlade(ParryCharge, BlockAwake);
            Flash--;
        }
        if (dodgeFade.Active) dodgeFade=dodgeFade.Next();
        if (Glow > 0) Glow--;
        if (aimTimer > 0) aimTimer--;
        if (companionTimer > 0) companionTimer--;
        if (markRelayTimer > 0) markRelayTimer--;
        if (!Full || !alive) { companion = default; markRelayTimer = 0; incoming=default; }
        if (!Full || !alive) { dodgeFade=default; BladeCharge = ParryCharge = Flash = Glow = Motion.Departure = 0; PreviewLayers = PreviewBloom = 0; }
        if (!alive || !(Full || Wings)) lastAim = 0;
        // Peers run the short visual countdown locally. Never infer a real
        // charge from it. Resync on progress jumps and once per 15 ticks.
        if(!OwnsWard && PreviewBloom>1)PreviewBloom--;
        if(SendsWard) {
            int left=Full && alive ? Ward.BloomTicks : 0;
            if(sent!=ActiveWard || (lastBloom>0)!=(left>0) ||
               (left>0 && System.Math.Abs(lastBloom-left)>2) ||
               (Full && ++syncTimer >= (left>0?15:180)))SendState(0);
            lastBloom=left;
        }
    }

    public override void TransformDrawData(ref Terraria.DataStructures.PlayerDrawSet drawInfo)
    {
        if (drawInfo.DrawDataCache == null) return;
        using var scope=new Ascent.Scope(Player);
        if (Main.dedServ || !ReferenceEquals(drawInfo.drawPlayer,Player)) return;
        int shown=CelestialArt.VisibleArmor(drawInfo.DrawDataCache);
        if (!Full || drawInfo.headOnlyRender || Main.gameMenu) {
            if(shown!=0) CelestialArt.Dress(ref drawInfo,shown);
            return;
        }
        if (Player.invis || !Player.active || Player.dead) return;
        if (!Main.dedServ && ReferenceEquals(drawInfo.drawPlayer, Player)) {
            var rush=Player.GetModPlayer<ZenithRush>();
            var settings=ModContent.GetInstance<VortexDisplay>();
            if (settings.Detail!=EffectDetail.Full) {
                rush.Prints.Clear();
                // Retain the equipped sprites, visor, dye and resting palette.
                // A rift never fades the player when its replacement is hidden.
                if (settings.DefaultForm!=ArmorForm.Zenith)
                    CelestialArt.WearTheme(drawInfo.DrawDataCache,settings.DefaultForm);
                CelestialArt.Dress(ref drawInfo,shown);
                return;
            }
            if(rush.Pose.Lean>0)CelestialArt.Launch(drawInfo.DrawDataCache,rush.Pose,Player);
            else if (Motion.Aerial.Active)
                CelestialArt.Flight(drawInfo.DrawDataCache, Motion.Aerial, Motion.Aerial.RestArms(Player));
            var phase=Player.GetModPlayer<VortexPlayer>();
            float heat=System.Math.Max(rush.Pose.Flame,SolarHeat);
            if (heat>0) {
                CelestialArt.SolarWear(drawInfo.DrawDataCache,heat);
                // The solar texture owns the hue, phase still owns opacity.
                if (phase.Blend>0) CelestialArt.VortexWear(drawInfo.DrawDataCache,Player,phase.Blend,
                    phase.ArmorBegin,phase.ArmorEnd);
            }
            else {
                int starlight=Motion.Stardust.Level;
                float red=Player.GetModPlayer<EmpyreanPlayer>().View.Wear*(1-rush.Pose.Fusion);
                if(red>0)CelestialArt.RogueWear(drawInfo.DrawDataCache,red);
                else if(starlight>0)CelestialArt.StarWear(drawInfo.DrawDataCache,starlight);
                // Preserve phase opacity even if the suit already uses
                // the Stardust palette. EVS still owns its configured alpha.
                if (phase.Blend>0) CelestialArt.VortexWear(drawInfo.DrawDataCache,Player,phase.Blend,
                    phase.ArmorBegin,phase.ArmorEnd);
                else if(starlight==0)CelestialArt.WearColors(drawInfo.DrawDataCache, Motion.Wave);
                var form=ArmorTheme.Passive(ModContent.GetInstance<VortexDisplay>().DefaultForm,
                    Motion,SolarHeat,rush.Pose,red,phase.Blend);
                if(form!=ArmorForm.Zenith) CelestialArt.WearTheme(drawInfo.DrawDataCache,form);
            }
            CelestialArt.Dress(ref drawInfo,shown);
            CelestialArt.RushWear(ref drawInfo,this,phase,rush);
        }
        if (!Main.dedServ && drawInfo.shadow == 0f && ReferenceEquals(drawInfo.drawPlayer, Player) &&
            Player.HeldItem.type == ItemID.Zenith && ReferenceEquals(boundBlade, Player.HeldItem) && Released(Player.HeldItem))
            CelestialArt.GildHeld(drawInfo.DrawDataCache, GoldAge,Player);
        if (!dodgeFade.Active || OpacityLink.Effects<=0) return;
        // Run after the player layers have finished. Only the small focus
        // flash is added after the fade. Shadow passes do not clone it.
        CelestialArt.DodgePhase(drawInfo.DrawDataCache, dodgeFade, Player.direction, drawInfo.shadow != 0f);
        if (dodgeFade.FocusLeft==0 || Main.dedServ || drawInfo.shadow != 0f || CelestialArt.Rig == null) return;
        CelestialArt.Rig.Blink(dodgeFade.FocusLeft, (int)Player.gravDir);
        CelestialArt.EmitPlayer(drawInfo.Position + Player.Size * .5f - Main.screenPosition, drawInfo.DrawDataCache,(int)Player.gravDir,opacity:OpacityLink.Effects);
    }

    public override void ModifyDrawInfo(ref Terraria.DataStructures.PlayerDrawSet drawInfo)
    {
        if(Full) {
            var phase=Player.GetModPlayer<VortexPlayer>();
            phase.Sight=default;
            phase.ArmorBegin=0;
            phase.ArmorEnd=int.MaxValue;
        }
        if(Full&&!Main.gameMenu&&!drawInfo.headOnlyRender&&!Player.dead&&!Player.invis&&
            ReferenceEquals(drawInfo.drawPlayer,Player) && VortexDisplay.CurrentDetail==EffectDetail.Full){
            if(Player.GetModPlayer<ZenithRush>().Pose.Lean>0)SolarStride.Prepare(ref drawInfo);
            else if(Motion.Aerial.Active)FlightArmor.Prepare(ref drawInfo,Motion.Aerial);
        }
        // The native jump torso uses column 1 and puts the raised sleeve
        // over the pauldron. After release keep the plate outside the sleeve.
        // Leave the hand pose, live attacks and other visible armor alone.
        if (drawInfo.compTorsoFrame.X == 40 && drawInfo.usesCompositeTorso &&
            Player.body == ModContent.GetInstance<Items.ZenithPlate>().Item.bodySlot &&
            Player.itemAnimation == 0 && !Player.channel && Player.heldProj < 0)
            drawInfo.compShoulderOverFrontArm = true;

        // Lift a small fraction of the local armor's highlights in very dark scenes.
        // Keep alpha, dyes, invisibility and other equipment alone.
        if (!Full || Player.invis || drawInfo.shadow != 0 || Player.stealth < .99f) return;
        static Color Lift(Color c) => new Color(
            (byte)System.Math.Max(c.R, c.A * 28 / 100), (byte)System.Math.Max(c.G, c.A * 31 / 100),
            (byte)System.Math.Max(c.B, c.A * 41 / 100), c.A);
        if (Player.head == EquipLoader.GetEquipSlot(Mod, nameof(Items.ZenithHelm), EquipType.Head) && drawInfo.cHead == 0)
            drawInfo.colorArmorHead = Lift(drawInfo.colorArmorHead);
        if (Player.body == EquipLoader.GetEquipSlot(Mod, nameof(Items.ZenithPlate), EquipType.Body) && drawInfo.cBody == 0)
            drawInfo.colorArmorBody = Lift(drawInfo.colorArmorBody);
        if (Player.legs == EquipLoader.GetEquipSlot(Mod, nameof(Items.ZenithGreaves), EquipType.Legs) && drawInfo.cLegs == 0)
            drawInfo.colorArmorLegs = Lift(drawInfo.colorArmorLegs);
    }

    // Resolve once per NPC hit. Children never inherit an amplified damage
    // field, and the First Fractal echo retains its own independent budget.
    public override void ModifyHitNPCWithProj(Projectile proj, NPC target, ref NPC.HitModifiers modifiers)
    {
        if (Full && ZenithLens.MagicHit(Player, proj)) {
            modifiers.SourceDamage *= Nebula.Damage;
            // A channelled beam snapshots its crit before the seal closes. Roll the
            // extra points only in the remaining probability space, once per hit.
            int remaining = 100 - Math.Clamp(proj.CritChance,0,100);
            if (Nebula.Stage == 4 && remaining > 0 && Tuning.Gear.PrismCrit > 0 &&
                Main.rand.Next(remaining) < Tuning.Gear.PrismCrit) modifiers.SetCrit();
        }
    }

    public override void ModifyHitNPCWithItem(Item item, NPC target, ref NPC.HitModifiers modifiers)
    {
        if (Full && Player.active && !Player.dead && NebulaCharge.IsSpell(item)) {
            modifiers.SourceDamage *= Nebula.Damage;
            if (Nebula.Stage == 4 && Tuning.Gear.PrismCrit > 0) {
                int remaining = 100 - Math.Clamp(Player.GetWeaponCrit(item),0,100);
                if (remaining>0 && Main.rand.Next(remaining)<Tuning.Gear.PrismCrit) modifiers.SetCrit();
            }
        }
    }

    // The held instance and only its own tooltip can see the bonuses.
    internal bool Released(Item item) => Crowned && !Player.dead && Player.active &&
        (item.type==ItemID.Zenith || Unbinds(item)) && SwordAspect.Selected(Player,item);
    // Apply after the set's damage calibration. Do not recalculate the Earth
    // target with the faster swing or feed the multiplier back into it.
    internal const int SwordBonus=10;
    private float SwordLink => Sigil ? 1f+SwordBonus/100f : 1f;
    internal float WeaponFactor(Item item) => item.type==ItemID.Zenith
        ? ZenithRelease.Boost*SwordLink : 1f+Tuning.Gear.SigilBoost/100f;

    public override float UseSpeedMultiplier(Item item) => Released(item) ? WeaponFactor(item) : 1f;

    public override void ModifyWeaponDamage(Item item, ref StatModifier damage)
    {
        if ((Duskblood || Nanotech) && RelicWeapons.Form(item)==Affinity.Empyrean) {
            float strength=Wears(Affinity.Empyrean) ? 1f+Items.ZenithRelic.Extra : 1f;
            damage += Nanotech ? .15f*(strength-RelicWeapons.ThrowingShare(item)) : .12f*strength;
        }
        if (Released(item)) damage *= item.type==ItemID.Zenith ? ZenithRelease.DamageFactor*SwordLink : WeaponFactor(item);
    }

    public override void ModifyWeaponCrit(Item item, ref float crit)
    {
        if (Released(item) && crit>0) crit *= WeaponFactor(item);
    }

    public override void ModifyWeaponKnockback(Item item, ref StatModifier knockback)
    {
        if(Sigil && Player.kbGlove && item.CountsAsClass(DamageClass.Melee))
            knockback *= 1f+Tuning.Gear.GauntletBonus/200f;
        if (Released(item)) knockback *= WeaponFactor(item);
    }

    public override void ModifyShootStats(Item item, ref Vector2 position, ref Vector2 velocity,
        ref int type, ref int damage, ref float knockback)
    {
        // Scale the input stat only. Terraria reconstructs the Zenith swing
        // from cursor and target positions after this hook.
        if (Nanotech && !Empyrean.Native(item) && RelicWeapons.Form(item)==Affinity.Empyrean)
            velocity *= 1f+.15f*(1f+Items.ZenithRelic.Extra);
        if (Released(item) && (item.type!=ItemID.Zenith || type==item.shoot)) velocity *= WeaponFactor(item);
    }

    public override void ModifyItemScale(Item item, ref float scale)
    {
        if(Sigil && Player.meleeScaleGlove && item.CountsAsClass(DamageClass.Melee))
            scale *= 1f+Tuning.Gear.GauntletBonus/1100f;
        if (Released(item)) scale *= WeaponFactor(item);
        if (Full && CombatAffinity.Weapon(item) == Affinity.Solar)
            scale *= 1f + Tuning.Gear.MeleeSize/100f;
    }
    public override void ModifyManaCost(Item item, ref float reduce, ref float mult)
    {
        if (Full && item.mana > 0 && NebulaCharge.IsSpell(item)) mult *= (100-Tuning.Gear.ManaSave)/100f;
    }
    public override void PostUpdateRunSpeeds()
    {
        if (Player.mount.Active) return;
        if (Wings && ZenithFlight.Hover(Player)) {
            // Native Celestial Starboard (wing 45) already applies this multiplier.
            if (Player.wingsLogic != 45 && Player.timeSinceLastDashStarted >= 60) Player.runSlowdown *= 6f;
            return;
        }
        if (FlightPair?.FlightEnabled == true && !HoverInput) ZenithFlight.FastFall(Player, incomingFallSpeed);
        if (Wings || Stride) Player.runAcceleration *= 1f + (Wings && ZenithFlight.Boosted(Player) ? FlightStats.WingAcceleration/100f : 0f) + (Stride ? Ascent.At(LegRank).Acceleration/100f : 0f);
    }
    public override void PreUpdateMovement()
    {
        if (Wings && !DuelMember.Watching(Player)) ZenithFlight.Level(Player);
        if (Main.dedServ || Main.gameMenu) return;
        Motion.Aerial.Step(Player, Wings && WingRank>=4, Motion.FeatherTicks);
        if (flightLogDelay > 0) flightLogDelay--;
        if (flightLogDelay == 0 && Player.whoAmI == Main.myPlayer && (Wings || Full)
            && (HoverInput || Player.TryingToHoverDown && Player.controlJump)
            && ModContent.GetInstance<VortexDisplay>()?.DebugMode == true) {
            flightLogDelay = 60;
            Mod.Logger.Info($"[PZ Flight] wing={Player.equippedWings?.type} slot={Player.equippedWings?.wingSlot}/{Player.wingsLogic} " +
                $"grant={FlightPair?.FlightEnabled == true} requested={HoverInput} down={Player.TryingToHoverDown} jump={Player.controlJump} " +
                $"time={Player.wingTime:F1} native={NativeHover} ride={Motion.Aerial.RideTicks} vy={Player.velocity.Y:F4} " +
                $"mount={Player.mount.Active} wet={Player.wet} merman={Player.merman} gills={Player.gills} grapple={Player.grapCount} pulley={Player.pulley} cc={Player.CCed}");
        }
    }

    public override bool ConsumableDodge(Player.HurtInfo info)
    {
        if (!Full || Player.dead || !Player.active || info.PvP || info.Cancelled || !info.Dodgeable ||
            info.Damage <= 0 || !OwnsWard) return false;
        if (Player.GetModPlayer<ZenithRush>().ScarfDodge()) return true;
        if (!Ward.Dodge()) return false;
        // Use the Hallowed duration without taking a vanilla Holy Protection
        // buff or shortening immunity already held in any boss channel.
        int ticks = DodgeFade.Protection(Player.longInvince);
        Player.immune = true;
        Player.immuneTime = System.Math.Max(ticks, Player.immuneTime);
        for (int i = 0; i < Player.hurtCooldowns.Length; i++)
            Player.hurtCooldowns[i] = System.Math.Max(ticks, Player.hurtCooldowns[i]);
        BeginBlink();
        ZenithAudio.Play(Player, ZenithCue.Dodge);
        if (SendsWard) SendState(2);
        return true;
    }

    public override bool CanConsumeAmmo(Item weapon, Item ammo) => !Boots || Main.rand.Next(100) >= Ascent.At(LegRank).AmmoSave;

    public override void ModifyHitByNPC(NPC npc, ref Player.HurtModifiers modifiers)
    {
        if (Full && !npc.friendly && !modifiers.PvP) {
            incoming.Prepare(Player, npc);
            modifiers.FinalDamage *= Ward.Multiplier;
        }
    }
    public override void OnHitByNPC(NPC npc, Player.HurtInfo hurtInfo)
    {
        if (!npc.friendly) Commit(hurtInfo, npc);
    }
    public override void ModifyHitByProjectile(Projectile proj, ref Player.HurtModifiers modifiers)
    {
        if (Full && proj.hostile && !modifiers.PvP) {
            incoming.Prepare(Player, proj);
            modifiers.FinalDamage *= Ward.Multiplier;
        }
    }
    public override void OnHitByProjectile(Projectile proj, Player.HurtInfo hurtInfo)
    {
        if (proj.hostile) Commit(hurtInfo, proj);
    }

    private void Commit(Player.HurtInfo info, Entity attacker)
    {
        if (!Full || info.PvP || info.Cancelled || info.Damage <= 0 || !Ward.Block()) return;
        if(attacker is Projectile stopped && !Main.dedServ && Player.whoAmI==Main.myPlayer &&
           stopped.TryGetGlobalProjectile<SolarAfterglow>(out var glow))glow.Deflect(stopped);
        BeginParry(incoming.Confirm(Player, attacker, info.HitDirection));
        ZenithAudio.Play(Player, ZenithCue.Guard);
        if (SendsWard) SendState(BlockSide);
    }
    private void SendState(int side)
    {
        sent = ActiveWard;
        syncTimer = 0;
        lastBloom=Full && !Player.dead && Player.active ? Ward.BloomTicks : 0;
        ZenithMod.Visual(Player.whoAmI, sent, side, remaining:lastBloom);
    }
    public override void SyncPlayer(int toWho, int fromWho, bool newPlayer)
    {
        if (Main.netMode == NetmodeID.Server) {
            ZenithMod.Visual(Player.whoAmI, OwnsWard ? ActiveWard : PreviewLayers, 0, toWho,
                remaining:OwnsWard ? (Full ? Ward.BloomTicks : 0) : PreviewBloom);
            Contacts.Sync(this,toWho);
            if (Volley.Charge > 0 || Volley.Flight.Active) Volley.Sync(Player, toWho);
        }
    }

    public void Toggle()
    {
        SetHidden(!Hidden,true);
        if (!Main.dedServ && Player.whoAmI==Main.myPlayer)
            ModContent.GetInstance<VortexDisplay>().HideApparition=Hidden;
        string key=VortexDisplay.CurrentDetail!=EffectDetail.Full ? "EffectsHidden" : OpacityLink.Back.Effects<=0 ? "EffectsOTC" : Hidden ? "Hide" : "Show";
        Main.NewText(Terraria.Localization.Language.GetTextValue("Mods.ProjectZenith."+key), new Color(135, 244, 231));
    }
    public override void ProcessTriggers(TriggersSet triggersSet)
    {
        if (ZenithMod.ToggleKey?.JustPressed == true) Toggle();
        if (!Full || Player.dead || Player.whoAmI!=Main.myPlayer || Main.drawingPlayerChat ||
            Main.editSign || Main.editChest || Main.blockInput || !Empyrean.Weapon(Player.HeldItem)) return;
        var rogue=Player.GetModPlayer<EmpyreanPlayer>();
        if (ZenithMod.RogueToggle?.JustPressed==true) rogue.Control(true);
        else if (ZenithMod.RogueNext?.JustPressed==true) rogue.Control(false);
    }
    public override void SaveData(TagCompound tag)
    {
        if (!RearPoint) tag["pointTwoHanded"] = true;
        if (!LinkedTurn) tag["bodyOnlyTurnPZ"] = true;
        if (localOpacity is int opacity) tag["spiritOpacityPZ"] = opacity;
        if (HasHiddenChoice) tag["hidePZ"] = Hidden;
        if (!OffsetLens) tag["centeredLensPZ"] = true;
    }

    public override void LoadData(TagCompound tag)
    {
        // 0.5.3 wrote a flag for B only. Old A/default saves migrate to B.
        RearPoint = !tag.GetBool("pointTwoHanded");
        LinkedTurn = !tag.GetBool("bodyOnlyTurnPZ");
        if(tag.ContainsKey("spiritOpacityPZ"))SetOpacity(tag.GetInt("spiritOpacityPZ")); else ResetOpacity();
        SetHidden(tag.GetBool("hidePZ"),tag.ContainsKey("hidePZ"));
        OffsetLens = !tag.GetBool("centeredLensPZ");
    }
}
