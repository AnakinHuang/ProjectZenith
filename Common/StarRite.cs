using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using ProjectZenith.Projectiles;

namespace ProjectZenith.Common;

// Twelve half-second marks. Only the last 30 ticks of each group of
// four draw an inward flight. Collecting motes never writes to this clock.
public struct StardustClock
{
    public const int Total=360, Interval=120, Flight=30, Hold=600, Peace=720;
    public int Ticks { get; private set; }
    public int Warm { get; private set; }
    public int Quiet { get; private set; }
    public int Away { get; private set; }
    public bool Rising { get; private set; }
    public void Hit() => Warm=60;
    public bool Step(bool specialist,bool summoned,bool enemy=true)
    {
        if (summoned) {
            Ticks=Warm=0;
            Rising=false;
            Away=specialist ? 0 : Math.Min(Hold,Away+1);
            Quiet=enemy ? 0 : Math.Min(Peace,Quiet+1);
            return Away==Hold || Quiet==Peace;
        }
        Quiet=Away=0;
        Rising=specialist && Warm>0;
        if (!specialist) Warm=0;
        if (Warm>0) Warm--;
        Ticks=Rising ? Math.Min(Total,Ticks+1) : Math.Max(0,Ticks-2);
        return Ticks==Total;
    }
    public static float Sweep(int tick)
    {
        if(tick<=0 || tick>Total) return 0;
        return Math.Clamp((1+(tick-1)%Interval-Interval+Flight)/(float)Flight,0,1);
    }
}

public sealed class StarRite : ModPlayer
{
    internal StardustClock Clock;
    private Vector2 last;
    internal Vector2 Source;
    internal int Scatter { get; private set; }
    private int sent,remote,coast;
    private bool ascending;
    internal int Charge => Main.netMode==NetmodeID.MultiplayerClient ? remote : Clock.Ticks;
    internal bool Drawing => Main.netMode==NetmodeID.MultiplayerClient ? ascending : Clock.Rising;
    internal ZenithDragon Spirit { get; private set; }
    internal int Age => Spirit?.Age ?? -1;
    // The head is a zero-slot companion only for the light and whip system.
    // The summoning pose, retreat and recycled projectile slots cannot count.
    internal bool DragonPresent => Spirit is { Age: >=ZenithDragon.Birth } soul &&
        soul.Projectile.active && soul.Projectile.owner==Player.whoAmI &&
        soul.Projectile.ModProjectile==soul;
    // On spawning the dragon the gameplay clock is cleared immediately.
    // Keep the final arrival through the first projectile AI update.
    internal int FlightTick => Age is 0 or 1 ? StardustClock.Total : Drawing ? Charge : 0;
    private const int LowerStaff=ZenithDragon.TailStart+4, LowerTicks=42;
    internal const int CeremonyEnd=LowerStaff+LowerTicks;
    internal float StaffOpacity => 1-ZenithMotion.Ease((Age-LowerStaff)/(float)LowerTicks);
    internal float Pose => Age<0 ? 0 : ZenithMotion.Ease((Age-4)/40f)*StaffOpacity;
    internal float Pulse {
        get {
            int elapsed=Age-ZenithDragon.Birth-ZenithDragon.LinkInterval;
            if (elapsed<0 || elapsed>=(ZenithDragon.BodyCount-1)*ZenithDragon.LinkInterval+18) return 0;
            // Overlap the tail of each 18-tick pulse with the next rise.
            float wave=0;
            for(int i=0;i<ZenithDragon.BodyCount;i++) {
                float t=(elapsed-ZenithDragon.LinkInterval*i)/18f;
                if(t>=0 && t<=1)wave=Math.Max(wave,MathF.Sin(MathHelper.Pi*t));
            }
            return wave*wave;
        }
    }
    internal void Hit(NPC target)
    {
        if (Spirit!=null || !StarCycle.Specialist(Player.HeldItem) || !CombatContact.Valid(target)) return;
        last=target.Center;
        // Sparse impact sparks, independent of the three long return paths.
        if(Scatter==0 && Clock.Ticks%120<89) { Source=last; Scatter=22; }
        Clock.Hit();
    }

