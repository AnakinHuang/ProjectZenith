using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

internal sealed class ThrowGroup
{
    internal System.Collections.Generic.List<Projectile> Pellets;
    internal ushort Sequence;
    internal int Weapon, Power, Lock=-1;
    internal Vector2 Aim;
    internal bool Echo, FirstHit, Channel, Charged;
}

public readonly struct RogueView
{
    public readonly float Wear, Charge, Point, Focus;
    public readonly bool Ready;
    public readonly Vector2 Aim;
    public readonly GravityWell Well;
    public RogueView(float wear,float charge,bool ready,float point,float focus,Vector2 aim,GravityWell well)
    {
        Wear=wear; Charge=charge; Ready=ready; Point=point; Focus=focus; Aim=aim; Well=well;
    }
}

public sealed class EmpyreanPlayer : ModPlayer
{
    public readonly GravityWell Well=new();
    internal readonly CombatContact Receipts=new();
    internal ThrowGroup Group;
    internal const int WardInterval = 60;
    private ushort serial;
    ulong lastServerThrow=ulong.MaxValue;
    int wardDelay, sight=-1, scan, hold;
    float wear, point, focus;
    private PressureState marked;
    private int lockAge;
    private bool enhancedLock;
    internal bool Guidance {get; private set;}=true;
    private int pinned=-1;
    private int hoveredRoot=-1;
    private PressureState pin;
    private bool Reachable(int id,bool enhanced)
    {
        if (!Empyrean.Valid(Player,id,Empyrean.LockRange(enhanced))) return false;
        NPC n=Main.npc[id];
        return Collision.CanHitLine(Player.Center,1,1,n.position,n.width,n.height);
    }
    internal int Selected(bool enhanced) =>
        Guidance && Empyrean.Valid(Player,pinned,Empyrean.LockRange(enhanced)) &&
        Main.npc[pinned].GetGlobalNPC<PressureState>()==pin ? pinned : -1;
    private int Acquire(Vector2 aim,bool enhanced,int previous=-1)
    {
        if (!Guidance) return -1;
        if (TerraBotWard.Autonomous(Player)) {
            var target=TerraBotWard.Opponent(Player,Empyrean.LockRange(enhanced),true);
            return target!=null && Reachable(target.whoAmI,enhanced) ? target.whoAmI : -1;
        }
        int id=Selected(enhanced);
        if (id>=0 && Reachable(id,enhanced)) return id;
        return Empyrean.Pick(Player,aim,enhanced,true,previous);
    }
    private static int Root(int id) => (uint)id<Main.maxNPCs && Main.npc[id].realLife>=0 ?
        Main.npc[id].realLife : id;
    // Prefer a deliberate mouse-over, otherwise wrap through NPC slots.
    // Skip the rest of the same worm and never touch the summon target.
    private int Next(Vector2 aim,bool enhanced)
    {
        int current=Empyrean.Valid(Player,sight,Empyrean.LockRange(enhanced)) ? sight : -1;
        int first=-1,root=Root(current),hovered=-1;
        for (int i=1;i<=Main.maxNPCs;i++) {
            int id=(current+i)%Main.maxNPCs;
            if (Root(id)==root || !Reachable(id,enhanced)) continue;
            if (first<0) first=id;
            if (Main.npc[id].Hitbox.Contains(aim.ToPoint())) { hovered=id; break; }
        }
        // Keeping the cursor still must not bounce between just two NPCs.
        if (hovered>=0) {
            int previous=hoveredRoot;
            hoveredRoot=Root(hovered);
            if (hoveredRoot!=previous) return hovered;
        } else if (current<0 || !Main.npc[current].Hitbox.Contains(aim.ToPoint())) hoveredRoot=-1;
        return first;
    }
    private void Choose(bool enabled,int id)
    {
        Guidance=enabled;
        pinned=enabled ? id : -1;
        pin=pinned>=0 ? Main.npc[pinned].GetGlobalNPC<PressureState>() : null;
        sight=pinned;
        marked=null; lockAge=scan=0; focus=0;
        if (Group!=null) Group.Lock=sight;
    }
    internal void Control(bool toggle)
    {
        if (toggle) { hoveredRoot=-1; Choose(!Guidance,-1); }
        else {
            if (!Guidance) { Main.NewText(GearText.Text("RogueOff"),Color.Silver); return; }
            int id=Next(Cursor,Empyrean.Ready(Player) || Empyrean.Native(Player.HeldItem) && hold>0 && Group?.Charged==true);
            if (id<0) { Main.NewText(GearText.Text("RogueNone"),Color.Silver); return; }
            Choose(true,id);
        }
        if (toggle) Main.NewText(GearText.Text(Guidance ? "RogueOn" : "RogueOff"),
            Guidance ? new Color(255,172,148) : Color.Silver);
        if (Main.netMode==NetmodeID.MultiplayerClient) SendControl();
    }
    private void SendControl(int to=-1,int ignore=-1)
    {
        var packet=Mod.GetPacket();
        packet.Write((byte)18); packet.Write((byte)Player.whoAmI);
        packet.Write(Guidance); packet.Write((short)pinned); packet.Send(to,ignore);
    }
    internal static void ReceiveControl(BinaryReader r,int sender)
    {
        int owner=r.ReadByte(); bool enabled=r.ReadBoolean(); int id=r.ReadInt16();
        bool server=Main.netMode==NetmodeID.Server;
        if (owner>=Main.maxPlayers || id < -1 || id>=Main.maxNPCs ||
            (server ? sender!=owner : Main.netMode!=NetmodeID.MultiplayerClient || sender<Main.maxPlayers ||
                owner==Main.myPlayer)) return;
        var player=Main.player[owner];
        if (!player.active) return;
        using var scope=new Ascent.Scope(player);
        var state=player.GetModPlayer<EmpyreanPlayer>();
        if (id>=0 && (!enabled || player.dead || !state.State.Full || !Empyrean.Weapon(player.HeldItem) ||
            !state.Reachable(id,Empyrean.Ready(player) || Empyrean.Native(player.HeldItem) && state.Group?.Charged==true))) return;
        state.Choose(enabled,id);
        if (server) state.SendControl(-1,owner);
    }
    internal bool Marker(NPC n,out LockPose pose)
    {
        pose=default;
        if (!Guidance || n.whoAmI!=sight || Player.whoAmI!=Main.myPlayer || lockAge<=0 ||
            !State.Full || !Empyrean.Weapon(Player.HeldItem) ||
            marked!=n.GetGlobalNPC<PressureState>() ||
            !Empyrean.Valid(Player,sight,Empyrean.LockRange(enhancedLock))) return false;
        pose=LockPose.At(n.width,n.height,lockAge,enhancedLock,Main.GlobalTimeWrappedHourly);
        return true;
    }
    Vector2 path;
    public RogueView View {get; private set;}
    public bool StealthChannel => Group is {Channel:true,Charged:true} && Group.Weapon==Player.HeldItem.type;
    private ZenithPlayer State=>Player.GetModPlayer<ZenithPlayer>();
    internal bool Local => Main.netMode==NetmodeID.SinglePlayer ||
        Main.netMode==NetmodeID.MultiplayerClient && Main.myPlayer==Player.whoAmI || TerraBotWard.Owns(Player);
    private Vector2 Cursor => TerraBotWard.Autonomous(Player) ? TerraBotWard.PoseAim(Player) :
        Player.whoAmI==Main.myPlayer && !Main.dedServ ? Main.MouseWorld : State.AimPoint;
    private ThrowGroup Make(Item item,ushort id) => new() {
        Sequence=id,Weapon=item.type,Power=Player.GetWeaponDamage(item),Channel=item.channel,Aim=Cursor
    };
    // A non-Calamity throw keeps its own AI and resource system. No
    // stealth receipt or projectile steering is attached to the weapon.
    internal void PresentThrow()
    {
        hold=23;
        Group=null;
        path=Cursor-Player.Center;
    }

