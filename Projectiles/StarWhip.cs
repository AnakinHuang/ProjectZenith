using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using ProjectZenith.Common;

namespace ProjectZenith.Projectiles;

// Keep vanilla projectile identity, tag application, falloff, crit handling,
// Dark Harvest and local immunity. The ghost supplies only a separate
// clock, articulated arm and collision points. Never borrow Player.HeldItem,
// itemAnimationMax or heldProj from a cast, sword swing or manual whip.
public sealed class StarWhip : GlobalProjectile
{
    public override bool InstancePerEntity => true;
    public override bool AppliesToEntity(Projectile projectile, bool lateInstantiation) =>
        StarCycle.ItemForShot(projectile.type) != 0;
    public bool Issued { get; private set; }
    public Vector2 Fist {get;private set;}
    private bool cracked, observed;
    private int focus = -1;

    public override void OnSpawn(Projectile p, IEntitySource source)
    {
        if (source is EntitySource_ItemUse s && s.Context == StarCycle.Source &&
            s.Item.type == StarCycle.ItemForShot(p.type) && s.Entity is Player owner && owner.whoAmI == p.owner) {
            focus = owner.GetModPlayer<ZenithPlayer>().Whips.AimSlot;
            Bind(p);
        }
    }
    private void Bind(Projectile p)
    {
        if (!float.IsFinite(p.ai[0]) || !float.IsFinite(p.ai[1]) || !float.IsFinite(p.ai[2]) ||
            p.ai[1] < 3 || p.ai[1] > 180 || p.ai[2] < 1 || p.ai[2] > 4096) return;
        Issued=true;
        // Vanilla style 165 would mark each struck enemy as the player's
        // manually designated target. Preserve the player's chosen target.
        p.aiStyle=-1;
        p.hide=false;
        p.timeLeft=(int)p.ai[1]*p.MaxUpdates+2;
    }
    public override void SendExtraAI(Projectile p, BitWriter bits, BinaryWriter writer) {
        bits.WriteBit(Issued);
        if (Issued) for(int bit=0;bit<8;bit++) bits.WriteBit(((focus+1)&(1<<bit))!=0);
    }
    public override void ReceiveExtraAI(Projectile p, BitReader bits, BinaryReader reader) {
        if (!bits.ReadBit()) return;
        int slot = 0;
        for(int bit=0;bit<8;bit++) if(bits.ReadBit()) slot |= 1<<bit;
        focus = slot <= Main.maxNPCs ? slot-1 : -1;
        Bind(p);
    }
    // Vanilla CutTiles rewrites the collision points from the held item.
    // A background lash should not cut plants along that unrelated path.
    public override bool? CanCutTiles(Projectile p) => Issued ? false : null;
    public override bool ShouldUpdatePosition(Projectile p) => !Issued;
    public override bool PreDraw(Projectile p,ref Color lightColor) {
        if (!Issued) return true;
        NativeLash.Draw(p);
        return false;
    }
    public override bool CanHitPvp(Projectile p, Player target) => !Issued;
    public override bool? CanHitNPC(Projectile p, NPC n) => Issued &&
        (p.owner != Main.myPlayer || n.friendly || n.dontTakeDamage) ? false : null;

    public override bool PreAI(Projectile p) {
        if (!Issued) return true;
        if ((uint)p.owner>=Main.maxPlayers) {p.Kill();return false;}
        var owner=Main.player[p.owner];
        var state=owner.GetModPlayer<ZenithPlayer>();
        float total=p.ai[1]*p.MaxUpdates;
        if (!owner.active || owner.dead || !state.Full || owner.CCed || owner.noItems ||
            ++p.ai[0]>=total || p.ai[0]<0 || !float.IsFinite(p.velocity.LengthSquared())) {
            p.Kill();return false;
        }
        if (!observed && (uint)focus < Main.maxNPCs) {
            observed=true;
            state.Focus.Observe(owner,Main.npc[focus],true);
        }
        float phase=p.ai[0]/total;
        int dir=owner.direction, g=(int)owner.gravDir;
        var axis=p.velocity.SafeNormalize(Vector2.UnitX*dir);
        var pose=new StarSwing(p.type,phase,axis);
        Fist=pose.Hand(StarSwing.Anchor(owner),dir,g,state.Motion.Run)+owner.Center;
        p.spriteDirection=pose.Side(dir);
        p.rotation=axis.ToRotation()+MathHelper.PiOver2;
        var points=p.WhipPointsForCollision;
        points.Clear();
        Projectile.FillWhipControlPoints(p,points);
        p.Center=points[^1];
        state.Whips.Present(p,pose);
        if (!Main.dedServ) {
            if (!cracked && phase>=.5f) {
                cracked=true;
                state.Motion.Stardust.Request(owner,owner.HeldItem);
                SoundEngine.PlaySound(SoundID.Item153 with { Volume=.48f, MaxInstances=2 },p.Center);
            }
        }
        return false;
    }

    public override bool? Colliding(Projectile p, Rectangle projHitbox, Rectangle targetHitbox) {
        if (!Issued) return null;
        var pts=p.WhipPointsForCollision;
        if (p.ai[0] < p.ai[1]*p.MaxUpdates*.18f) return false;
        var box=new Rectangle(0,0,p.width,p.height);
        for(int i=0;i<pts.Count;i++){
            box.X=(int)pts[i].X-box.Width/2;
            box.Y=(int)pts[i].Y-box.Height/2;
            if (box.Intersects(targetHitbox))return true;
            if(i>0){
                float at=0;
                if (Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(),targetHitbox.Size(),
                    pts[i-1],pts[i],p.width,ref at))return true;
            }
        }
        return false;
    }
}
