using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

public partial class TrialAvatar {
    internal int DragonMode=>mode;
    private byte dragonCalls;
    internal int DragonSlot {get;private set;}=-1;
    private void ResetDragon(){dragonCalls=0;DragonSlot=-1;}
    private void WriteDragon(BinaryWriter w){w.Write(dragonCalls);w.Write((short)DragonSlot);}
    private void ReadDragon(BinaryReader r){dragonCalls=r.ReadByte();DragonSlot=r.ReadInt16();}
    private int LastCall=>Math.Max(1,(int)((long)NPC.lifeMax*8/100));
    private bool LastReady=>(!Graded||refinement==3)&&Stage>=5&&(Spent||Recovering)&&(potions&1)!=0&&(dragonCalls&2)==0;
    private TrialDragon Companion=>(uint)DragonSlot<Main.maxNPCs&&Main.npc[DragonSlot] is
        {active:true,ModNPC:TrialDragon d}&&d.Owner==NPC.whoAmI?d:null;
    private void DismissDragon(){
        if(!SoulWorld.Host)return;
        Companion?.Withdraw();
        DragonSlot=-1;
    }
    // One server decision for each milestone. The opener ends at the next
    // action boundary. If it was interrupted by the rite, defer it until
    // recovery. Never put a live charge on top of the revolving beams.
    private void CallDragon(){
        if(Graded&&refinement==0)return;
        if(!SoulWorld.Host||Stage<5||InRite||dragonCalls==3)return;
        if(ritual==0&&NPC.life<=NPC.lifeMax/10)return;
        bool last=LastReady&&NPC.life<=LastCall;
        if(!last&&((dragonCalls&1)!=0||(!Recovering&&!Spent&&Clock<78+Span)))return;
        if(Companion!=null)return;
        int i=TrialDragon.Spawn(this,last);
        if(i<0)return; // no free NPC slot, try again on the next tick
        DragonSlot=i;
        dragonCalls=last?(byte)3:(byte)1;
        NPC.netUpdate=true;
    }
    // A high-damage strike may cross 8% and zero in the very same tick.
    // Guarantee one summon attempt, without making the dragon a kill gate.
    private bool LastChance(){
        if(!LastReady||Companion!=null)return false;
        if(SoulWorld.Host){
            CallDragon();
            if(Companion==null)return false;
        }
        NPC.life=1;
        NPC.netUpdate=true;
        return true;
    }
}

// One damageable head. The visible links share its contact cooldown
// without consuming extra hits from a piercing weapon.
public sealed class TrialDragon:ModNPC {
    internal const int JawWidth=94,JawHeight=80;
    internal const int Aim=78,Launch=Aim+45,Brake=Launch+30,Period=Brake+27;
    internal int Owner=>(int)NPC.ai[0]-1;
    internal int Age=>(int)NPC.ai[1];
    private Vector2 Axis=>NPC.ai[2].ToRotationVector2();
    private bool BoundToFight=>NPC.ai[3]!=0;
    private bool Charging=>Age>=Launch&&Age<Brake;
    private Vector2[] links;
    private byte warm;
    private TrialAvatar Source=>(uint)Owner<Main.maxNPCs&&Main.npc[Owner] is
        {active:true,ModNPC:TrialAvatar a}&&a.DragonSlot==NPC.whoAmI&&!a.InRite&&
        (!BoundToFight||DuelField.Fighting&&DuelField.Boss==Owner)?a:null;

