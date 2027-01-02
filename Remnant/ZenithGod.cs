using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.GameContent.ItemDropRules;
using Terraria.ModLoader;
using static ProjectZenith.Common.Chapters;
namespace ProjectZenith.Common;

internal enum GodMove:byte { Arrival, Approach, Blink, Plus, Fork, Counter, Veil, Vortex, Serpent, Collapse, Prism, Spent, Pursuit }
internal enum GodShot:byte { Edge, Star, Dragon, Lash, Well, Rays, Echo, Sword, Trace }

[AutoloadBossHead]
public sealed partial class ZenithGod:ModNPC {
    public override string Texture=>"ProjectZenith/Remnant/Sanctum/Divine";
    public override string BossHeadTexture=>Texture;
    internal static ZenithGod Active=>(uint)DuelField.Boss<Main.maxNPCs&&DuelField.Fighting&&
        Main.npc[DuelField.Boss] is {active:true,ModNPC:ZenithGod god}?god:null;
    internal GodMove Move=>(GodMove)(int)NPC.ai[0];
    internal int Time=>(int)NPC.ai[1];
    internal int Phase=>(int)NPC.ai[2];
    internal int Clock=>(int)NPC.ai[3];
    internal int Face=>NPC.spriteDirection<0?-1:1;
    internal Vector2 Direction,AxisOrigin,BlinkFrom;
    internal int Plates=4,Flash,Evade,Mode,Tier,Touch;
    internal bool Dodge=true;
    private GuardWindow protection;
    internal float Reduction;
    internal uint Battle;
    private static uint sequence;
    private int recharge,dodgeWait,bladeWait,cycle,repeat,leash;
    private GodMove previous;
    private bool ended;
    private Dictionary<int,string> entrants;
    internal bool Enrolled(Player p)=>entrants!=null&&entrants.TryGetValue(p.whoAmI,out var key)&&key==p.name;
    private LastStand? fallen;
    internal const int Gather=96,RecoveryTicks=90;
    // Six 15-tick beats. 25 of those 90 ticks already show the expanding tell.
    internal const int RecoilOverlap=25;
    private int recoilLife; // Host snapshot, only for the protected tail.
    // The opening's flash lands on the first protected tick. Its last
    // shock front fades out at age 566. No second timer travels over the wire.
    internal const int RecoilLead=RecoveryTicks-RecoilOverlap;
    internal const int FuryStart=RecoveryTicks+ZenithArrival.BurstEnd-ZenithArrival.Burst;
    // Launch on the first fully gold tick, after the protected flash.
    internal const int LaunchTick=IgnitionStart+IgnitionTicks;
    internal bool Repelling=>Move==GodMove.Spent&&Time>=RecoveryTicks;
    private int cooldownVeil,actions,queuedTarget=-1,slotsSinceBlade=2;
    private bool answered;
    internal bool Furious=>Phase==3&&Move is not (GodMove.Prism or GodMove.Spent);
    internal bool Finishing=>Phase==3&&Move!=GodMove.Prism&&!Repelling;
    // Faster steps after the final prism, without shortening aimed warnings.
    internal float Anger=>Furious?1.14f+.02f*Tier:1;
    internal int Impact=>(int)MathF.Round(TrialScale.Head(8,Tier,Mode,Touch)*Anger);
    internal bool Rushing=>Move is GodMove.Blink or GodMove.Pursuit;
    internal float ChargeSpeed=>(28+Tier*1.8f)*Anger*(Move==GodMove.Pursuit?.93f:1)*(Rift?1.55f:1);
    internal int Quarters=>FinalRules.PrismQuarters(Tier,Mode,Route);
    internal int PrismDuration=>PrismTicks(Quarters);
    internal int Warn=>Move==GodMove.Blink&&pass>1?TurnDelay:Move==GodMove.Pursuit?52-3*Tier:42-3*Tier-2*Math.Max(0,Mode-1);
    internal bool Dashing=>Rushing&&Time>=Warn&&Time<Warn+StrokeTicks;
    internal bool Terminal=>Move is GodMove.Prism or GodMove.Spent;
    internal bool Phased=>Move==GodMove.Veil||Sheltered||Evade>0;
    internal bool Quiet=>Move==GodMove.Collapse&&Time>=240;
    internal bool Blade=>Move is GodMove.Plus or GodMove.Fork or GodMove.Counter;
    internal BladePose Steel=>new(Move,Time,Face);
    internal int WaveAt=>Steel.Release;
    internal int ClipEnd=>Steel.End;
    internal int Frame=>Steel.Frame;
    internal static int Gate(int phase,int maximum)=>(int)((long)maximum*(phase switch{0=>70,1=>35,2=>10,_=>0})/100);
    internal int Threshold=>Gate(Phase,NPC.lifeMax);
    internal Vector2 Hub=>DuelField.Centre.ToVector2()*16;
    internal Rectangle Field=>DuelField.Bounds;
    internal Rectangle Limits=>DuelField.Bounded?Field:new Rectangle(160,160,16*(Main.maxTilesX-20),16*(Main.maxTilesY-20));
    internal Vector2 Trim(Vector2 at,int gap)=>DuelField.Clamp(at,Limits,gap,gap);
    internal bool Live=>Battle!=0&&!ended&&Active==this;
    public override void SetStaticDefaults(){
        RemnantWard.Innate(Type);
        NPCID.Sets.MPAllowedEnemies[Type]=true;NPCID.Sets.NeedsExpertScaling[Type]=true;
    }
    public override void SetDefaults(){
        var rules=FinalRules.Current();
        Tier=rules.Tier;Mode=rules.Mode;Route=rules.Route;FullSword=rules.FullSword;
        var budget=rules.Budget(TrialParty.LifeCount(DuelField.HasRoster?DuelField.Count:1));
        Touch=budget.hit;Reduction=budget.dr;
        NPC.lifeMax=pendingBudget=budget.hp;NPC.damage=0;NPC.defense=budget.armor;
        NPC.BossBar=ModContent.GetInstance<RemnantLifeBar>();
        NPC.width=NPC.height=100;NPC.aiStyle=-1;NPC.boss=true;NPC.netAlways=true;
        NPC.noTileCollide=NPC.noGravity=NPC.lavaImmune=NPC.dontTakeDamage=true;
        NPC.knockBackResist=0;NPC.value=0;NPC.HitSound=SoundID.NPCHit4;NPC.DeathSound=null;
        RemnantWard.Grant(NPC,11);
    }
    public override void ApplyDifficultyAndPlayerScaling(int numPlayers,float balance,float bossAdjustment){
        var world=Main.GameModeInfo;
        float factor=world.EnemyMaxLifeMultiplier+(!world.IsJourneyMode&&Main.getGoodWorld?1:0);
        if(factor>0&&factor!=1)NPC.lifeMax=Math.Max(1,(int)Math.Round(NPC.lifeMax/(double)factor));
    }
    internal static bool Start(NPC keeper,Player p,bool rush=false,Vector2? rushSpawn=null){
        if(!SoulWorld.Host||!DuelField.HasRoster||DuelField.Stage!=8)return false;
        if(rush ? !RushFinale.Last : RushFinale.Active||!SoulWorld.End(SoulWorld.For(p)))return false;
        if(!DuelField.Member(p.whoAmI)||rush!=rushSpawn.HasValue)return false;
        var pos=rushSpawn??DuelField.Spawn(p);
        int slot=NPC.NewNPC(keeper?.GetSource_FromAI()??p.GetSource_Misc("ZenithSeal"),(int)pos.X,(int)pos.Y,ModContent.NPCType<ZenithGod>(),Target:p.whoAmI);
        if(slot>=Main.maxNPCs||Main.npc[slot].ModNPC is not ZenithGod god)return false;
        DuelField.Bind(slot);god.Open(p,pos,rush);
        return true;
    }
    private void Open(Player p,Vector2 pos,bool rush=false){
        Battle=++sequence;hunt=null;receipt=default;NPC.target=p.whoAmI;LockLife(rush);
        entrants=new();
        NPC.Center=pos;NPC.direction=NPC.spriteDirection=p.Center.X<pos.X?-1:1;
        foreach(Player v in Main.ActivePlayers)if(DuelField.Member(v.whoAmI)){
            entrants[v.whoAmI]=v.name;
            if(!Rush)SoulWorld.For(v).Ascended=true;
            v.GetModPlayer<FarewellMemory>().Watch(Battle);
        }
        TrialArmour.EnableBar(NPC);TrialFracture.Contact(NPC,8);
        ZenithArrival.StartBattle(p,pos+new Vector2(0,ZenithArrival.FootOffset));NPC.netUpdate=true;
        SoulWire.Broadcast();
    }
    public override void SendExtraAI(BinaryWriter w){
        w.Write(Rush);w.Write(Curtain);w.Write(veilEnd);w.Write((ushort)resumeTick);w.Write((byte)resumeMove);w.Write((byte)veil);
        w.Write((byte)pass);w.Write((byte)passes);w.Write(Rift);
        if(Rift){w.Write(riftLength);w.Write(riftStart.X);w.Write(riftStart.Y);}
        w.Write(Battle);w.Write(NPC.lifeMax);w.Write(NPC.life);w.Write((byte)Tier);w.Write((byte)Mode);w.Write(Touch);w.Write(Reduction);
        w.Write((byte)Route);w.Write(FullSword);w.Write(supportFactor);w.Write(fastWells);
        w.Write((byte)Plates);w.Write(Dodge);w.Write((byte)Evade);w.Write((byte)Flash);w.Write((sbyte)Face);
        w.Write(Direction.X);w.Write(Direction.Y);w.Write(AxisOrigin.X);w.Write(AxisOrigin.Y);w.Write(BlinkFrom.X);w.Write(BlinkFrom.Y);protection.Write(w,NPC);
    }
    public override void ReceiveExtraAI(BinaryReader r){
        Rush=r.ReadBoolean();Curtain=r.ReadBoolean();veilEnd=r.ReadInt32();resumeTick=r.ReadUInt16();resumeMove=(GodMove)r.ReadByte();veil=(VeilKind)r.ReadByte();
        pass=r.ReadByte();passes=r.ReadByte();Rift=r.ReadBoolean();
        if(Rift){riftLength=r.ReadSingle();riftStart=new(r.ReadSingle(),r.ReadSingle());}
        uint id=r.ReadUInt32();bool fresh=Battle!=id;Battle=id;
        NPC.lifeMax=r.ReadInt32();NPC.life=r.ReadInt32();Tier=r.ReadByte();Mode=r.ReadByte();Touch=r.ReadInt32();Reduction=r.ReadSingle();
        Route=(FinalRoute)r.ReadByte();FullSword=r.ReadBoolean();supportFactor=r.ReadDouble();fastWells=r.ReadBoolean();
        Plates=r.ReadByte();Dodge=r.ReadBoolean();Evade=r.ReadByte();Flash=r.ReadByte();NPC.spriteDirection=r.ReadSByte();
        Direction=new(r.ReadSingle(),r.ReadSingle());AxisOrigin=new(r.ReadSingle(),r.ReadSingle());BlinkFrom=new(r.ReadSingle(),r.ReadSingle());protection.Read(r,NPC);
        if(fresh){TrialArmour.EnableBar(NPC);TrialFracture.Contact(NPC,8);}
        if(!Main.dedServ&&fresh)foreach(var p in Main.ActivePlayers)if(DuelField.Member(p.whoAmI))
            p.GetModPlayer<FarewellMemory>().Watch(id);
    }
    public override bool CheckActive()=>false;
    public override bool CanHitNPC(NPC n)=>false;
    public override bool? CanBeHitByItem(Player p,Item item)=>!Repelling&&!protection.Active&&Live&&DuelField.InReach(p.whoAmI,NPC.Center)?null:false;
    public override bool? CanBeHitByProjectile(Projectile q)=>!Repelling&&!protection.Active&&Live&&DuelField.InReach(q.owner,NPC.Center)&&DuelField.Inside(q.Center)?null:false;
    public override bool CanHitPlayer(Player p,ref int cooldownSlot){
        if(!Live||!(Dashing||Wake)||!DuelField.Member(p.whoAmI))return false;
        cooldownSlot=ImmunityCooldownID.Bosses;
        return true;
    }
    public override void OnHitPlayer(Player p,Player.HurtInfo info){
        if(info.Cancelled)return;
        p.GetModPlayer<GodMotion>().Touch(this);
        Report(p,info.Damage,-1);
    }
    private int GuardDelay(bool dodge){
        if(!dodge)return GuardWindow.Recharge(8,Tier);
        // Seven's fastest refinement sets the dodge reference on the Calamity
        // route. Keep the 15 s cooldown unless a preset would catch up with it.
        int reference=60*Ascent.At(TrialAvatar.RankOf(7,Mode,3)).DodgeSeconds;
        return reference>900?900:reference*(27-Tier)/30;
    }
    private bool ReadyDodge=>Dodge&&!Phased&&Move==GodMove.Approach;
    private void DrainWard(){
        // The prism removes a ready dodge. A cooldown already in progress
        // pauses here and keeps its remaining combat ticks.
        if(Dodge||dodgeWait<=0)dodgeWait=GuardDelay(true);
        Dodge=false;Plates=recharge=Flash=Evade=0;protection=default;
    }
    private void RechargeWard(){
        if(!SoulWorld.Host||Phased||Terminal)return;
        if(dodgeWait>0&&--dodgeWait==0){Dodge=true;NPC.netUpdate=true;}
        if(Plates<4&&++recharge>=GuardDelay(false)){Plates++;recharge=0;NPC.netUpdate=true;}
    }
    internal int WardPercent=>Terminal||Plates<=0?0:(Furious?45:35)+10*Plates;
    public override void ModifyIncomingHit(ref NPC.HitModifiers h){
        h.FinalDamage*=1-Reduction;
        if(ReadyDodge){h.SetMaxDamage(1);h.HideCombatText();return;}
        // Apply the remaining plate count once, separately from base resistance.
        if(WardPercent>0)h.FinalDamage*=(100-WardPercent)*.01f;
        if(Phase<3)h.SetMaxDamage(Math.Max(1,NPC.life-Threshold));
    }
    public override void HitEffect(NPC.HitInfo hit){
        if(protection.Active)return;
        if(receipt.Take(hit) is Player sender&&!(ReadyDodge&&hit.Damage==1))Credit(sender,hit.Damage);
        if(Battle==0||hit.Damage<=0||NPC.immortal||Terminal||Move==GodMove.Arrival)return;
        if(ReadyDodge&&hit.Damage==1){
            NPC.life=Math.Min(NPC.life+1,NPC.lifeMax);
            if(SoulWorld.Host){
                Evade=24;Dodge=false;dodgeWait=GuardDelay(true);NPC.dontTakeDamage=true;
                protection.Start(NPC,GuardWindow.Dodge);
                NPC.velocity=new Vector2(-Face*5,-6);NPC.netUpdate=true;
            }
            return;
        }
        if(!SoulWorld.Host||Phased)return;
        if(!burstQueued&&NPC.life>0)MeasureHit(hit.Damage,hit.HitDirection);
        if(Plates>0){Plates--;Flash=TrialAvatar.ParryLength;protection.Start(NPC,GuardWindow.Block);}
        if(NPC.life<=Threshold){NPC.life=Threshold;NPC.dontTakeDamage=true;NPC.netUpdate=true;}
    }
    public override bool CheckDead(){
        if(Rush&&released)return RushFinale.Last;
        if(!Live)return false;
        if(Repelling){
            NPC.life=Math.Max(1,recoilLife);NPC.dontTakeDamage=NPC.netUpdate=true;
            return false;
        }
        if(Finishing&&DuelField.Nearest(NPC.Center)<Main.maxPlayers){
            if(SoulWorld.Host&&Move==GodMove.Spent)ReportOpening("finish");
            return !HoldRush();
        }
        NPC.life=Math.Max(1,Threshold);NPC.dontTakeDamage=true;NPC.netUpdate=true;return false;
    }
    public override bool PreKill()=>Rush?released&&RushFinale.Last:Live&&Finishing&&DuelField.Nearest(NPC.Center)<Main.maxPlayers;
    public override void ModifyNPCLoot(NPCLoot loot){
        global::ProjectZenith.Keepsakes.TrialMementos.Register(loot,8);
        loot.Add(ItemDropRule.MasterModeCommonDrop(global::ProjectZenith.Relics.TrialRelic.ItemAt(7)));
        loot.Add(new CommonDropNotScalingWithLuck(ItemID.Zenith,1000,1,1));
    }
    public override void OnKill(){if(SoulWorld.Host&&Finishing&&NPC.life<=0)Conclude(true);}
    internal void NoteFall(Player p){
        if(!p.active||!p.dead&&!p.ghost||entrants==null||!entrants.TryGetValue(p.whoAmI,out var key)||key!=p.name)return;
        var record=p.GetModPlayer<FarewellMemory>().Confirmed;
        fallen=record is LastStand s&&s.Encounter==Battle?s:
            new(Battle,p.whoAmI,p.Center,Ascension.Outfit(p,out _)>=7,ZenithFarewell.HasZenithWings(p));
    }
    internal static void ReceiveOutcome(BinaryReader r){
        var cue=new FarewellCue(r.ReadUInt32(),(FarewellCut)r.ReadByte(),new(r.ReadSingle(),r.ReadSingle()),
            new(r.ReadSingle(),r.ReadSingle()),r.ReadByte(),r.ReadBoolean(),r.ReadBoolean(),r.ReadBoolean());
        SoulWorld.Awakening=0;
        ZenithFarewell.PlayOutcome(cue);
        foreach(var p in Main.ActivePlayers){var m=p.GetModPlayer<FarewellMemory>();if(m.Encounter==cue.Encounter)m.Watch(0);}
    }
    private void Conclude(bool won,bool abandon=false){
        if(ended||!SoulWorld.Host||Battle==0)return;
        ended=true;ClearShots();SoulWorld.Awakening=0;
        Player champion=null;float best=float.MaxValue;int online=0,living=0;
        foreach(var pair in entrants){
            Player v=Main.player[pair.Key];if(!v.active||pair.Value!=v.name)continue;
            online++;if(!DuelField.Member(v.whoAmI))continue;
            if(v.dead||v.ghost){NoteFall(v);continue;}
            living++;
            if(v.Distance(NPC.Center)<best){champion=v;best=v.Distance(NPC.Center);}
        }
        if(!Rush&&won&&living>0){
            SoulWorld.Beaten|=256;
            foreach(string name in new HashSet<string>(entrants.Values,StringComparer.Ordinal))
                if(SoulWorld.People.TryGetValue(name,out var journal)){
                    journal.WinFinal(Main.expertMode);
                    TrialPayout.Settle(NPC,journal,8,name);
                }
            SoulWire.Voice(Main.expertMode?"UnionBag":"Union");
        }
        var scene=abandon?null:ZenithFarewell.Resolve(Battle,NPC.Center,online,living,won,fallen,champion,WorldGen.crimson,Main.dayTime);
        if(!won){
            NPC.active=false;NPC.netUpdate=true;
            if(Main.netMode==NetmodeID.Server)NetMessage.SendData(MessageID.SyncNPC,-1,-1,null,NPC.whoAmI);
        }
        DuelField.Retire(scene.HasValue?ZenithFarewell.Length(scene.Value.Cut):0);
        SoulWire.Broadcast();
        if(scene is FarewellCue c){
            if(Main.netMode==NetmodeID.Server){
                var w=SoulWire.Packet(SoulAction.Outcome);w.Write(c.Encounter);w.Write((byte)c.Cut);
                w.Write(c.Foot.X);w.Write(c.Foot.Y);w.Write(c.Target.X);w.Write(c.Target.Y);
                w.Write((byte)c.Slot);w.Write(c.Blood);w.Write(c.Day);w.Write(c.Wings);w.Send();
            }else ZenithFarewell.PlayOutcome(c);
        }
        foreach(var pair in entrants)Main.player[pair.Key].GetModPlayer<FarewellMemory>().Watch(0);
    }
    public override bool PreDraw(SpriteBatch b,Vector2 screenPos,Color lightColor){
        if(Live&&!GodCanvas.Presented&&Move!=GodMove.Arrival)GodArt.Draw(b,this,screenPos);return false;
    }
}