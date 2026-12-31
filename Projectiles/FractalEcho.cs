using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using ProjectZenith.Common;

namespace ProjectZenith.Projectiles;

public sealed class FractalEcho : ModProjectile
{
    public override string Texture => "ProjectZenith/Art/Unbound";
    private int Step => ZenithMotion.EchoSteps - Projectile.timeLeft;
    private bool Crossing => Math.Abs(Projectile.ai[1])==3;
    private bool Stealth => Math.Abs(Projectile.ai[1])>=2 && Empyrean.Available;
    private int Direction => Projectile.ai[1] < 0 ? -1 : 1;
    private int Pose => Math.Clamp((int)Projectile.ai[2], 0, 16777215);
    private int Variant => Pose % 60 / 4;
    private EchoSource Kind => (EchoSource)(Pose / 60 % 8);
    internal bool Dedicated => Kind==EchoSource.Zenith;
    private bool started;
    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.DontAttachHideToAlpha[Type] = true;
        ProjectileID.Sets.DrawScreenCheckFluff[Type] = 520;
    }

    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 60;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Melee;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.penetrate = -1;
        Projectile.extraUpdates = 1;
        Projectile.timeLeft = ZenithMotion.EchoSteps;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
        Projectile.noEnchantmentVisuals = true;
        Projectile.hide = true;
    }
    public override bool ShouldUpdatePosition() => false;
    public override void AI()
    {
        if ((uint)Projectile.owner >= Main.maxPlayers) { Projectile.Kill(); return; }
        Player owner = Main.player[Projectile.owner];
        var p = owner.GetModPlayer<ZenithPlayer>();
        if (!owner.active || owner.dead || !p.Full) { Projectile.Kill(); return; }
        if (!started) {
            started = true;
            if (Dedicated) owner.GetModPlayer<SwordTrace>().Golden();
            int aim = (int)Projectile.ai[0]-1;
            if (Kind != EchoSource.Return && (uint)aim < Main.maxNPCs) p.Focus.Observe(owner,Main.npc[aim]);
            if (Kind == EchoSource.Return || Crossing) Projectile.timeLeft += 16;
            if (Kind != EchoSource.Return && !Crossing && !Main.dedServ) {
                if (!p.Volley.Flight.Active && (Kind != EchoSource.Zenith || p.Motion.Departure < 10))
                    p.Motion.Launch(Projectile.owner, Kind == EchoSource.Blade || Stealth);
                if (Kind == EchoSource.Zenith) p.Glow = ZenithMotion.ParryTicks;
            }
            Projectile.DamageType = CombatAffinity.Decode(Pose / 60);
        }
        int slot = (int)Projectile.ai[0] - 1;
        if ((uint)slot < Main.maxNPCs) {
            NPC target = Main.npc[slot];
            float range = CombatAffinity.Of(Projectile.DamageType) == Affinity.Empyrean
                ? Empyrean.LockRange(Stealth) : 1200f;
            if (!target.active || range <= 0 || target.DistanceSQ(owner.Center) > range * range ||
                target.DistanceSQ(Projectile.Center) > 180f * 180f) { Projectile.Kill(); return; }
            // Lead on entry, then converge before the collision window.
            var lead = target.velocity * Math.Clamp((24 - Step) * .5f, 0f, 15f);
            if (lead.LengthSquared() > 96 * 96) lead = lead.SafeNormalize(Vector2.Zero) * 96;
            Projectile.Center = target.Center + lead;
        }
    }
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (damageDone>0 && (uint)Projectile.owner<Main.maxPlayers && CanHitNPC(target)!=false)
            PressureContact.Hit(Main.player[Projectile.owner],target,false,Family);
    }

    public override bool? CanDamage() => Projectile.ai[0] > 0 && Step >= 24 && Step <= 36 ? null : false;
    public override bool? CanHitNPC(NPC target) => target.whoAmI == (int)Projectile.ai[0] - 1 ? null : false;
    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (CanDamage() == false) return false;
        var cut = ZenithMotion.Sweep(Step, Variant);
        var flip = new Vector2(Direction, 1);
        float dist = 0;
        return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(),
            Projectile.Center + cut.Grip * flip, Projectile.Center + cut.Tip * flip, 7, ref dist);
    }
    public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs,
        List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI) => overPlayers.Add(index);

    internal byte Look;
    internal Affinity Family;
    public override void SendExtraAI(System.IO.BinaryWriter w){ w.Write(Look); w.Write((byte)Family); }
    public override void ReceiveExtraAI(System.IO.BinaryReader r) {
        Family=Affinity.Unknown;
        byte b=r.ReadByte(); byte f=r.ReadByte(); if(f<=(byte)Affinity.Empyrean)Family=(Affinity)f;
        Look=b is 3 or 4 or 5 or 6 or 13?b:(byte)0;
    }
    public override bool PreDraw(ref Color lightColor)
    {
        if((uint)Projectile.owner>=Main.maxPlayers)return false;
        using var scope=new Ascent.Scope(Main.player[Projectile.owner]);
        float opacity=OpacityLink.Shot(Projectile);
        if(opacity<=0)return false;
        bool awake=Kind is EchoSource.Zenith or EchoSource.Blade or EchoSource.Return;
        if (VortexDisplay.CurrentDetail==EffectDetail.Full) {
            bool hidden = Main.LocalPlayer.GetModPlayer<ZenithPlayer>().Hidden;
            bool volley = Kind == EchoSource.Zenith || Main.player[Projectile.owner].ownedProjectileCounts[Type] > 4;
            CelestialArt.Rig.Echo(Step,Variant,Direction,Pose%4,hidden,awake,volley,unbound:Kind==EchoSource.Zenith);
        } else {
            CelestialArt.Rig.EchoBlade(Step,Variant,Direction,awake);
        }
        CelestialArt.Emit(Projectile.Center - Main.screenPosition,opacity:opacity,wingOpacity:opacity,echoLook:Look);
        return false;
    }
}
