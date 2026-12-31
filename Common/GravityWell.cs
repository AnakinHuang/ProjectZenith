using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

// One live field per wearer. The final wave has its own immutable center and no collision.
public sealed class GravityWell
{
    public int Time { get; private set; }
    public int Lock { get; private set; }
    public int Flash { get; private set; }
    public Vector2 FlashCenter { get; private set; }
    public int FlashRadius { get; private set; }
    public bool Charged { get; private set; }
    public Vector2 Center { get; private set; }
    // Base power is captured once, including the equipped item's prefix.
    // Both damage curves start from this snapshot, so +50% for the pull
    // never compounds with the separate x2 collapse.
    int power, sweepIn, capacity=Limit, lifetimeCap=1800;
    internal DamageClass Origin { get; private set; }
    // Damage stays tied to field age. Only the first full-stack sweep
    // starts the separate cooldown. Renewals and upgrades preserve both.
    public const int Limit=10, Interval=60, SweepInterval=90, CollapseFrames=24;
    public const int MinSeconds=10, MaxSeconds=60, DefaultSeconds=30;
    public static int MaxLife => Tuning.Gear.WellSeconds*60;
    public const int NormalLife=150, StealthLife=180;
    public const int NormalRadius=5*16, StealthRadius=8*16;
    // Refresh to a floor, never add time to the current balance. At high
    // density a single wave can advance several tiers without losing time.
    public static int GraceFor(int level) => level switch {
        <=0 => 0, <=3 => 270, <=6 => 240, <=9 => 210, _ => 180
    };
    public int Growth {get;private set;}
    public int Age {get;private set;}
    public int Absorbed {get;private set;}
    public int Pulse {get;private set;}
    public int Sweep {get;private set;}
    public int Lifetime => Charged?StealthLife:NormalLife;
    // Bounds are in world pixels, measured to entity centers. The orbital
    // rim uses this radius directly. Independent of screen size and zoom.
    public int Radius => ((Charged?StealthRadius:NormalRadius)*(10+Growth)+5)/10;
    private bool Inside(Vector2 position,int radius) =>
        Vector2.DistanceSquared(position,Center) <= radius*radius;
    public bool Contains(Vector2 position) => Time>0 && Inside(position,Radius);
    public int Damage => Scale(Charged?Tuning.Gear.StealthCollapse:Tuning.Gear.Collapse,10+Growth,1000);
    public int PulseDamage => Scale(Charged?Tuning.Gear.StealthPulse:Tuning.Gear.Pulse,20+Growth,2000);
    int Scale(int basePart,int bonus,int denominator) => power<=0?0:
        (int)Math.Clamp((long)power*basePart*bonus/denominator,1,int.MaxValue);
    public bool Visible => Time>0 || Flash>0;
    private void ResetField() { Time=power=Age=Growth=Absorbed=Pulse=Sweep=sweepIn=0; }
    public void Clear() { ResetField(); Flash=FlashRadius=0; FlashCenter=Vector2.Zero; }
    internal void ResetSession()
    {
        Clear();
        Center = Vector2.Zero;
        Charged = false;
        Lock = 0;
    }
    public bool Open(Vector2 center,int amount,bool stealth) => OpenFrom(center,amount,stealth,null);
    internal bool OpenFrom(Vector2 center,int amount,bool stealth,DamageClass origin)
    {
        if (Ascent.Well(Ascent.Rank)==0) return false;
        if (amount<1 || !float.IsFinite(center.LengthSquared())) return false;
        bool upgrade=Time>0 && !Charged && stealth;
        if (!upgrade && (Time>0 || Lock>0)) return false;
        if (upgrade && Age>=MaxLife) return false;
        if (!upgrade) { ResetField(); Lock=120; }
        capacity=Ascent.Well(Ascent.Rank);
        lifetimeCap=MaxLife;
        Charged=stealth;
        Center=center;
        Time=upgrade ? Math.Min(MaxLife-Age,Math.Max(Time,Lifetime-Age)) : Lifetime;
        power=amount;
        Origin=origin ?? Empyrean.Rogue ?? DamageClass.Throwing;
        return true;
    }
    public bool Grow(NPC n)
    {
        if (Time<=0 || Age>=lifetimeCap || n.life>0 || n.lifeMax<=5 || n.friendly || n.townNPC || n.boss ||
            n.immortal || n.dontTakeDamage || n.realLife>=0 || n.aiStyle==6 || n.SpawnedFromStatue ||
            n.type<=0 || n.type==NPCID.TargetDummy || NPCID.Sets.CountsAsCritter[n.type] ||
            NPCID.Sets.ShouldBeCountedAsBoss[n.type] || !Contains(n.Center)) return false;
        // Kills refresh the grace window. A wave killed on one frame does
        // not bank half a minute. A fully grown well can still be renewed.
        int before=Time;
        bool advances=Growth<capacity;
        if (advances) { Growth++; Pulse=12; }
        Time=Math.Min(lifetimeCap-Age,Math.Max(before,GraceFor(Growth)));
        return advances || Time!=before;
    }
    // Only simple, disposable enemy ammunition. Contact hazards,
    // explosives, rays, traps, scripted mod attacks and PvP never qualify.
    public static bool Edible(Projectile p)
    {
        if (!p.active || !p.hostile || p.friendly || p.damage<=0 || p.trap || p.netImportant) return false;
        int family=p.type;
        if (p.ModProjectile is { } mod) {
            // Accept plain reskins with an explicit vanilla ammo AI, but
            // never detonate or split a mod's custom on-death projectile.
            if (mod.AIType<=0 || mod.AIType>=ProjectileID.Count ||
                (mod.GetType().GetMethod(nameof(ModProjectile.OnKill),new[]{typeof(int)})?.DeclaringType!=typeof(ModProjectile) ||
                 mod.GetType().GetMethod(nameof(ModProjectile.PreKill),new[]{typeof(int)})?.DeclaringType!=typeof(ModProjectile))) return false;
            family=mod.AIType;
        }
        return family is ProjectileID.Bullet or ProjectileID.BulletHighVelocity or ProjectileID.SilverBullet
            or ProjectileID.FireArrow or ProjectileID.WoodenArrowFriendly or ProjectileID.WoodenArrowHostile
            or ProjectileID.HarpyFeather or ProjectileID.BulletDeadeye
            or ProjectileID.BulletSnowman or ProjectileID.Stinger or ProjectileID.FlamingArrow or ProjectileID.BoneArrow
            or ProjectileID.FrostArrow or ProjectileID.IchorArrow or ProjectileID.VenomArrow or ProjectileID.UnholyArrow
            or ProjectileID.JavelinHostile or ProjectileID.DD2JavelinHostile or ProjectileID.DD2JavelinHostileT3
            or ProjectileID.IceSpike or ProjectileID.JungleSpike or ProjectileID.SpikedSlimeSpike or ProjectileID.SnowBallHostile
            or ProjectileID.HornetStinger or ProjectileID.PoisonFang or ProjectileID.SalamanderSpit;
    }
    private void Feed(Player owner, int reach)
    {
        if (capacity<Limit || Growth!=Limit || sweepIn>0) return;
        sweepIn=SweepInterval;
        Sweep=16;
        foreach (var p in Main.ActiveProjectiles) {
            if (!Inside(p.Center,reach) || !Edible(p)) continue;
            int id=p.identity, who=p.owner;
            p.Kill();
            if (Main.netMode==NetmodeID.Server && who!=Main.myPlayer)
                NetMessage.SendData(MessageID.KillProjectile,number:id,number2:who);
            Absorbed++;
        }
        owner.GetModPlayer<EmpyreanPlayer>().SendWell();
    }
    public static bool Mobile(NPC n) => !n.boss && !NPCID.Sets.ShouldBeCountedAsBoss[n.type] &&
        n.type!=NPCID.TargetDummy && n.realLife<0 && n.knockBackResist>0 && n.aiStyle!=6 &&
        !n.immortal && !n.dontTakeDamage && !n.friendly;
    public static bool Inward(NPC n, Vector2 center,int radius,bool charged)
    {
        Vector2 delta=center-n.Center;
        float distance=delta.Length();
        if (!Mobile(n) || distance<5 || distance>radius) return false;
        Vector2 axis=delta/distance;
        float rate=Math.Min(1f,n.knockBackResist)*(charged?1.5f:1f);
        float add=Math.Min(.65f*rate,Math.Min(distance*.15f,7*rate)-Vector2.Dot(n.velocity,axis));
        if (add<=0) return false;
        n.velocity+=add*axis;
        return true;
    }
    public void Tick(Player owner, bool worn)
    {
        if (Lock>0) Lock=Math.Max(0,Lock-1-(worn && owner!=null?owner.GetModPlayer<ZenithPlayer>().BonusTick:0));
        if (sweepIn>0) sweepIn--;
        if (Sweep>0) Sweep--;
        if (Pulse>0) Pulse--;
        if (!worn) { Clear(); return; }
        if (Flash>0) Flash--;
        if (Time<=0) return;
        // A live config change may shorten the current well. A longer
        // limit never adds free time, nor does it reset its age.
        capacity=Math.Min(capacity,Ascent.Well(owner.GetModPlayer<ZenithPlayer>().Rank));
        Growth=Math.Min(Growth,capacity);
        if(capacity<Limit) Sweep=0;
        int ceiling=lifetimeCap=Math.Min(MaxLife,lifetimeCap);
        Age=Math.Min(ceiling,Age+1);
        Time=Math.Min(Time-1,ceiling-Age);
        // Freeze both reach and damage before killing anything. A kill
        // during this tick cannot chain into a larger hit in the same pulse.
        int radius=Radius;
        if (Time==0) {
            Flash=CollapseFrames; FlashRadius=radius; FlashCenter=Center;
        }
        if (Main.netMode==NetmodeID.MultiplayerClient) return;
        bool collapse=Time==0;
        int damage=collapse?Damage:Age%Interval==0?PulseDamage:0;
        if (!collapse) Feed(owner,radius);
        Span<byte> struck=stackalloc byte[Main.maxNPCs];
        if (damage>0) struck.Clear();
        foreach (var n in Main.ActiveNPCs) {
            if (!Inside(n.Center,radius) || !ApparitionFocus.Hostile(owner,n)) continue;
            if (!collapse) {
                if (Mobile(n) && (n.noTileCollide || Collision.CanHitLine(n.position,n.width,n.height,Center,1,1)) &&
                    Inward(n,Center,radius,Charged) && Main.netMode==NetmodeID.Server && Age%12==0) n.netUpdate=true;
                if (damage==0) continue;
            }
            int life=(uint)n.realLife<Main.maxNPCs?n.realLife:n.whoAmI;
            if (struck[life]!=0) continue;
            struck[life]=1;
            // Direct hit with zero knockback, no spawned projectile, no
            // item-use event and no secondary strike or wing charge.
            owner.ApplyDamageToNPC(n,damage,0,n.Center.X<Center.X?-1:1,false,Origin);
        }
    }
    internal void Write(BinaryWriter w)
    {
        w.Write(Center.X); w.Write(Center.Y); w.Write((ushort)Time); w.Write(Charged); w.Write((byte)Lock);
        w.Write((byte)Growth); w.Write(Absorbed); w.Write((byte)Pulse);
        w.Write((ushort)Age); w.Write((byte)Sweep);
        w.Write((byte)Flash);
        if (Flash>0) {
            w.Write(FlashCenter.X); w.Write(FlashCenter.Y); w.Write((ushort)FlashRadius);
        }
    }
    internal void Read(BinaryReader r)
    {
        var center=new Vector2(r.ReadSingle(),r.ReadSingle());
        int time=r.ReadUInt16(); bool charged=r.ReadBoolean(); int wait=r.ReadByte();
        int growth=r.ReadByte(), absorbed=r.ReadInt32(), pulse=r.ReadByte();
        int age=r.ReadUInt16(), sweep=r.ReadByte(), flash=r.ReadByte();
        var last=flash>0?new Vector2(r.ReadSingle(),r.ReadSingle()):Vector2.Zero;
        int lastRadius=flash>0?r.ReadUInt16():0;
        if (growth>Limit || absorbed<0 || absorbed>Main.maxProjectiles*((MaxSeconds*60+SweepInterval-1)/SweepInterval) || pulse>12 || sweep>16 || !float.IsFinite(center.LengthSquared()) ||
            time>(growth>0?GraceFor(1):charged?StealthLife:NormalLife) || age+time>MaxLife || wait>120 ||
            flash>CollapseFrames || !float.IsFinite(last.LengthSquared()) ||
            (flash>0 && (lastRadius<NormalRadius || lastRadius>StealthRadius*2))) return;
        Flash=flash; FlashCenter=last; FlashRadius=lastRadius;
        capacity=Ascent.Well(Ascent.Rank);lifetimeCap=MaxLife;
        Growth=Math.Min(capacity,growth); Absorbed=absorbed; Pulse=pulse;
        Center=center; Time=time; Charged=charged; Lock=wait; power=0; Age=age; Sweep=sweep;
    }
}

// Server-side kill attribution prevents kill sharing and drop-driven
// re-entry. Collapse resolves at Time == 0, so it cannot feed itself.
public sealed class GravityFeed : GlobalNPC
{
    public override void OnKill(NPC n)
    {
        if (Main.netMode==NetmodeID.MultiplayerClient ||
            (uint)n.lastInteraction>=Main.maxPlayers) return;
        Player p=Main.player[n.lastInteraction];
        if (!p.active || p.dead || !p.GetModPlayer<ZenithPlayer>().Full) return;
        using var scope=new Ascent.Scope(p);
        var host=p.GetModPlayer<EmpyreanPlayer>();
        if (host.Well.Grow(n)) host.SendWell();
    }
}