    private void Clear()
    {
        Clock=default; Spirit=null; Scatter=remote=coast=0; ascending=false;
    }
    public override void UpdateDead() => Clear();
    public override void OnEnterWorld() { Clear(); sent=0; }
    public override void PostUpdate()
    {
        var z=Player.GetModPlayer<ZenithPlayer>();
        if (!Player.active || Player.dead || !z.Full) { Clear(); Sync(); return; }
        if (Scatter>0) Scatter--;
        // Only scan the projectile pool when first locating an existing head.
        if (Spirit==null || !Spirit.Projectile.active || Spirit.Projectile.ModProjectile!=Spirit) {
            Spirit=null;
            if (Player.ownedProjectileCounts[ModContent.ProjectileType<ZenithDragon>()]>0 ||
                Clock.Ticks>=StardustClock.Total-1 || (Main.GameUpdateCount+(uint)Player.whoAmI)%12==0)
                Spirit=ZenithDragon.FindZenithDragonHeadOfOwner(Player.whoAmI);
        }
        if (Main.netMode==NetmodeID.MultiplayerClient) {
            if (Spirit!=null) remote=0;
            else if (coast>0) { coast--; remote=Math.Clamp(remote+(ascending ? 1 : -2),0,360); }
            return;
        }
        // Neither a whip swing nor changing items counts as combat. The
        // independent quiet clock starts once the head can pursue enemies.
        bool enemy=Age<ZenithDragon.Emergence || Spirit.HasEnemy(Player,Clock.Quiet+1>=StardustClock.Peace);
        bool advance=Clock.Step(StarCycle.Specialist(Player.HeldItem),Spirit!=null,enemy);
        if (Clock.Rising && Clock.Ticks%120==90) Source=last;
        if (advance && Spirit!=null) Spirit.Retire();
        else if (advance && ZenithStrike.RoomForShot()) {
            int damage=BaseDamage(Player);
            int index=Projectile.NewProjectile(Player.GetSource_Misc("ProjectZenith.StarRite"),
                CelestialRig.DragonGate(Player),Vector2.Zero,ModContent.ProjectileType<ZenithDragon>(),
                damage,2f,Player.whoAmI);
            if ((uint)index<Main.maxProjectiles && Main.projectile[index].ModProjectile is ZenithDragon soul) {
                Spirit=soul;
                Clock=default;
                soul.Projectile.originalDamage=Tuning.Gear.DragonPower;
                soul.SyncHead();
            }
        }
        Sync();
    }

    internal static int BaseDamage(Player p) =>
        Math.Max(1,(int)p.GetTotalDamage(DamageClass.Summon).ApplyTo(Tuning.Gear.DragonPower));
    public override void SyncPlayer(int toWho,int fromWho,bool newPlayer) => Sync(toWho);
    private void Sync(int to=-1)
    {
        if (Main.netMode!=NetmodeID.Server) return;
        int n=Clock.Ticks;
        int stamp=Clock.Rising ? n : -n;
        if (to<0 && (sent==stamp || (Math.Abs(stamp-sent)<12 && n!=0 && n%120!=90 && n%120!=0))) return;
        if (to<0) sent=stamp;
        var packet=Mod.GetPacket();
        packet.Write((byte)15); packet.Write((byte)Player.whoAmI); packet.Write((short)stamp);
        packet.Write(Source.X); packet.Write(Source.Y); packet.Write((byte)Scatter);
        packet.Send(to);
    }
    internal static void Receive(BinaryReader r)
    {
        int id=r.ReadByte(),stamp=r.ReadInt16();
        Vector2 pos=new(r.ReadSingle(),r.ReadSingle());
        int spark=r.ReadByte();
        if (id>=Main.maxPlayers || !float.IsFinite(pos.LengthSquared()) || Math.Abs(stamp)>360) return;
        var z=Main.player[id].GetModPlayer<StarRite>();
        z.remote=Math.Abs(stamp); z.ascending=stamp>0; z.coast=12; z.Source=pos; z.Scatter=Math.Min(22,spark);
    }
}