    public override string Texture=>"ProjectZenith/Remnant/TrialDragon";
    public override void SetStaticDefaults(){
        NPCID.Sets.NPCBestiaryDrawOffset.Add(Type,new NPCID.Sets.NPCBestiaryDrawModifiers{Hide=true});
    }
    public override void SetDefaults(){
        links=null;warm=0;
        NPC.width=JawWidth;NPC.height=JawHeight;NPC.aiStyle=-1;
        NPC.lifeMax=80000;NPC.damage=0;NPC.defense=0;
        NPC.noTileCollide=NPC.noGravity=NPC.netAlways=NPC.lavaImmune=true;
        NPC.knockBackResist=0;NPC.value=0;NPC.npcSlots=0;
        NPC.HitSound=SoundID.NPCHit4;NPC.DeathSound=SoundID.NPCDeath6;
    }
    internal static int Spawn(TrialAvatar boss,bool last){
        var n=boss.NPC;
        Vector2 p=n.Center-new Vector2(n.direction*76,74);
        if(DuelField.Bounded)p=DuelField.Clamp(p,DuelField.Bounds,50,44);
        int i=NPC.NewNPC(n.GetSource_FromAI(),(int)p.X,(int)p.Y,ModContent.NPCType<TrialDragon>(),
            0,n.whoAmI+1,0,n.direction<0?MathHelper.Pi:0,DuelField.Fighting?1:0,n.target);
        if((uint)i>=Main.maxNPCs||Main.npc[i] is not {active:true,ModNPC:TrialDragon})return -1;
        var d=Main.npc[i];
        // Life already includes multiplayer, difficulty, armour and mod boosts.
        d.life=d.lifeMax=TrialScale.DragonLife(boss.Stage,n.lifeMax,last,TrialAvatar.Mode(),boss.Tier);
        d.defense=d.defDefense=TrialScale.DragonDefense(boss.Stage,n.defDefense,TrialAvatar.Mode());
        d.Center=p;d.damage=d.defDamage=0;d.netUpdate=true;
        return i;
    }
    public override void SendExtraAI(BinaryWriter w){
        w.Write(NPC.lifeMax);w.Write(NPC.life);w.Write(NPC.defDefense);
        w.Write(warm);w.Write(NPC.rotation);w.Write((byte)(links?.Length??0));
        if(links!=null)foreach(var at in links){var d=at-NPC.Center;w.Write(d.X);w.Write(d.Y);}
    }
    public override void ReceiveExtraAI(BinaryReader r){
        NPC.lifeMax=r.ReadInt32();NPC.life=r.ReadInt32();NPC.defense=NPC.defDefense=r.ReadInt32();
        warm=r.ReadByte();NPC.rotation=r.ReadSingle();int count=r.ReadByte();
        if(count==0)links=null;
        else{
            if(links?.Length!=count)links=new Vector2[count];
            for(int j=0;j<count;j++)links[j]=NPC.Center+new Vector2(r.ReadSingle(),r.ReadSingle());
        }
    }
    internal void Withdraw(){
        if(!SoulWorld.Host)return;
        NPC.damage=0;NPC.active=false;NPC.netUpdate=true;
        if(Main.netMode==NetmodeID.Server)NetMessage.SendData(MessageID.SyncNPC,-1,-1,null,NPC.whoAmI);
    }
    public override bool CheckActive()=>false;
    public override bool CanHitNPC(NPC target)=>false;
    public override bool CanHitPlayer(Player p,ref int cooldownSlot){
        if(NPC.damage<=0||Source is not TrialAvatar a||!DuelField.InReach(p.whoAmI,a.NPC.Center)||!DuelField.Inside(p.Center))return false;
        cooldownSlot=ImmunityCooldownID.Bosses;
        return true;
    }
    public override bool ModifyCollisionData(Rectangle victimHitbox,ref int immunityCooldownSlot,
        ref MultipliableFloat damageMultiplier,ref Rectangle npcHitbox){
        npcHitbox=Rectangle.Empty;
        var a=Source;
        if(a==null||NPC.damage<=0)return false;
        if(Charging&&NPC.Hitbox.Intersects(victimHitbox)){
            immunityCooldownSlot=ImmunityCooldownID.Bosses;npcHitbox=NPC.Hitbox;
            return false;
        }
        var part=warm>=DragonContact.Warmup?DragonContact.Touch(NPC.Center,links,victimHitbox):DragonPart.None;
        return DragonContact.Resolve(part,a.Stage,a.Tier,a.DragonMode,a.DragonHit,NPC.damage,a.Fury,
            victimHitbox,ref immunityCooldownSlot,ref damageMultiplier,ref npcHitbox);
    }
    public override bool? CanBeHitByItem(Player p,Item item)=>DuelField.InReach(p.whoAmI,Source?.NPC.Center??NPC.Center)?null:false;
    public override bool? CanBeHitByProjectile(Projectile q)=>!DuelField.Fighting||
        DuelField.InReach(q.owner,Source?.NPC.Center??NPC.Center)&&DuelField.Inside(q.Center)?null:false;

