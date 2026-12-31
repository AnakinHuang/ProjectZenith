using System;
using System.IO;
using System.Collections.Generic;
using System.ComponentModel;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;
using ProjectZenith.Projectiles;

namespace ProjectZenith.Common;

public enum AscensionPlayback { First, Every, Off }
internal enum EffectDetail { Full, Reduced, Off }

[BackgroundColor(27, 52, 70, 216)]
public sealed class VortexDisplay : ModConfig
{
    public override ConfigScope Mode => ConfigScope.ClientSide;

    internal const VisorStyle DefaultHelmetVisor = VisorStyle.SpireGold;
    internal const int DefaultArmorLightOpacity=75;

    [Header("General")]
    [DefaultValue(true), BackgroundColor(43, 80, 94, 224)]
    public bool ShowWelcomeMessage = true;

    [DefaultValue(true), BackgroundColor(43, 80, 94, 224)]
    public bool TrialRemarks = true;

    [Header("Sound")]
    [DefaultValue(50), Range(0,100), Increment(1)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(43, 80, 94, 224), SliderColor(131,229,229)]
    public int AbilityVolume = 50;

    [DefaultValue(true), BackgroundColor(43, 80, 94, 224)]
    public bool LockSounds = true;

    [Header("Appearance")]
    [DefaultValue(false), BackgroundColor(38, 78, 82, 224)]
    public bool ReduceEffects;

    [DefaultValue(false), BackgroundColor(38, 78, 82, 224)]
    public bool DisableEffects;

    [DefaultValue(false), BackgroundColor(38, 78, 82, 224)]
    public bool FollowOTC;

    [DefaultValue(ArmorForm.Zenith), BackgroundColor(43, 80, 94, 224)]
    public ArmorForm DefaultForm=ArmorForm.Zenith;

    [DefaultValue(false), BackgroundColor(43,80,94,224)]
    public bool FullscreenAscension=false;

    [DefaultValue(AscensionPlayback.Every), BackgroundColor(43,80,94,224)]
    public AscensionPlayback StageAnimation=AscensionPlayback.Every;

    [DefaultValue(DefaultHelmetVisor), BackgroundColor(43, 80, 94, 224)]
    public VisorStyle HelmetVisor=DefaultHelmetVisor;

    [DefaultValue(false), BackgroundColor(43, 80, 94, 224)]
    public bool HideApparition;

    [DefaultValue(75), Range(0,100), Increment(1)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(43, 80, 94, 224), SliderColor(131,229,229)]
    public int BodyVisibility=75;

    [DefaultValue(DefaultArmorLightOpacity), Range(0,100), Increment(1)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(43, 80, 94, 224), SliderColor(131,229,229)]
    public int ArmorLightOpacity=DefaultArmorLightOpacity;

    [Header("StatusDisplay")]
    [DefaultValue(true), BackgroundColor(43, 80, 94, 224)]
    public bool ShowEquipmentRarity = true;

    [DefaultValue(true), BackgroundColor(43, 80, 94, 224)]
    public bool RarityShimmer = true;

    [DefaultValue(false), BackgroundColor(43, 80, 94, 224)]
    public bool ExpandedTips;

    [DefaultValue(true), BackgroundColor(43, 80, 94, 224)]
    public bool ShowRogueLock = true;

    [DefaultValue(true), BackgroundColor(43, 80, 94, 224)]
    public bool HaloReticle = true;

    [DefaultValue(true), BackgroundColor(43, 80, 94, 224)]
    public bool ShowPressure = true;

    [DefaultValue(true), BackgroundColor(43, 80, 94, 224)]
    public bool PressureInRow = true;

    [Header("Phase")]
    [DefaultValue(50), Range(0,100), Increment(5)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(38, 78, 82, 224), SliderColor(97, 227, 192)]
    public int PlayerVisibility=50;

    [DefaultValue(50), Range(0,100), Increment(5)]
    [CustomModConfigItem(typeof(UI.ZenithNumber)), BackgroundColor(38, 78, 82, 224), SliderColor(97, 227, 192)]
    public int SpiritVisibility=50;

    [DefaultValue(false), BackgroundColor(38, 78, 82, 224)]
    public bool FollowEVS;

