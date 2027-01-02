using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

public sealed partial class ZenithGod {
    // Every scheduled cast receives an independent head. The ordinal
    // only separates flight paths and re-entry after a shared pause.
    internal ushort WyrmOrder;
    internal void RestoreFlight(CrownWyrm head){
        if(!Live||Curtain||!head.Belongs(this)||!DuelField.InReach(NPC.target,NPC.Center))return;
        // At the projectile cap wait for a free slot. Rebuilding an erased
        // flight must never evict another projectile and start a cascade.
        for(int i=0;i<Main.maxProjectiles;i++)if(!Main.projectile[i].active){
            Spawn(GodShot.Dragon,head.NPC.Center,Vector2.Zero,NPC.target,repair:head);
            return;
        }
    }
    internal Vector2 WyrmAim(Player p)=>Intercept(p,8+Phase,96+Phase*8);
    internal bool WyrmRest=>Terminal||Curtain||Move is GodMove.Arrival or GodMove.Veil||Sheltered||Quiet;
}

// One killable head owns the health pool. A paired projectile handles the
// existing articulated body, precise jaw contact and player immunity channel.
public sealed class CrownWyrm:ModNPC {
    public override string Texture=>"ProjectZenith/Remnant/TrialDragon";
    public override void SetStaticDefaults(){
        NPCID.Sets.NPCBestiaryDrawOffset.Add(Type,new NPCID.Sets.NPCBestiaryDrawModifiers{Hide=true});
    }
    public override void SetDefaults(){
        NPC.width=94;NPC.height=80;NPC.aiStyle=-1;NPC.lifeMax=69000;
        NPC.npcSlots=0;NPC.knockBackResist=0;NPC.damage=0;NPC.value=0;
        NPC.noGravity=NPC.noTileCollide=NPC.netAlways=NPC.lavaImmune=true;
        NPC.HitSound=SoundID.NPCHit4;NPC.DeathSound=SoundID.NPCDeath6;
        battle=0;slot=-1;
    }
    private uint battle;
    private int slot=-1;
    internal bool Belongs(ZenithGod a)=>NPC.active&&NPC.life>0&&NPC.ModNPC==this&&
        Main.npc[NPC.whoAmI]==NPC&&battle==a.Battle&&NPC.ai[1]==a.NPC.whoAmI;
    internal static bool Attach(ZenithGod owner,GodStrike g,CrownWyrm head){
        var shot=g.Projectile;
        bool fresh=head==null;
        if(fresh){
            int id=NPC.NewNPC(owner.NPC.GetSource_FromAI(),(int)shot.Center.X,(int)shot.Center.Y,
                ModContent.NPCType<CrownWyrm>(),0,shot.identity,owner.NPC.whoAmI,shot.owner,0,owner.NPC.target);
            if((uint)id>=Main.maxNPCs||Main.npc[id].ModNPC is not CrownWyrm a){shot.Kill();return false;}
            head=a;head.battle=owner.Battle;
            var n=head.NPC;n.ai[3]=owner.WyrmOrder++;
            n.life=n.lifeMax=owner.WyrmLife;
            n.defense=n.defDefense=TrialScale.DragonDefense(8,owner.NPC.defDefense,owner.Mode);
        }
        head.slot=shot.whoAmI;g.BindWyrm(head);
        head.NPC.ai[0]=shot.identity;head.NPC.ai[2]=shot.owner;
        head.NPC.Center=shot.Center;head.NPC.netUpdate=true;
        head.Trace(fresh?"spawn":"restore");
        return true;
    }
    private void Trace(string action)=>Mod.Logger.Debug($"[PZ wyrm] {action} battle={battle} head={NPC.whoAmI} summon={NPC.ai[3]} hp={NPC.life}/{NPC.lifeMax}");
    public override void SendExtraAI(BinaryWriter w){w.Write(battle);w.Write(NPC.lifeMax);w.Write(NPC.life);w.Write(NPC.defDefense);}
    public override void ReceiveExtraAI(BinaryReader r){battle=r.ReadUInt32();NPC.lifeMax=r.ReadInt32();NPC.life=r.ReadInt32();NPC.defense=NPC.defDefense=r.ReadInt32();}
    private bool Matches(Projectile q,ZenithGod a)=>q.active&&q.identity==NPC.ai[0]&&q.owner==NPC.ai[2]&&
        q.ModProjectile is GodStrike g&&g.Style==GodShot.Dragon&&g.Belongs(a)&&(!SoulWorld.Host||g.WyrmHead==this);
    internal Projectile Shot(ZenithGod a){
        if((uint)slot<Main.maxProjectiles&&Matches(Main.projectile[slot],a))return Main.projectile[slot];
        // A client may receive the projectile and the NPC in either order.
        foreach(var q in Main.ActiveProjectiles)
            if(Matches(q,a)){slot=q.whoAmI;return q;}
        return null;
    }
    internal void Gate(int phase)=>Trace("gate phase="+phase);
    internal void Withdraw(){
        if(!SoulWorld.Host||!NPC.active)return;
        Trace("withdraw");NPC.active=false;
        if(Main.netMode==NetmodeID.Server)NetMessage.SendData(MessageID.SyncNPC,-1,-1,null,NPC.whoAmI);
    }
    public override bool CheckActive()=>false;
    public override void AI(){
        NPC.damage=0;
        if(ZenithGod.Active is not ZenithGod a||!a.Live||!Belongs(a)){Withdraw();return;}
        NPC.timeLeft=600;
        var q=Shot(a);
        if(q!=null){
            NPC.Center=q.Center;NPC.target=(int)q.ai[2];
            if(((GodStrike)q.ModProjectile).BodyActive(a))NPC.damage=a.Impact;
            return;
        }
        // Other mods may delete hostile projectiles. Repair the visual with
        // a full new warning, without spawning a second NPC or healing it.
        if(SoulWorld.Host)a.RestoreFlight(this);
    }
    public override bool PreKill(){
        if(SoulWorld.Host){
            Trace("killed");
            if(ZenithGod.Active is ZenithGod a&&a.Battle==battle&&a.NPC.whoAmI==NPC.ai[1])Shot(a)?.Kill();
        }
        return false;
    }
    public override bool CanHitPlayer(Player p,ref int cooldownSlot){
        if(NPC.damage<=0||ZenithGod.Active is not ZenithGod a||!Belongs(a)||!a.Live||a.WyrmRest||
            !DuelField.InReach(p.whoAmI,a.NPC.Center)||!DuelField.Inside(p.Center))return false;
        cooldownSlot=ImmunityCooldownID.Bosses;
        return true;
    }
    public override bool ModifyCollisionData(Rectangle victimHitbox,ref int immunityCooldownSlot,
        ref MultipliableFloat damageMultiplier,ref Rectangle npcHitbox){
        npcHitbox=Rectangle.Empty;
        if(NPC.damage<=0||ZenithGod.Active is not ZenithGod a||!Belongs(a)||
            Shot(a)?.ModProjectile is not GodStrike g)return false;
        var part=g.Contact(a,victimHitbox);
        return DragonContact.Resolve(part,8,a.Tier,a.Mode,TrialScale.Head(8,a.Tier,a.Mode,a.Touch),
            NPC.damage,a.Anger,victimHitbox,ref immunityCooldownSlot,ref damageMultiplier,ref npcHitbox);
    }
    public override bool CanHitNPC(NPC other)=>false;
    public override bool? CanBeHitByProjectile(Projectile q)=>DuelField.InReach(q.owner,ZenithGod.Active?.NPC.Center??NPC.Center)&&DuelField.Inside(q.Center)?null:false;
    public override bool? CanBeHitByItem(Player p,Item i)=>DuelField.InReach(p.whoAmI,ZenithGod.Active?.NPC.Center??NPC.Center)?null:false;
    public override bool PreDraw(SpriteBatch b,Vector2 screenPos,Color c)=>false;
}