    private static float Speed(int stage)=>17+stage-5;
    public override void AI(){
        NPC.damage=0;
        var boss=Source;
        // A client may receive the child before the owning NPC update.
        if(boss==null){NPC.velocity=Vector2.Zero;Withdraw();return;}
        NPC.timeLeft=600;
        NPC.target=boss.NPC.target;
        if(!NPC.HasValidTarget||!TrialThreat.InRange(Main.player[NPC.target],boss.NPC.Center)){
            NPC.velocity=Vector2.Zero;NPC.ai[1]=0;warm=0;return;
        }
        var p=Main.player[NPC.target];
        int t=(Age+1)%Period;
        NPC.ai[1]=t;
        if(t<Aim){
            float side=NPC.Center.X>=p.Center.X?1:-1;
            Vector2 goal=p.Center+new Vector2(330*side,-165+36*MathF.Sin(t*.061f));
            if(DuelField.Bounded)goal=DuelField.Clamp(goal,DuelField.Bounds,55,55);
            Vector2 desired=(goal-NPC.Center)*.055f;
            if(desired.LengthSquared()>121)desired=desired.SafeNormalize(Vector2.Zero)*11;
            NPC.velocity=Vector2.Lerp(NPC.velocity,desired,.092f);
            NPC.rotation=NPC.rotation.AngleTowards((p.Center-NPC.Center).ToRotation(),.094f);
        }else if(t<Launch){
            NPC.velocity=Vector2.Zero;
            if(t==Aim){
                NPC.ai[2]=(p.Center-NPC.Center).SafeNormalize(Vector2.UnitY).ToRotation();
                NPC.netUpdate=SoulWorld.Host;
            }
            NPC.rotation=NPC.ai[2];
        }else if(Charging){
            NPC.velocity=Axis*DuelField.Limit(NPC.Center,Axis,Speed(boss.Stage)*boss.Fury,50);
            NPC.rotation=NPC.ai[2];
            NPC.damage=boss.Strike(boss.DragonHit);
            if(t==Launch)NPC.netUpdate=SoulWorld.Host;
        }else NPC.velocity*=.86f;
        if(DuelField.Bounded){
            NPC.Center=DuelField.Clamp(NPC.Center,DuelField.Bounds,50,44);
            NPC.velocity=DuelField.Clamp(NPC.Center+NPC.velocity,DuelField.Bounds,50,44)-NPC.Center;
            if(Charging&&NPC.velocity.LengthSquared()<4){
                NPC.damage=0;NPC.velocity=Vector2.Zero;NPC.ai[1]=Brake;NPC.netUpdate=SoulWorld.Host;
            }
        }
        if(warm<DragonContact.Warmup)warm++;
        if(warm>=DragonContact.Warmup)NPC.damage=boss.Strike(boss.DragonHit);
        Follow(Ascent.Segments(boss.Stage));
    }
    private void Follow(int count){
        var joint=NPC.Center;
        var tail=-NPC.rotation.ToRotationVector2();
        bool seed=links==null||links.Length!=count;
        if(seed)links=new Vector2[count];
        for(int j=0;j<count;j++){
            // Inertia and limited bending keep the tail behind the jaw.
            Vector2 dir=seed?tail:(links[j]-joint).SafeNormalize(tail);
            tail=tail.ToRotation().AngleTowards(dir.ToRotation(),.51f).ToRotationVector2();
            links[j]=joint+=tail*(j==0?63:j==count-1?54:45);
        }
    }
    public override bool PreDraw(SpriteBatch b,Vector2 screen,Color color){
        var boss=Source;
        if(boss==null)return false;
        if(links==null)Follow(Ascent.Segments(boss.Stage));
        float reach=Speed(boss.Stage)*boss.Fury*(Brake-Launch);
        RiteArt.Drake(b,NPC.Center,screen,links,NPC.rotation,Age,
            DuelField.Limit(NPC.Center,Axis,reach,50),DragonContact.Scale);
        return false;
    }
}

internal static partial class RiteArt {
    internal static void Drake(SpriteBatch b,Vector2 jaw,Vector2 screen,Vector2[] links,float angle,int age,float reach,float size=1f,bool spectral=false){
        Vector2 p=jaw-screen,u=angle.ToRotationVector2();
        bool locked=age>=TrialDragon.Aim&&age<TrialDragon.Launch;
        bool strike=age>=TrialDragon.Launch&&age<TrialDragon.Brake;
        Color flame=new(255,122,93),edge=new(255,223,146);
        float charge=S((age-TrialDragon.Aim)/45f);
        if(locked&&reach>34){
            // Keep the jaw, articulated trail, lock ring and 40 px cadence.
            // A spectral jaw slides at the border, so omit straight rails there.
            if(!spectral)
                TrialGuide.Lanes(b,jaw,screen,u,reach,TrialDragon.Launch-age,
                    new Vector2(TrialDragon.JawWidth,TrialDragon.JawHeight)*.5f);
            TrialGuide.Route(b,p+u*34,u,reach-34,charge,age,true);
        }
        for(int j=links.Length-1;j>=0;j--){
            Vector2 v=(j==0?jaw:links[j-1])-links[j];
            float taper=1-j/(float)links.Length;
            Color c=Color.Lerp(new Color(197,119,243),new Color(255,157,132),taper);
            var mid=links[j]-screen;
            Beam(b,mid,mid+v,c*.33f,7+4*taper);
            Stamp(b,j==links.Length-1?37:32+j%4,mid,v.ToRotation(),
                size*(1.02f+.44f*taper),c*(.54f+.34f*taper));
        }
        if(locked){
            Ring(b,p,(35+18*(1-charge))*size,flame*(.35f+.55f*charge),age*.037f,6);
            Stamp(b,24,p+u*34,angle,.55f+.38f*charge,edge);
        }
        if(strike)Stamp(b,24,p-u*18,angle,1.45f,flame);
        Stamp(b,25+age/5%4,p,angle,1.47f*size,strike?new Color(255,202,176):new Color(255,165,148));
    }
}