    [DefaultValue(false), BackgroundColor(38, 78, 82, 224)]
    public bool FollowOTCPhase;

    [DefaultValue(true), BackgroundColor(38, 78, 82, 224)]
    public bool SightLine=true;

    [Header("Wings")]
    [DefaultValue(true), BackgroundColor(43, 80, 94, 224)]
    public bool AutoVault = true;

    [Header("Diagnostics")]
    [DefaultValue(false), BackgroundColor(43, 80, 94, 224)]
    public bool DebugMode;

    // Read the local viewer's live settings. No character data or packets.
    // Do not uncheck ReduceEffects when temporarily switching everything off.
    internal EffectDetail Detail => DisableEffects ? EffectDetail.Off :
        ReduceEffects ? EffectDetail.Reduced : EffectDetail.Full;
    internal static EffectDetail CurrentDetail =>
        ModContent.GetInstance<VortexDisplay>()?.Detail ?? EffectDetail.Full;

    public override void OnChanged()
    {
        if (!Enum.IsDefined(DefaultForm)) DefaultForm=ArmorForm.Zenith;
        if (!Enum.IsDefined(StageAnimation)) StageAnimation=AscensionPlayback.Every;
        if (!Enum.IsDefined(HelmetVisor)) HelmetVisor=DefaultHelmetVisor;
        AbilityVolume = Math.Clamp(AbilityVolume, 0, 100);
        BodyVisibility = Math.Clamp(BodyVisibility, 0, 100);
        ArmorLightOpacity = Math.Clamp(ArmorLightOpacity, 0, 100);
        PlayerVisibility = Math.Clamp(PlayerVisibility, 0, 100);
        SpiritVisibility = Math.Clamp(SpiritVisibility, 0, 100);
        AppearanceSession.Apply(this);
    }

    internal float PlayerInk(Player player)
    {
        int value = PlayerVisibility;
        if ((FollowEVS || FollowOTCPhase) && player.whoAmI == Main.myPlayer && !Main.dedServ)
            value = OpacityLink.Phase(value, FollowEVS, FollowOTCPhase);
        return Math.Clamp(value,0,200)*.01f;
    }
}

public sealed class VortexPlayer : ModPlayer
{
    public const int Transition = 18;
    public readonly MirrorLedger Shots = new();
    public readonly MirrorGesture Hands = new();
    internal int ArmorBegin,ArmorEnd=int.MaxValue;
    internal VisorTrace Sight;
    private bool requested;
    private int fade;
    private ulong lastRemote;
    private bool accepted;
    public TacticalFade Optic;
    public bool Active { get; private set; }
    public float Blend => MirrorLedger.Ease(fade / (float)Transition);
    public MirrorPose View => Hands.At(Main.GameUpdateCount, Blend);
    public bool Authority => Main.netMode == NetmodeID.SinglePlayer ||
        (Main.netMode == NetmodeID.MultiplayerClient && Player.whoAmI == Main.myPlayer) ||
        (Main.netMode == NetmodeID.Server && TerraBotWard.Owns(Player));
    private int Rank => Player.GetModPlayer<ZenithPlayer>().Rank;
    private bool Equipped => Player.active && !Player.dead && Rank>=3 && Player.GetModPlayer<ZenithPlayer>().Full;
    private int remaining,recovery;
    private void Switch(bool on) {
        if(on==Active) return;
        Active=on;
        remaining=on?Ascent.Veil(Rank):0;
        if(!on) recovery=Rank switch {4=>600,5=>480,6=>360,_=>0};
    }
    internal static bool Ranged(Item item) => ZenithStrike.Classify(item) == EchoSource.Ranged;

    public override void ArmorSetBonusActivated()
    {
        // tML applies the reversed set trigger before this callback.
        if (Player.whoAmI == Main.myPlayer && !Main.gameMenu && !Player.dead && !Player.CCed && !Player.noItems)
            requested = true;
    }

