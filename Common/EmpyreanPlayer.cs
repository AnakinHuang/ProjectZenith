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
    Vector2 path;
    public RogueView View {get; private set;}
    public bool StealthChannel => Group is {Channel:true,Charged:true} && Group.Weapon==Player.HeldItem.type;
    private ZenithPlayer State=>Player.GetModPlayer<ZenithPlayer>();
    internal bool Local => Main.netMode==NetmodeID.SinglePlayer ||
        Main.netMode==NetmodeID.MultiplayerClient && Main.myPlayer==Player.whoAmI || TerraBotWard.Owns(Player);
    private Vector2 Cursor => Player.whoAmI==Main.myPlayer && !Main.dedServ ? Main.MouseWorld : State.AimPoint;
    private ThrowGroup Make(Item item,ushort id) => new() {
        Sequence=id,Weapon=item.type,Power=Player.GetWeaponDamage(item),Channel=item.channel,Aim=Cursor
    };
    internal void Start(Item item)
    {
        if (!Local) return;
        if (++serial==0) serial=1;
        Group=Make(item,serial);
        Group.Lock=Empyrean.Pick(Player,Group.Aim,Empyrean.Ready(Player),true,sight);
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
        if (!State.Full || !Local || !Empyrean.Launched(item)) return;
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
    void Pose(ThrowGroup g)
    {
        hold=23;
        if (Empyrean.Valid(Player,g.Lock,Empyrean.LockRange(g.Echo ? g.Charged : Empyrean.Ready(Player)))) {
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
        if (!Empyrean.Valid(Player,g.Lock,Empyrean.LockRange(g.Charged)))
            g.Lock=Empyrean.Pick(Player,g.Aim,g.Charged);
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
        if (!Empyrean.Available) return;
        if (visual) {
            if (Main.netMode!=NetmodeID.MultiplayerClient || sender<Main.maxPlayers) return;
            int player=r.ReadByte();
            if (player<Main.maxPlayers) Main.player[player].GetModPlayer<EmpyreanPlayer>().Well.Read(r);
            return;
        }
        if (Main.netMode!=NetmodeID.Server || (uint)sender>=Main.maxPlayers) return;
        Player owner=Main.player[sender];
        int id=r.ReadInt32(); ushort seq=r.ReadUInt16(); int victim=r.ReadInt16(); bool charged=r.ReadBoolean();
        if (!owner.active || owner.dead || (uint)victim>=Main.maxNPCs) return;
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
    public override void SyncPlayer(int toWho,int fromWho,bool newPlayer) => SendWell(toWho);
    private void ClearTarget()
    {
        Group=null; sight=-1; hold=scan=0; wear=point=focus=0; View=default;
        path=default;
    }
    private void ResetSession()
    {
        ClearTarget();
        Receipts.Reset();
        Well.ResetSession();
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
        if (!Empyrean.Available || Player.dead) return;
        bool worn=State.Full && Player.active;
        Well.Tick(Player,worn);
        if (wardDelay>0) wardDelay=System.Math.Max(0,wardDelay-1-(worn?Player.GetModPlayer<ZenithPlayer>().BonusTick:0));
        if (!worn) { ClearTarget(); return; }
        if (Main.dedServ) return;
        bool held=Empyrean.Weapon(Player.HeldItem);
        if (held && Player.whoAmI==Main.myPlayer) Empyrean.KeepMeter(Player);
        bool ready=held && Empyrean.Ready(Player);
        bool enhanced=ready || hold>0 && Group?.Charged==true;
        float range=Empyrean.LockRange(enhanced);
        if (held && (--scan<=0 || sight>=0 && !Empyrean.Valid(Player,sight,range))) {
            sight=Empyrean.Pick(Player,Cursor,enhanced,true,sight);
            scan=5;
        }
        if (hold>0) hold--;
        if (!held) { sight=-1; hold=0; }
        if (held && Player.itemAnimation>0) hold=Math.Max(hold,12);
        bool lockOn=Empyrean.Valid(Player,sight,range);
        if (held && hold>0) path=(lockOn?Main.npc[sight].Center:Cursor)-Player.Center;
        wear=Math.Clamp(wear+(held?1:-1)/18f,0,1);
        point=Math.Clamp(point+(hold>0?1/9f:-1/14f),0,1);
        focus=Math.Clamp(focus+(lockOn?1/8f:-1/12f),0,1);
        View=new RogueView(MirrorLedger.Ease(wear),held?Empyrean.Charge(Player):0,ready,
            MirrorLedger.Ease(point),MirrorLedger.Ease(focus),path,Well);
    }
}
