using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

// Cosmetic only. Never write the guard clock, ward counters, dash pose,
// invulnerability, weapons, blade charge, or player movement from a hit.
public struct SolarResponse
{
    public const int Lifetime=54, Interval=180;
    public int Left { get; private set; }
    public int Delay { get; private set; }
    private float carry;
    public int Frame => (Left*ZenithMotion.ParryTicks+Lifetime-1)/Lifetime;
    public float Heat => CelestialRig.BlockHeat(Frame);
    internal readonly float Handoff(int guard) => guard>ZenithMotion.ParryTicks-7 ? carry : 0;

    internal bool Start(bool busy,bool remote=false)
    {
        if (busy || Left!=0 || Delay>(remote ? 12 : 0)) return false;
        Left=Lifetime;
        Delay=Interval;
        return true;
    }
    internal void Interrupt(bool guard=false)
    {
        // A real action takes the palette from the current attack frame.
        // The interrupted flourish is never queued behind the action.
        carry=guard ? Heat : 0;
        Left=0;
        Delay=Math.Max(Delay,45);
    }

    internal void Tick(bool worn,bool busy)
    {
        if (!worn) { this=default;return; }
        if (Delay>0) Delay--;
        if (Left>0) Left--;
        if (busy) { Left=0;Delay=Math.Max(Delay,45); }
        else carry=0;
    }

    private static bool Melee(Player p) =>
        ZenithStrike.Classify(p.HeldItem) is EchoSource.Blade or EchoSource.Zenith;

    internal static void Hit(ZenithPlayer z,NPC victim,Projectile shot=null)
    {
        Player p=z.Player;
        if (p.whoAmI!=Main.myPlayer || !p.active || !z.Full || p.dead || z.Sun.Delay>0 ||
            !CombatContact.Valid(victim) || !Melee(p)) return;
        if (shot!=null && (!WeaponOrigin.Matches(p.HeldItem,shot) ||
            !(shot.CountsAsClass(DamageClass.Melee) || shot.type==ProjectileID.FinalFractal ||
              shot.DamageType.Mod?.Name=="CalamityMod" &&
              shot.DamageType.Name is "TrueMeleeDamageClass" or "TrueMeleeNoSpeedDamageClass"))) return;
        if (z.Sun.Start(z.SolarBusy) && Main.netMode==NetmodeID.MultiplayerClient)
            Send(p.whoAmI);
    }

    private static void Send(int owner,int except=-1)
    {
        var packet=ModContent.GetInstance<ZenithMod>().GetPacket();
        packet.Write((byte)17);
        packet.Write((byte)owner);
        packet.Send(-1,except);
    }
    internal static void Receive(int owner,int sender)
    {
        bool server=Main.netMode==NetmodeID.Server;
        if (Main.netMode==NetmodeID.SinglePlayer || (uint)owner>=Main.maxPlayers || owner==Main.myPlayer ||
            (server ? owner!=sender : sender<Main.maxPlayers)) return;
        var p=Main.player[owner];
        if (!p.active || p.dead || !Melee(p)) return;
        var z=p.GetModPlayer<ZenithPlayer>();
        if (z.Full && z.Sun.Start(z.SolarBusy,true) && server) Send(owner,owner);
    }
}