    internal void Advance(bool equipped, bool toggle)
    {
        if(recovery>0) recovery--;
        if (!equipped) {
            Sight = default;
            fade = 0;
            Switch(false);
            Hands.Reset();
            Shots.Clear();
            Optic=default;
            liftedGun=0;
            released.Clear();
            return;
        }
        Optic.Step(Ranged(Player.HeldItem));
        if(Active && Rank<7)remaining=Math.Min(remaining,Ascent.Veil(Rank));
        if(Active && Rank<7 && (Rank<4 || --remaining<=0)) {
            Switch(false);
            ZenithAudio.Play(Player,ZenithCue.PhaseOut);
        }
        if (toggle && Rank>=4 && (Active || recovery==0)) {
            Switch(!Active);
            ZenithAudio.Play(Player, Active ? ZenithCue.PhaseIn : ZenithCue.PhaseOut);
        }
        fade = Math.Clamp(fade + (Active ? 1 : -1),0,Transition);
    }

    public override void PostUpdateEquips()
    {
        bool before = Active;
        bool full = Equipped;
        Advance(full,requested);
        requested = false;
        if (before != Active && (Main.netMode == NetmodeID.Server || Player.whoAmI == Main.myPlayer))
            SendPhase();
        if (!Active) return;
        Player.GetDamage(DamageClass.Ranged) += Tuning.Gear.PhasePower/100f;
        Player.GetCritChance(DamageClass.Ranged) += Tuning.Gear.PhaseCrit;
        Player.aggro -= Tuning.Gear.PhaseAggro;
    }

    public override void ModifyShootStats(Item item, ref Vector2 position, ref Vector2 velocity, ref int type,
        ref int damage, ref float knockback)
    {
        if (Active && Equipped && Ranged(item)) velocity *= 1f+Tuning.Gear.PhaseVelocity/100f;
    }

    private void Clear()
    {
        requested = accepted = false;
        lastRemote = 0;
        Advance(false,false);
    }
    public override void OnEnterWorld() => Clear();
    public override void PlayerDisconnect() => Clear();
    public override void UpdateDead() => Clear();
    public override void SyncPlayer(int toWho,int fromWho,bool newPlayer)
    {
        if (Main.netMode == NetmodeID.Server) SendPhase(toWho);
    }

    private void SendPhase(int to = -1)
    {
        if (Main.netMode == NetmodeID.SinglePlayer) return;
        var m = Mod.GetPacket();
        m.Write((byte)8);
        m.Write((byte)Player.whoAmI);
        m.Write(Active);
        m.Send(to);
    }
    private void SendPose(int item, Arsenal style, Vector2 dir, int except = -1)
    {
        if (Main.netMode == NetmodeID.SinglePlayer) return;
        var m = Mod.GetPacket();
        m.Write((byte)9);
        m.Write((byte)Player.whoAmI);
        m.Write(item);
        m.Write((byte)style);
        m.Write(dir.ToRotation());
        m.Send(-1,except);
    }

    // 8 changes only the sender's equipped state. 9 carries no damage,
    // ammo, projectile type, spawn position or resource information.
    internal static void Receive(BinaryReader reader,int sender,bool pose)
    {
        int slot = reader.ReadByte();
        bool server = Main.netMode == NetmodeID.Server;
        if ((uint)slot >= Main.maxPlayers || Main.netMode == NetmodeID.SinglePlayer ||
            (server ? sender != slot : sender < Main.maxPlayers)) return;
        Player p = Main.player[slot];
        if (!p.active) return;
        var state = p.GetModPlayer<VortexPlayer>();
        if (!pose) {
            int request = reader.ReadByte();
            if (request>1) return;
            bool next = request == 1 && (!server || state.Equipped && state.Rank>=4 && state.recovery==0);
            if (state.Active != next || server && request == 1 && !next) {
                state.Switch(next);
                if (server) state.SendPhase();
            }
            return;
        }
        int gun = reader.ReadInt32();
        int form = reader.ReadByte();
        float angle = reader.ReadSingle();
        if (!float.IsFinite(angle) || form > (int)Arsenal.Pulse || gun <= 0 || gun >= ItemLoader.ItemCount ||
            !state.Equipped || p.HeldItem.type != gun || !Ranged(p.HeldItem) ||
            state.accepted && Main.GameUpdateCount - state.lastRemote < MirrorLedger.Delay) return;
        state.accepted = true;
        state.lastRemote = Main.GameUpdateCount;
        Vector2 direction = angle.ToRotationVector2();
        state.Hands.Lift(Main.GameUpdateCount,gun,(Arsenal)form,direction);
        if (server) state.SendPose(gun,(Arsenal)form,direction,slot);
    }