    internal void ThrowHit(NPC target)
    {
        if (Main.netMode==NetmodeID.MultiplayerClient || target.type==NPCID.TargetDummy ||
            target.townNPC || target.friendly || Well.Time>0 || Well.Lock>0 ||
            target.DistanceSQ(Player.Center)>MathF.Pow(Empyrean.HitRange(false),2)) return;
        Item weapon=Player.HeldItem;
        if (!State.Full || !Player.active || Player.dead || !Empyrean.Compatible(weapon)) return;
        if (Well.OpenFrom(target.Center,Player.GetWeaponDamage(weapon),false,weapon.DamageType)) SendWell();
    }

    internal void Start(Item item)
    {
        if (!Local) return;
        if (++serial==0) serial=1;
        Group=Make(item,serial);
        Group.Lock=Acquire(Group.Aim,Empyrean.Ready(Player),sight);
        sight=Group.Lock;
        scan=4;
        Pose(Group);
    }
    internal ThrowGroup StartRemote(int weapon,ushort seq)
    {
        if (!State.Full || Player.dead || !Player.active || seq==0 ||
            Player.HeldItem.type!=weapon || !Empyrean.Launched(Player.HeldItem)) return null;
        if (Group?.Sequence==seq) return Group.Weapon==weapon?Group:null;
        if (Group!=null && (ushort)(seq-Group.Sequence)>32767) return null;
        Group=Make(Player.HeldItem,seq);
        return Group;
    }
    public override void ModifyShootStats(Item item,ref Vector2 position,ref Vector2 velocity,
        ref int type,ref int damage,ref float knockback)
    {
        if (!Guidance || !State.Full || !Local || Player.HeldItem.type!=item.type) return;
        if (Empyrean.Compatible(item)) {
            // Only aim a standard primary throw at release. Do not touch
            // custom steering, resource costs, children, spread or hit logic.
            if(item.channel || type!=item.shoot || !ContentSamples.ProjectilesByType.TryGetValue(type,out var primary) ||
                !StandardThrow(primary) || !float.IsFinite(velocity.LengthSquared()) || velocity.LengthSquared()<.001f ||
                Empyrean.Near<=0) return;
            int id=Acquire(Cursor,false,sight);
            if(id<0 || !Reachable(id,false))return;
            Vector2 lead=Empyrean.Lead(position,Main.npc[id],velocity.Length()*primary.MaxUpdates);
            velocity=AimedThrow(velocity,lead-position);
            return;
        }
        if(!Empyrean.Launched(item))return;
        if (Group==null || Group.Weapon!=item.type) Start(item);
        var g=Group;
        if (!Empyrean.Valid(Player,g.Lock,Empyrean.LockRange(Empyrean.Ready(Player))) ||
            !ContentSamples.ProjectilesByType.TryGetValue(type,out var sample) ||
            RogueGuidance.Factor(sample)<=0 || velocity.LengthSquared()<.001f) return;
        // Rotate the launch axis before the weapon generates its spread.
        // Preserve both the number of shots and the speed computed by Calamity.
        var target=Main.npc[g.Lock];
        Vector2 aim=Empyrean.Lead(position,target,velocity.Length()*sample.MaxUpdates);
        velocity=(aim-position).SafeNormalize(velocity.SafeNormalize(Vector2.UnitX))*velocity.Length();
    }
    internal static bool StandardThrow(Projectile p) => p.friendly && !p.hostile && !p.npcProj && !p.trap &&
        !p.minion && !p.sentry && !p.arrow && p.aiStyle is 1 or 2 && !ProjectileID.Sets.MinionShot[p.type] &&
        !ProjectileID.Sets.SentryShot[p.type];
    internal static Vector2 AimedThrow(Vector2 velocity,Vector2 direction) =>
        direction.SafeNormalize(velocity.SafeNormalize(Vector2.UnitX))*velocity.Length();
    void Pose(ThrowGroup g)
    {
        hold=23;
        if (Guidance && Empyrean.Valid(Player,g.Lock,Empyrean.LockRange(g.Echo ? g.Charged : Empyrean.Ready(Player)))) {
            sight=g.Lock;
            State.Focus.Observe(Player,Main.npc[sight],true);
        }
        else sight=-1;
        path=(sight>=0?Main.npc[sight].Center:g.Aim)-Player.Center;
    }
    // A resolved shot carries one native flag, never a damage amount,
    // arbitrary destination or cooldown. Bind the flag to a live primary
    // projectile and to the server's equipped item and damage snapshot.
    internal void ConfirmRemote(ThrowGroup g,Projectile shot,bool charged)
    {
        if (g==null || g.Echo || shot.owner!=Player.whoAmI || !RogueGuidance.Direct(shot) ||
            Player.HeldItem.type!=g.Weapon || !Empyrean.Launched(Player.HeldItem)) return;
        if (Main.netMode==NetmodeID.Server) {
            if (lastServerThrow==Main.GameUpdateCount) return;
            lastServerThrow=Main.GameUpdateCount;
            shot.netUpdate=true;
        }
        Confirm(g,charged || Empyrean.Strike(shot));
    }
    internal void Confirm(ThrowGroup g,bool stealth)
    {
        if (!State.Full || !Player.active || Player.dead || g.Echo) return;
        g.Charged|=stealth;
        g.Echo=true;
        if (!Guidance) g.Lock=-1;
        else if (!Empyrean.Valid(Player,g.Lock,Empyrean.LockRange(g.Charged)))
            g.Lock=Acquire(g.Aim,g.Charged);
        Pose(g);
        if (Main.netMode!=NetmodeID.MultiplayerClient)
            ZenithStrike.ThrowEcho(Player,g.Weapon,g.Power,g.Lock,g.Charged,g.Channel,g.Aim);
    }
    internal void Hit(ThrowGroup g,Projectile projectile,NPC victim)
    {
        if (g==null || g.FirstHit || !State.Full || Player.dead || !Player.active ||
            victim.friendly || victim.townNPC || victim.type==NPCID.TargetDummy ||
            !CombatContact.Valid(victim)) return;
        float reach=Empyrean.HitRange(g.Charged);
        if (victim.DistanceSQ(Player.Center)>reach*reach) return;
        g.FirstHit=true;
        if (g.Charged && Local && wardDelay==0) { State.Ward.StealthHit(); wardDelay=WardInterval; }
        if (Main.netMode==NetmodeID.MultiplayerClient) {
            if (Player.whoAmI!=Main.myPlayer) return;
            var packet=Mod.GetPacket();
            packet.Write((byte)11); packet.Write(projectile.identity); packet.Write(g.Sequence);
            // Fast projectiles can hit before the second extra-AI sync.
            packet.Write((short)victim.whoAmI); packet.Write(g.Charged); packet.Send();
            return;
        }
        if (Well.Open(victim.Center,g.Power,g.Charged)) SendWell();
    }
    internal static void Receive(BinaryReader r,int sender,bool visual)
    {
        if (visual) {
            if (Main.netMode!=NetmodeID.MultiplayerClient || sender<Main.maxPlayers) return;
            int player=r.ReadByte();
            if (player<Main.maxPlayers){
                using var view=new Ascent.Scope(Main.player[player]);
                Main.player[player].GetModPlayer<EmpyreanPlayer>().Well.Read(r);
            }
            return;
        }
        if (!Empyrean.Available || Main.netMode!=NetmodeID.Server || (uint)sender>=Main.maxPlayers) return;
        Player owner=Main.player[sender];
        int id=r.ReadInt32(); ushort seq=r.ReadUInt16(); int victim=r.ReadInt16(); bool charged=r.ReadBoolean();
        if (!owner.active || owner.dead || (uint)victim>=Main.maxNPCs) return;
        using var scope=new Ascent.Scope(owner);
        var data=owner.GetModPlayer<EmpyreanPlayer>();
        NPC n=Main.npc[victim];
        foreach (var p in Main.ActiveProjectiles) {
            if (p.identity!=id || p.owner!=sender || !RogueGuidance.Direct(p) ||
                !p.TryGetGlobalProjectile<RogueGuidance>(out var bolt) ||
                bolt.Group is not {FirstHit:false} g || seq!=g.Sequence) continue;
            var box=p.Hitbox;
            box.Inflate(176,176);
            if (!box.Intersects(n.Hitbox) || !data.Receipts.Consume(victim)) return;
            data.ConfirmRemote(g,p,charged);
            if (g.Echo) data.Hit(g,p,n);
            return;
        }
    }
    internal void SendWell(int to=-1)
    {
        if (Main.netMode!=NetmodeID.Server || !Well.Visible) return;
        var packet=Mod.GetPacket();
        packet.Write((byte)12); packet.Write((byte)Player.whoAmI); Well.Write(packet);
        packet.Send(to);
    }
    public override void SyncPlayer(int toWho,int fromWho,bool newPlayer)
    {
        SendWell(toWho);
        if (Main.netMode==NetmodeID.Server && (!Guidance || pinned>=0)) SendControl(toWho);
    }
    private void ClearTarget()
    {
        hoveredRoot=pinned=-1; pin=null;
        Group=null; sight=-1; marked=null; lockAge=0; hold=scan=0; wear=point=focus=0; View=default;
        path=default;
    }
    private void ResetSession()
    {
        ClearTarget();
        Receipts.Reset();
        Well.ResetSession();
        Guidance=true;
        serial = 0;
        lastServerThrow = ulong.MaxValue;
        wardDelay = 0;
    }
    public override void OnEnterWorld() => ResetSession();
    public override void PlayerDisconnect() => ResetSession();
    public override void UpdateDead()
    {
        ClearTarget();
        Receipts.Reset(); Well.Tick(Player,false);
        if (wardDelay>0) wardDelay--;
    }
    public override void PostUpdate()
    {
        if (Player.dead) return;
        bool worn=State.Full && Player.active;
        Well.Tick(Player,worn && State.Rank>=4);
        if (wardDelay>0) wardDelay=System.Math.Max(0,wardDelay-1-(worn?Player.GetModPlayer<ZenithPlayer>().BonusTick:0));
        if (!worn) { ClearTarget(); return; }
        bool held=Empyrean.Weapon(Player.HeldItem);
        if (!held) hoveredRoot=-1;
        if (Group!=null && Group.Weapon!=Player.HeldItem.type) Group=null;
        if (pinned>=0 && (!held || Selected(true)<0 && Selected(false)<0)) { pin=null; pinned=-1; }
        if (Main.dedServ) return;
        bool native=held && Empyrean.Native(Player.HeldItem);
        if (native && Player.whoAmI==Main.myPlayer) Empyrean.KeepMeter(Player);
        bool ready=held && Empyrean.Ready(Player);
        bool enhanced=ready || native && hold>0 && Group?.Charged==true;
        float range=Empyrean.LockRange(enhanced);
        if (held && Guidance && (--scan<=0 || sight>=0 && !Empyrean.Valid(Player,sight,range))) {
            if (pinned>=0 && !Reachable(pinned,enhanced)) {
                pinned=-1; pin=null;
                if (Main.netMode==NetmodeID.MultiplayerClient && Local) SendControl();
            }
            sight=Acquire(Cursor,enhanced,sight);
            scan=5;
        }
        if (hold>0) hold--;
        if (!held) { sight=-1; hold=0; }
        if (held && Player.itemAnimation>0) hold=Math.Max(hold,12);
        bool lockOn=Guidance && Empyrean.Valid(Player,sight,range);
        if (Player.whoAmI==Main.myPlayer) {
            var now=lockOn ? Main.npc[sight].GetGlobalNPC<PressureState>() : null;
            lockAge=now==null ? 0 : now!=marked ? 1 : Math.Min(8,lockAge+1);
            if (now != null && ZenithAudio.Target(now != marked, enhanced, enhancedLock) is { } cue)
                ZenithAudio.Play(Player, cue);
            marked=now;
            enhancedLock=enhanced;
        }
        if (held && hold>0) path=(lockOn?Main.npc[sight].Center:Cursor)-Player.Center;
        wear=Math.Clamp(wear+(held?1:-1)/18f,0,1);
        point=Math.Clamp(point+(hold>0?1/9f:-1/14f),0,1);
        focus=Math.Clamp(focus+(lockOn?1/8f:-1/12f),0,1);
        View=new RogueView(MirrorLedger.Ease(wear),native?Empyrean.Charge(Player):0,ready,
            MirrorLedger.Ease(point),MirrorLedger.Ease(focus),path,Well);
    }
}
