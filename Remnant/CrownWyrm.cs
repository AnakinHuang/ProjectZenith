using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

// The displayed head is part of the 51-link attack. Give it one damageable
// NPC only. Killing it ends that charge, never the independently cast whip.
public sealed class CrownWyrm:ModNPC {
    public override string Texture=>"ProjectZenith/Remnant/TrialDragon";
    public override void SetStaticDefaults(){
        NPCID.Sets.NPCBestiaryDrawOffset.Add(Type,new NPCID.Sets.NPCBestiaryDrawModifiers{Hide=true});
    }
    public override void SetDefaults(){
        NPC.width=94;NPC.height=80;NPC.aiStyle=-1;NPC.lifeMax=69000; // Attach replaces the standalone base before combat.
        NPC.npcSlots=0;NPC.knockBackResist=0;NPC.damage=0;NPC.value=0;
        NPC.noGravity=NPC.noTileCollide=NPC.netAlways=NPC.lavaImmune=true;
        NPC.HitSound=SoundID.NPCHit4;NPC.DeathSound=SoundID.NPCDeath6;
    }
    private uint battle;
    internal static void Attach(ZenithGod owner,GodStrike g){
        if(!SoulWorld.Host)return;
        var shot=g.Projectile;
        int id=NPC.NewNPC(owner.NPC.GetSource_FromAI(),(int)shot.Center.X,(int)shot.Center.Y,
            ModContent.NPCType<CrownWyrm>(),0,shot.identity,owner.NPC.whoAmI,shot.owner,0,owner.NPC.target);
        if((uint)id>=Main.maxNPCs||Main.npc[id].ModNPC is not CrownWyrm a){shot.Kill();return;}
        var n=a.NPC;a.battle=owner.Battle;n.Center=shot.Center;
        n.life=n.lifeMax=owner.WyrmLife;
        n.defense=n.defDefense=TrialScale.DragonDefense(8,owner.NPC.defDefense,owner.Mode);n.netUpdate=true;
    }
    public override void SendExtraAI(BinaryWriter w){w.Write(battle);w.Write(NPC.lifeMax);w.Write(NPC.life);w.Write(NPC.defDefense);}
    public override void ReceiveExtraAI(BinaryReader r){battle=r.ReadUInt32();NPC.lifeMax=r.ReadInt32();NPC.life=r.ReadInt32();NPC.defense=NPC.defDefense=r.ReadInt32();}
    private Projectile Shot(){
        if(ZenithGod.Active is not ZenithGod a||battle!=a.Battle||NPC.ai[1]!=a.NPC.whoAmI)return null;
        foreach(var q in Main.ActiveProjectiles)
            if(q.identity==NPC.ai[0]&&q.owner==NPC.ai[2]&&q.ModProjectile is GodStrike g&&g.Style==GodShot.Dragon&&g.Belongs(a))return q;
        return null;
    }
    public override void AI(){
        var q=Shot();
        if(q!=null){NPC.Center=q.Center;NPC.timeLeft=300;return;}
        if(!SoulWorld.Host)return;
        NPC.active=false;
        if(Main.netMode==NetmodeID.Server)NetMessage.SendData(MessageID.SyncNPC,-1,-1,null,NPC.whoAmI);
    }
    public override bool PreKill(){if(SoulWorld.Host)Shot()?.Kill();return false;}
    public override bool CanHitPlayer(Player p,ref int cooldownSlot)=>false;
    public override bool CanHitNPC(NPC other)=>false;
    public override bool? CanBeHitByProjectile(Projectile q)=>DuelField.InReach(q.owner,ZenithGod.Active?.NPC.Center??NPC.Center)&&DuelField.Inside(q.Center)?null:false;
    public override bool? CanBeHitByItem(Player p,Item i)=>DuelField.InReach(p.whoAmI,ZenithGod.Active?.NPC.Center??NPC.Center)?null:false;
    public override bool PreDraw(SpriteBatch b,Vector2 screenPos,Color c)=>false;
}