    private readonly List<MirrorRound> released=new();
    private ulong liftedAt;
    private int liftedGun;

    internal void Collect(Projectile shot, Item weapon, Arsenal kind, Vector2 travel, bool contact=false)
    {
        if (!Authority || !Equipped || Player.CCed || Player.noItems || !Ranged(weapon) ||
            weapon.type != Player.HeldItem.type || !float.IsFinite(travel.LengthSquared()) || shot.damage < 1) return;
        ulong now = Main.GameUpdateCount;
        Vector2 aim = travel;
        Vector2? target = null;
        if (TerraBotWard.HasPointer(Player) && !Main.dedServ && !Main.gameMenu) {
            Vector2 mouse = Main.MouseWorld-Player.MountedCenter;
            if (mouse.LengthSquared()>4 && (travel.LengthSquared()<.01f ||
                Vector2.Dot(Vector2.Normalize(mouse),Vector2.Normalize(travel))>.55f)) {
                aim = mouse;
                target = Player.MountedCenter + mouse;
            }
        }
        aim = aim.SafeNormalize(new Vector2(Player.direction,0));
        int crit = shot.CritChance;
        if (crit == 0 && weapon.crit >= 0) crit = Player.GetWeaponCrit(weapon);
        var seed=MirrorSource.Snapshot(shot,Player,contact);
        if(!Shots.Capture(now,weapon.type,kind,aim,travel,shot.damage,crit,shot.knockBack,
            Active,seed,target))return;
        // Throttle pose traffic only. Every pellet keeps its own launch time.
        if(liftedGun!=weapon.type || now-liftedAt>=MirrorLedger.Delay) {
            liftedGun=weapon.type;
            liftedAt=now;
            Hands.Lift(now,weapon.type,kind,aim);
            SendPose(weapon.type,kind,aim);
        }
    }

    public override void PostUpdate()
    {
        if (!Equipped) { Shots.Clear(); Hands.Reset(); liftedGun=0; return; }
        if (!Authority)return;
        while(Shots.Take(Main.GameUpdateCount,released)>0) Release(Main.GameUpdateCount);
    }

    private void Release(ulong now)
    {
        var first=released[0];
        Hands.Fire(now,first);
        Vector2 origin=VortexArt.Muzzle(Player,View);
        Vector2 home=Player.MountedCenter;
        bool Clear(Vector2 to)=>Collision.CanHitLine(home,1,1,to,1,1) &&
            !Collision.SolidCollision(to-new Vector2(3),6,6);
        if(!Clear(origin))origin=home;
        Vector2 axis=VortexArt.Converge(origin,first.Target,first.Direction);
        float turn=axis.ToRotation()-first.Direction.ToRotation();
        // Tsunami has five parallel arrows. Recenter the entire formation
        // once so its offsets, velocities and angles stay rigidly together.
        Vector2 center=Vector2.Zero;
        int local=0;
        foreach(var r in released)if(!r.Seed.RemoteOrigin){center+=r.Seed.Start;local++;}
        if(local!=0)center/=local;
        int free=0;
        for(int j=0;j<Main.maxProjectiles&&free<released.Count;j++)
            if(!Main.projectile[j].active)free++;
        // Do not let NewProjectile evict live entities if the pool is full.
        for(int i=0;i<released.Count && free>0;i++) {
            var r=released[i];
            var s=r.Seed;
            Vector2 start=s.Start,velocity=s.Velocity;
            if(!s.RemoteOrigin){
                start=origin+(s.Start-center).RotatedBy(turn);
                if(start!=origin && !Clear(start))start=origin;
                velocity=velocity.RotatedBy(turn);
            }
            bool native=s.Native&&r.Damage>0;
            int id=Projectile.NewProjectile(new MirrorSpawn(r,i==0),start,velocity,
                native?s.Type:ModContent.ProjectileType<MirrorBolt>(),r.Damage,r.Knockback,
                Player.whoAmI,native?s.AI.X:r.Gun,native?s.AI.Y:(int)r.Style+(r.Phased?8:0),
                native?s.AI.Z:r.Critical);
            if((uint)id>=Main.maxProjectiles)break;
            free--;
        }
    }
}
