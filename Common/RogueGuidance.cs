using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.DataStructures;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ProjectZenith.Common;

// Bind primary shots to a throw. Child effects, accessory procs and damage
// from a collapse never inherit these privileges.
public sealed class RogueGuidance : GlobalProjectile
{
    public override bool InstancePerEntity => true;
    public override bool IsLoadingEnabled(Mod mod) => ModLoader.HasMod("CalamityMod");
    internal ThrowGroup Group;
    int age, target=-1;
    float turn;
    bool inspected;
    internal static bool Direct(Projectile p) => Empyrean.Available && p.friendly && !p.hostile && p.damage>0 &&
        !p.npcProj && !p.trap && !p.minion && !p.sentry && p.ModProjectile?.Mod.Name!="ProjectZenith" &&
        !ProjectileID.Sets.MinionShot[p.type] && !ProjectileID.Sets.SentryShot[p.type] &&
        p.CountsAsClass(Empyrean.Rogue);
    // Native seekers already steer or return to their owner. Leave their AI
    // intact, including submunitions with custom acquisition or orbit logic.
    static bool Native(string key) => key is
        "CelestusProj" or "SupernovaBomb" or "NanoblackMain" or "CelestialReaperProjectile" or
        "CosmicKunaiProj" or "DimensionTearingDiskProjectile" or "FrostyFlareProj" or
        "GraveGrimreaverProjectile" or "GodsParanoiaProj" or "DeepWounderProjectile" or
        "Crushax" or "LunarKunaiProj" or "SeraphimDagger" or "TalonLargeProj" or
        "SealedSingularityProjectile" or "IceStarProjectile" or "TimeBoltKnife" or
        "MalachiteStealth" or "RefractionRotorProjectile" or "ExecutionersBladeProj" or
        "ShatteredDawnKnife" or "RadiantStarKnife" or "ReaperProjectile" or "RegulusRiotProj" or
        "HydrothermicFlareRogue" or "StellarKnifeProj" or "SkyfinNuke" or "VeneratedKnife" or
        "ValedictionBoomerang" or "WrathwingSpear" or "ScourgeoftheDesertProj" or "SpearofDestinyProjectile";
    public static float Factor(Projectile p)
    {
        if (p.aiStyle==7 || p.minion || p.sentry || !p.friendly || p.hostile ||
            p.ModProjectile!=null && p.ModProjectile.Mod.Name!="CalamityMod") return 0;
        string name=p.ModProjectile?.Name ?? "";
        if (Native(name) ||
            name.Contains("Holdout") || name.Contains("Held") || name.Contains("Controller") ||
            name.Contains("Mine") || name.Contains("Blast") || name.Contains("Explosion") ||
            name.Contains("Homing") || name.Contains("Nanoblack") || name.Contains("Turret") ||
            name.Contains("Beam") || name.Contains("Tether")) return 0;
        return p.aiStyle==16 || name.Contains("Bomb") || name.Contains("Grenade") ? .35f :
               p.aiStyle==3 || name.Contains("Boomerang") ? .6f : 1f;
    }
    public override void OnSpawn(Projectile p,IEntitySource source)
    {
        if ((uint)p.owner>=Main.maxPlayers || !Empyrean.Available) return;
        var owner=Main.player[p.owner];
        if (!owner.active || owner.dead || !owner.GetModPlayer<ZenithPlayer>().Full) return;
        var data=owner.GetModPlayer<EmpyreanPlayer>();
        if (!data.Local) return;
        if (source is EntitySource_ItemUse use && use.Entity==owner && use.Context!=StarCycle.Source &&
            use.Item.type==owner.HeldItem.type && Empyrean.Launched(use.Item)) {
            if (data.Group==null || data.Group.Weapon!=use.Item.type) data.Start(use.Item);
            Group=data.Group;
        } else if (source is EntitySource_Parent par && par.Entity is Projectile parent && parent.owner==p.owner &&
            parent.ModProjectile?.Name=="SupernovaHoldout" && p.ModProjectile?.Name=="SupernovaBomb" &&
            parent.TryGetGlobalProjectile<RogueGuidance>(out var controller)) Group=controller.Group;
        if (Group==null || !Direct(p)) return;
        if (!Group.Echo) (Group.Pellets??=new()).Add(p);
        p.netUpdate=true;
    }
    void Resolve(Projectile p)
    {
        if (inspected || Group==null || !Direct(p)) return;
        inspected=true;
        var owner=Main.player[p.owner];
        if (owner.heldProj==p.whoAmI || p.ModProjectile?.Name.Contains("Holdout")==true) return;
        var state=owner.GetModPlayer<EmpyreanPlayer>();
        // Only the owner of an unconfirmed throw needs the Calamity call.
        // A scatter weapon may flag its central shot after spawning the rest.
        var pellets=Group.Pellets;
        Group.Pellets=null;
        if (!Group.Echo && state.Local) {
            bool stealth=Empyrean.Strike(p);
            if (!stealth && pellets!=null) {
                foreach (var q in pellets)
                    if (q!=p && q.active && q.owner==p.owner && q.TryGetGlobalProjectile<RogueGuidance>(out var other) &&
                        ReferenceEquals(other.Group,Group) && Empyrean.Strike(q)) { stealth=true; break; }
            }
            state.Confirm(Group,stealth);
            p.netUpdate=true;
        }
        target=Group.Lock;
        turn=p.ModProjectile?.ShouldUpdatePosition()==false?0:Factor(p);
    }
    public override bool PreAI(Projectile p)
    {
        if (Group!=null && !inspected) Resolve(p);
        return true;
    }
    public override void PostAI(Projectile p)
    {
        if (Group==null || turn<=0 || p.numUpdates!=0) return;
        Player owner=Main.player[p.owner];
        var state=owner.GetModPlayer<EmpyreanPlayer>();
        if (!state.Guidance) { turn=0; return; }
        bool enhanced=Group.Charged;
        if (++age>(enhanced?150:90) || owner.dead || !owner.active ||
            !owner.GetModPlayer<ZenithPlayer>().Full || owner.heldProj==p.whoAmI ||
            (p.aiStyle==3 || p.ModProjectile?.Name.Contains("Boomerang")==true) && p.ai[0]!=0) {
            turn=0; return;
        }
        if (age<=(enhanced?3:6) || p.velocity.LengthSquared()<.01f) return;
        int chosen=state.Selected(enhanced);
        if (chosen>=0) target=chosen;
        if (!Empyrean.Valid(owner,target,Empyrean.LockRange(enhanced))) {
            if ((age-1)%6!=0 && age!=4) return;
            target=Empyrean.Pick(owner,Group.Aim,enhanced,p.tileCollide);
            if (target<0) return;
        }
        NPC n=Main.npc[target];
        if (p.tileCollide && !Collision.CanHitLine(p.Center,1,1,n.position,n.width,n.height)) return;
        Vector2 delta=Empyrean.Lead(p.Center,n,p.velocity.Length()*p.MaxUpdates)-p.Center;
        if (Vector2.Dot(delta,p.velocity)<0 && (p.aiStyle==3 || turn<1f)) return;
        p.velocity=Empyrean.Bend(p.velocity,delta,enhanced,turn);
    }
    public override void OnHitNPC(Projectile p,NPC victim,NPC.HitInfo hit,int damageDone)
    {
        if (Group==null || damageDone<=0 || !Direct(p)) return;
        Resolve(p);
        if (!Group.Echo) return;
        var data=Main.player[p.owner].GetModPlayer<EmpyreanPlayer>();
        if (data.Local) data.Hit(Group,p,victim);
    }
    public override void SendExtraAI(Projectile p,BitWriter bits,BinaryWriter w)
    {
        bool link=Group!=null && Direct(p);
        bits.WriteBit(link);
        if (!link) return;
        bits.WriteBit(Group.Echo);
        bits.WriteBit(Group.Charged);
        w.Write(Group.Sequence); w.Write(Group.Weapon); w.Write((short)Group.Lock);
        w.Write(Group.Aim.X); w.Write(Group.Aim.Y);
    }
    public override void ReceiveExtraAI(Projectile p,BitReader bits,BinaryReader r)
    {
        if (!bits.ReadBit()) return;
        bool resolved=bits.ReadBit(),charged=bits.ReadBit();
        ushort seq=r.ReadUInt16(); int weapon=r.ReadInt32(), id=r.ReadInt16();
        var aim=new Vector2(r.ReadSingle(),r.ReadSingle());
        if ((uint)p.owner>=Main.maxPlayers || seq==0 || !Direct(p) || !float.IsFinite(aim.LengthSquared())) return;
        var owner=Main.player[p.owner];
        var data=owner.GetModPlayer<EmpyreanPlayer>();
        if (data.Local || aim.Distance(owner.Center)>6000) return;
        if (Group==null) {
            Group=data.StartRemote(weapon,seq);
            if (Group==null) return;
            Group.Aim=aim;
            Group.Lock=data.Guidance && Empyrean.Valid(owner,id,Empyrean.LockRange(charged))?id:-1;
        }
        if (!resolved || Group.Echo || Group.Sequence!=seq || Group.Weapon!=weapon ||
            p.ModProjectile?.Name.Contains("Holdout")==true) return;
        data.ConfirmRemote(Group,p,charged);
    }
}
