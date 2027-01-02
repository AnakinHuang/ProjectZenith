using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.DataStructures;
using Terraria.Localization;
using static ProjectZenith.Common.Chapters;
using static System.MathF;

namespace ProjectZenith.Common;

internal static class TrialFight {
    internal static readonly HashSet<string> Names=new(StringComparer.Ordinal);
    internal static int Keeper=-1;
    [ThreadStatic] internal static Player Initiator;
    // A distinct type is required for each Boss Checklist record and boss bar.
    internal static int TypeFor(int stage)=>stage switch {
        1=>ModContent.NPCType<TrialAvatar>(), 2=>ModContent.NPCType<TrialBlight>(),
        3=>ModContent.NPCType<TrialNight>(),4=>ModContent.NPCType<TrialHoly>(),
        5=>ModContent.NPCType<TrialHero>(),6=>ModContent.NPCType<TrialTerra>(),
        7=>ModContent.NPCType<TrialZenith>(),_=>throw new ArgumentOutOfRangeException(nameof(stage))
    };
    internal static bool Active {
        get{foreach(var n in Main.ActiveNPCs)if(n.ModNPC is TrialAvatar or ZenithGod)return true;return false;}
    }
    internal static bool Busy(){
        if(RushFinale.Active)return true;
        foreach(var n in Main.ActiveNPCs)if(n.boss || n.ModNPC is TrialAvatar or ZenithGod)return true;
        return false;
    }
    internal static void Clear(){Keeper=-1;Names.Clear();DuelField.Finish();}
    internal static int Difficulty=>Main.masterMode && Main.getGoodWorld ?3:Main.masterMode?2:Main.expertMode?1:0;
    internal static bool Start(NPC npc,Player p,int stage,Vector2? rushSpawn=null){
        if(!SoulWorld.Host||stage<1||stage>8)return false;
        if(rushSpawn.HasValue){
            if(stage!=7||!RushFinale.Auric||!DuelField.HasRoster||DuelField.Stage!=7||
                !DuelField.Member(p.whoAmI)||Active)return false;
        }else if(Busy())return false;
        if(stage==8)return ZenithGod.Start(npc,p);
        var pt=rushSpawn??DuelField.Spawn(p);
        var prior=Initiator;
        int i;
        try{
            Initiator=p;
            i=NPC.NewNPC(npc?.GetSource_FromAI()??p.GetSource_Misc("ZenithSeal"),(int)pt.X,(int)pt.Y,TypeFor(stage),0,stage,0,0,0,p.whoAmI);
        }finally{Initiator=prior;}
        if(i>=Main.maxNPCs||Main.npc[i].ModNPC is not TrialAvatar avatar)return false;
        Names.Clear();Keeper=npc?.whoAmI??-1;
        avatar.AuricEntry=rushSpawn.HasValue;
        if(avatar.AuricEntry)avatar.NPC.Center=pt;
        if(!avatar.AuricEntry&&(stage==7||Main.expertMode))foreach(var v in Main.ActivePlayers)if(DuelField.Member(v.whoAmI)){
            SoulWorld.For(v);Names.Add(v.name);
        }
        DuelField.Bind(i);
        avatar.Initialize(stage,p);
        Main.npc[i].netUpdate=true;
        return true;
    }
    internal static void Award(NPC n,int stage){
        if(!SoulWorld.Host||stage<1||stage>7)return;
        SoulWorld.Beaten|=1<<stage;
        for(int i=0;i<Main.maxPlayers;i++)if(n.playerInteraction[i]&&Main.player[i].active&&DuelField.Allows(i)){SoulWorld.For(Main.player[i]);Names.Add(Main.player[i].name);}
        foreach(string name in Names){
            if(!SoulWorld.People.TryGetValue(name,out var j))continue;
            if(stage==7)j.BestVII=Math.Max(j.BestVII,DuelField.Fighting?DuelField.Refinement:((TrialAvatar)n.ModNPC).Refinement);
            RemnantTrade.Victory(j,stage,Main.rand.Next(100));
            TrialPayout.Settle(n,j,stage,name);
        }
        SoulWire.Voice("Won"+stage);
        SoulWire.Voice(Main.expertMode?"ClaimBag":"Claim");
        Keeper=-1;Names.Clear();DuelField.Retire(TrialHerald.FirstExit);SoulWire.Broadcast();
    }
}

[AutoloadBossHead]
public partial class TrialAvatar:ModNPC {
    // Set by the Rush callback. Clients also need this flag to follow
    // the same gathering path before the seventh trial locks its beams.
    internal bool AuricEntry;
    internal virtual int Stage=>1;
    public override string Texture=>"ProjectZenith/Remnant/Mark"+Stage;
    public override string BossHeadTexture=>Texture+"_Head_Boss";
    internal int Clock=>(int)NPC.ai[1];
    internal int Cycle=>(int)NPC.ai[2];
    internal int Face=>(int)NPC.ai[3];
    internal int Tier=>TrialFight.Difficulty;
    private int waiting;
    private Vector2 focus;
    internal Vector2 Aim=>focus;
    // Commit before release. All warning lines and blade trajectories use the
    // same snapshot. Unlimited extrapolation would lead teleports or dashes offscreen.
    private static Vector2 Predict(Player p, float ticks){
        Vector2 v=p.velocity;
        v.X=Math.Clamp(v.X,-11f,11f);
        v.Y=Math.Clamp(v.Y,-5f,5f);
        return p.Center+new Vector2(v.X*ticks,Math.Clamp(v.Y*ticks,-80,80));
    }
    internal int Warn=>52-5*Tier-(Death&&Stage>=4?3:0)+(Graded?(3-refinement)*2:0);
    internal int Rest=>60-5*Tier-(combatMode>=2?5:0)-(Death&&Stage>=4?6:0)+(Graded?(3-refinement)*3:0)-(Spent?Stage<=3?6:Stage<=6?9:11:0);
    internal int Span=>Warn+42+Rest;
    internal int Tick=>Math.Max(0,(Clock-78)%Span);
    // Each encounter demonstrates the equipment its gel unlocks.
    // Zenith keeps its falling swords and echoes the five later styles.
    internal int Skill=>Stage==7?1+(Cycle/2+5)%6:Stage-1;
    internal static int Visage(int stage)=>Ascension.Art(stage,WorldGen.crimson,Main.dayTime);
    internal int DragonHit=>TrialScale.Head(Stage,Tier,mode,Touch);
    internal int Hazard=>TrialScale.CollapseDamage(Stage,Tier,mode,refinement);
    internal float Fury=>!Spent?1f:1f+(Stage<=3?.045f:Stage<=6?.065f:.08f)+Tier*.01f;
    internal int Strike(int raw)=>Math.Max(1,(int)MathF.Round(raw*Fury));
    internal bool Enraged=>(long)NPC.life*2<NPC.lifeMax;
    internal bool Guard=>!Recovering&&Signature&&Clock>=78&&Skill==4&&Tick<Warn/2;
    internal int Touch;
    private static readonly int[] Health=[0,1800,4650,12400,32500,54000,82000,180000];
    private static readonly int[] Power=[0,25,39,55,77,95,115,155];
    // Snapshot the host difficulty once per encounter.
    internal static int Mode(){
        if(!ModLoader.TryGetMod("CalamityMod",out var cal))return 0;
        var type=cal.Code.GetType("CalamityMod.World.CalamityWorld");
        if(type?.GetField("death")?.GetValue(null) is true)return 3;
        return type?.GetField("revenge")?.GetValue(null) is true?2:1;
    }
    internal int Refinement=>refinement;
    internal bool Graded=>Stage==7&&mode>0;
    internal static int Bracket(Player p,int stage)=>stage==7&&Mode()>0&&p!=null?
        TrialScale.Reached(SoulWorld.For(p).TrialPieces):0;
    private static readonly int[] CalHealth=[0,2350,5200,16100,38000,59000,99000,320000];
    private static readonly int[] CalPower=[0,28,44,62,88,105,131,192];
    private byte mode,refinement;
    private bool Death=>combatMode==3;
    internal bool NovaWindup=>!InRite&&!Recovering&&Death&&Stage==7&&(!Graded||refinement==3)&&Clock>=78&&Tick<Warn&&(Enraged||Cycle%2==0);
    internal float NovaAngle=>(Cycle&1)==0?PI/8:0;
    internal static (int hp,int hit,int armor) Stats(int stage,int diff,int people,int mode=0,int refinement=0){
        int extra=Math.Clamp(people,1,12)-1;
        if(stage==7&&mode>0){
            var tier=TrialScale.Budget(diff,mode,refinement,people);
            return (tier.hp,tier.hit,tier.armor);
        }
        int armor=TrialArmour.Defense(stage,diff,mode,refinement);
        if(mode==0){
            float h=diff switch{1=>1.36f,2=>1.77f,3=>2.2f,_=>1};
            return ((int)(Health[stage]*h*(1+.52f*extra)),(int)(Power[stage]*(1+.26f*diff)),armor);
        }
        int life=CalHealth[stage],damage=CalPower[stage];
        int hpPct=diff switch{1=>160,2=>204,3=>272,_=>100};
        int hitPct=diff switch{1=>142,2=>185,3=>225,_=>100};
        if(mode>=2){hpPct+=diff==3?72:35;hitPct+=20;}
        if(mode>=3){hpPct+=diff==3?56:30;hitPct+=21;}
        return ((int)((long)life*hpPct*(100+52*extra)/10000),damage*hitPct/100,armor);
    }
    // Menu only. Calamity applies its own boost in GlobalNPC.SetDefaults.
    // Never multiply the real NPC here. No dummy spawns for tooltip previews.
    internal static float BoostPercent(){
        if(ModLoader.TryGetMod("CalamityMod",out var cal)&&cal.Call("GetBossHealthBoost") is float percent&&float.IsFinite(percent))
            return percent;
        return 0;
    }
    internal static int SoloEstimate(int hp)=>(int)Math.Clamp(hp+Math.Round(hp*(BoostPercent()*.01d)),1,int.MaxValue);
    // The encounter budget already includes difficulty, team size and refinement.
    // Apply the actual suit rate to the whole externally raised pool ONCE.
    // Flat chest HP belongs to the player and is not a second boss bonus.
    internal static int RankOf(int stage,int cal,int refined)=>
        stage<7?stage:cal==0?Ascent.Final:7+TrialScale.Column(refined);
    internal static int SuitLifeRate(int rank)=>Math.Clamp(Ascent.At(rank).LifeRate,0,30);
    internal static int ArmouredLife(int budget,int external,int percent){
        if(budget<=0||external<=budget||percent<=0)return external;
        long total=(long)external*(100+percent);
        return (int)Math.Min(int.MaxValue,(total+50)/100);
    }
    internal static void ApplySuitLife(NPC npc,int budget,int percent){
        int prior=npc.lifeMax,boosted=ArmouredLife(budget,prior,percent);
        if(boosted<=prior)return;
        npc.lifeMax=boosted;
        npc.life=(int)Math.Clamp(((long)npc.life*boosted+prior/2)/prior,0L,boosted);
    }
    private bool initialised;
    public override void SetStaticDefaults(){
        RemnantWard.Innate(Type);
        NPCID.Sets.TrailCacheLength[Type]=8;
        NPCID.Sets.TrailingMode[Type]=1;
        NPCID.Sets.MPAllowedEnemies[Type]=true;
        NPCID.Sets.NeedsExpertScaling[Type]=true; // Telegraphs start at zero damage.
    }
    // The stage, initiator and local team define the budget *before* GlobalNPC
    // runs. Other mods receive real values in SetDefaults, scaling and OnSpawn.
    private int initialBudget;
    private (int hp,int hit,int armor) Budget(Player p){
        int count=0;
        if(DuelField.HasRoster)count=DuelField.Count;
        else if(p!=null)foreach(var v in Main.ActivePlayers)
            if(!v.dead&&v.Distance(p.Center)<1750)count++;
        mode=combatMode=(byte)Mode();
        refinement=p!=null&&mode>0?(byte)(Stage==7&&DuelField.HasRoster?DuelField.Refinement:Bracket(p,Stage)):(byte)0;
        return Stats(Stage,Tier,TrialParty.LifeCount(count),mode,refinement);
    }
    public override void ApplyDifficultyAndPlayerScaling(int numPlayers,float balance,float bossAdjustment){
        // Stats already includes vanilla difficulty and the PZ team curve.
        // Undo only the engine's default life factor. Keep SetDefaults edits,
        // global scaling hooks (which follow this one) and Journey's slider.
        var world=Main.GameModeInfo;
        float vanilla=world.EnemyMaxLifeMultiplier+(!world.IsJourneyMode&&Main.getGoodWorld?1:0);
        if(vanilla>0&&vanilla!=1)NPC.lifeMax=Math.Max(1,(int)Math.Round(NPC.lifeMax/(double)vanilla));
    }
    public override void SetDefaults(){
        initialised=false;threat=null;receipt=default;waiting=0;ResetDragon();
        NPC.width=TrialSize.Width;NPC.height=TrialSize.Height;NPC.aiStyle=-1;NPC.damage=0;
        var budget=Budget(TrialFight.Initiator);
        NPC.lifeMax=initialBudget=budget.hp;
        NPC.BossBar=ModContent.GetInstance<RemnantLifeBar>();
        NPC.defense=budget.armor;NPC.boss=true;NPC.noGravity=true;NPC.noTileCollide=true;NPC.knockBackResist=0;
        NPC.lavaImmune=true;NPC.netAlways=true;NPC.value=0;NPC.dontTakeDamage=true;
        RemnantWard.Grant(NPC,Stage);
        NPC.HitSound=SoundID.NPCHit4;NPC.DeathSound=SoundID.NPCDeath6;
    }
    internal void Initialize(int stage,Player p){
        if(initialised)return;
        initialised=true;
        NPC.ai[0]=stage;NPC.ai[3]=Visage(stage);
        var stat=Budget(p);
        ritual=0;entryAngle=0;extraSpin=Death&&Tier==3;potions=0;Mana=0;Arm(p);ResetTactics();
        RemnantWard.Grant(NPC,SuitRank);
        // Direct summons can arrive without a keeper. Only rebase a changed
        // team/loadout once, retaining the host's multiplier and life fraction.
        if(initialBudget>0&&stat.hp!=initialBudget){
            int Adjust(int value)=>(int)Math.Clamp(Math.Round((double)value*stat.hp/initialBudget),1,int.MaxValue);
            NPC.lifeMax=Adjust(NPC.lifeMax);
            NPC.life=Math.Min(NPC.lifeMax,Adjust(NPC.life));
            initialBudget=stat.hp;
        }
        ApplySuitLife(NPC,stat.hp,SuitLifeRate(SuitRank));
        Touch=TrialDamage.For(Stage,mode,refinement).Floor(stat.hit);
        NPC.defense=NPC.defDefense=stat.armor;approach=focus=p.Center;
        BindArmour(TrialArmour.ResolveDR(Stage,Tier,mode,refinement));
    }
    public override void SendExtraAI(BinaryWriter w){w.Write(NPC.lifeMax);w.Write(NPC.life);w.Write(Touch);w.Write(focus.X);w.Write(focus.Y);w.Write(approach.X);w.Write(approach.Y);w.Write(mode);w.Write(refinement);w.Write(NPC.defDefense);w.Write(BaseReduction);WriteRite(w);WriteTactics(w);WriteDragon(w);if(Stage==7)w.Write(AuricEntry);}
    public override void ReceiveExtraAI(BinaryReader r){NPC.lifeMax=r.ReadInt32();NPC.life=r.ReadInt32();Touch=r.ReadInt32();focus=new(r.ReadSingle(),r.ReadSingle());approach=new(r.ReadSingle(),r.ReadSingle());mode=r.ReadByte();refinement=r.ReadByte();NPC.defense=NPC.defDefense=r.ReadInt32();BindArmour(r.ReadSingle());ReadRite(r);ReadTactics(r);ReadDragon(r);AuricEntry=Stage==7&&r.ReadBoolean();initialised=true;RemnantWard.Grant(NPC,SuitRank);}
    public override bool CheckActive()=>false;
    public override bool CanHitPlayer(Player target,ref int cooldownSlot){
        if(!Dash||Reposition||NPC.velocity.LengthSquared()<16||!DuelField.Allows(target.whoAmI))return false;
        cooldownSlot=ImmunityCooldownID.Bosses;
        return true;
    }
    public override bool? CanBeHitByItem(Player player,Item item)=>!protection.Active&&DuelField.InReach(player.whoAmI,NPC.Center)?null:false;
    public override bool? CanBeHitByProjectile(Projectile q)=>!protection.Active&&
        (!DuelField.Fighting||DuelField.InReach(q.owner,NPC.Center)&&DuelField.Inside(q.Center))?null:false;
    public override void PostAI(){
        if(!NPC.active)return;
        protection.Apply(NPC);
        DuelField.ConfineBoss(NPC);
        if(InRite&&RiteFrame>=Gather-12)RiteBoundary.Check();
        furyMark.Update(NPC,FuryLevel==2);
        UpdatePose();
    }
    public override bool CanHitNPC(NPC target)=>false;
    public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers){
        if(BaseReduction>0)modifiers.FinalDamage*=1-BaseReduction;
        if(Guard)modifiers.FinalDamage*=.25f;
        Protect(ref modifiers);
        if(LastReady&&NPC.life>LastCall)modifiers.SetMaxDamage(NPC.life-LastCall);
    }
    private void NameAttacker(Player p,int done){
        if(AuricEntry||!SoulWorld.Host||!p.active||!DuelField.Allows(p.whoAmI))return;
        SoulWorld.For(p);TrialFight.Names.Add(p.name);
    }
    public override void OnHitByItem(Player player,Item item,NPC.HitInfo h,int done)=>NameAttacker(player,done);
    public override void OnHitByProjectile(Projectile projectile,NPC.HitInfo h,int done){
        if((uint)projectile.owner<Main.maxPlayers)NameAttacker(Main.player[projectile.owner],done);
    }
    // Only a real kill can roll a trophy, distribute a first-clear memory
    // or grant a Master relic. The claim journal never replays these drops.
    public override void ModifyNPCLoot(NPCLoot loot){
        if(Stage is <1 or >7)return;
        global::ProjectZenith.Keepsakes.TrialMementos.Register(loot,Stage);
        loot.Add(Terraria.GameContent.ItemDropRules.ItemDropRule.MasterModeCommonDrop(
            global::ProjectZenith.Relics.TrialRelic.ItemAt(Stage-1)));
    }
    public override void OnKill(){
        DismissDragon();ClearAttacks();
        TrialHerald.Send(this,true);
        if(AuricEntry){
            // Like the finale, a Rush clear must never unlock trial progression.
            TrialFight.Keeper=-1;TrialFight.Names.Clear();
            DuelField.Retire(TrialHerald.FirstExit);
        }else TrialFight.Award(NPC,Stage);
    }
    // A living player who stepped outside the leash can still rejoin.
    // Death can precede the roster update, so do not rely on Count alone.
    private static bool StillStanding(){
        foreach(var p in Main.ActivePlayers)
            if(!p.dead&&!p.ghost&&DuelField.Allows(p.whoAmI))return true;
        return false;
    }
    internal void AbortAuric(){
        DismissDragon();ClearAttacks();
        NPC.active=false;NPC.netUpdate=true;
        if(Main.netMode==NetmodeID.Server)NetMessage.SendData(MessageID.SyncNPC,-1,-1,null,NPC.whoAmI);
        TrialFight.Clear();
    }
    private void Withdraw(){
        // Snapshot while this slot still owns the rig. Never call OnKill,
        // grant credit, or leave a living boss behind to delay respawns.
        TrialRetreat.Send(this);
        DismissDragon();ClearAttacks();
        NPC.active=false;NPC.netUpdate=true;
        TrialFight.Keeper=-1;TrialFight.Names.Clear();DuelField.Retire(TrialRetreat.Length);
        if(Main.netMode==NetmodeID.Server)NetMessage.SendData(MessageID.SyncNPC,-1,-1,null,NPC.whoAmI);
        SoulWire.Voice("Rest");
    }
    public override void AI(){
        if(!NPC.active)return;
        protection.BeforeAI(NPC);
        if(flash>0)flash--;
        TrialSize.Fit(NPC);
        SelectOpponent();
        var p=NPC.HasValidTarget?Main.player[NPC.target]:null;
        if(p==null||!TrialThreat.InRange(p,NPC.Center)){
            StopSeries();
            NPC.velocity*=.92f;NPC.dontTakeDamage=true;NPC.damage=0;
            if(SoulWorld.Host&&(!StillStanding()||++waiting>=200)){Withdraw();return;}
            // A sweep in progress has its own clock. It must not freeze,
            // lose the next prism pulse or jump on the client's return.
            if(p!=null&&InRite&&DuelField.Fighting&&!DuelField.Bounded&&DuelField.Member(p.whoAmI)
                &&p.active&&!p.dead&&!p.ghost)AdvanceRite(p);
            return;
        }
        waiting=0;NPC.timeLeft=600;
        CallDragon();
        TickTactics();
        if(AdvanceRite(p)||GuardClock())return;
        if(Countering){
            NPC.velocity*=.87f;NPC.damage=0;
            return;
        }
        if(ContinueSeries(p))return;
        NPC.ai[1]++;
        if(Clock==1){TrialHerald.Send(this,false);NPC.netUpdate=true;}
        if(Clock>=78&&Tick==0){
            NPC.ai[2]=(Clock-78)/Span;
            RefreshStance();
            // The opening reads the sky once. Each subsequent signature
            // starts a new solar/lunar phrase (3, 3, then 2 actions).
            if(Stage==5&&SoulWorld.Host&&Cycle>0&&Signature)
                NPC.ai[3]=11-Face;
            NPC.netUpdate=true;
        }
        if(!Dash||Tick==Warn)FaceSlash((Committed?RushAim.X:p.Center.X)>=NPC.Center.X?1:-1);
        NPC.damage=Dash?Strike(Touch):0;
        NPC.dontTakeDamage=Clock<78;
        if(Clock<78){NPC.velocity*=.8f;focus=p.Center;return;}
        int sign=Cycle%2==0?1:-1;
        if(Tick<Warn){
            int lockAt=Warn-(Charges?LockTicks:14);
            if(Tick<lockAt){
                float lead=!Signature?(Charges?4+Tier*2:Move==L?20:26):Skill switch{
                    3=>71+Tier, 6=>84+Tier, 4=>38+Tier,
                    _=>3+Tier*2
                };
                focus=Predict(p,lead*(Graded?.76f+.08f*refinement:1));
                if(OpeningPass)approach=Predict(p,4+Tier*2);
            }
            if(Committed){HoldLine();return;}
            if(Tick==lockAt&&SoulWorld.Host)NPC.netUpdate=true;
            float range=!Signature?(Move==L?205:Charges?238:310):Skill==0?190:Skill<=2?244:Skill==5?280:325;
            var pos=p.Center+new Vector2(sign*range,-84-48*Sin(Clock*.037f));
            Steer(pos,Tick<Warn-14?13+Tier*1.8f:1.25f,Tick<Warn-14);
        }
        if(Tick==Warn){
            var d=(focus-NPC.Center).SafeNormalize(Vector2.UnitX*NPC.direction);
            PlanSeries();
            NPC.velocity=Dash?Run()/RushTicks:Move==L?Vector2.Zero:d*(-4);
            NPC.netUpdate=true;
            if(SoulWorld.Host)Release(d);
        }
        // Release the arc after the first stroke. It takes the old delayed
        // return's place so the change doesn't add another stack of attacks.
        if(SideCut&&Tick==Warn+13&&SoulWorld.Host)
            Cut(DrawSide==0?p.Center-NPC.Center:Vector2.UnitX*DrawSide,false);
        if(Dash&&NPC.velocity.LengthSquared()<16)NPC.damage=0;
        if(Tick>=Warn+RushTicks&&Tick<=Warn+42){
            NPC.velocity*=.86f;
            if(Signature&&Tick==Warn+24&&SoulWorld.Host){
                Vector2 aim=(p.Center-NPC.Center).SafeNormalize(Vector2.UnitX);
                if(Skill==5&&Enraged&&(Cycle&1)==0){
                    // The shield's return stroke exposes a line for 20 ticks.
                    float eta=20+Math.Clamp(p.Distance(NPC.Center)/(13+Tier*.9f),6,38);
                    var strike=(Predict(p,eta)-NPC.Center).SafeNormalize(aim);
                    Fire(NPC.Center,strike,2,20,13);
                }
                // A half-health horizontal return is visible before it moves.
                // Jump, dive, or keep the other side of the collapsing cross open.
                if(Stage==4&&Enraged&&(Cycle&1)==0){
                    int side=p.velocity.X>.1f?1:p.velocity.X<-.1f?-1:sign;
                    var entry=p.Center+new Vector2(side*410,0);
                    Fire(entry,-side*Vector2.UnitX,4,26,13);
                }
                if(Stage==7)for(int i=0;i<(!Graded||refinement>=2?5:3);i++)Fire(NPC.Center,aim.RotatedBy((i-(!Graded||refinement>=2?2:1))*.31),3,10,9);
            }
        }
        if(Tick>Warn+42){
            Vector2 pos=p.Center+new Vector2(-sign*240,-80-30*Cos(Clock*.06f));
            Steer(pos,11+Tier*2,true);
        }
        EvasiveMotion(p);
        if(Enraged&&Tick==Span-14&&SoulWorld.Host){NPC.ai[1]+=13;NPC.netUpdate=true;}
    }
    private void Steer(Vector2 pos,float speed,bool follow){
        var v=pos-NPC.Center;
        if(follow) speed+=Math.Clamp((v.Length()-300)*.0375f,0,24);
        speed*=Fury;
        if(v.Length()>speed)v=v.SafeNormalize(Vector2.Zero)*speed;
        NPC.velocity=Vector2.Lerp(NPC.velocity,v,.18f);
    }
    private void ReleaseNova(){
        if(Death&&Stage==7&&(!Graded||refinement==3)&&(Enraged||Cycle%2==0)){
            // Between spokes is safe. The rays show their headings before
            // launch and the blades themselves wait 16 ticks at the sockets.
            for(int j=0;j<8;j++){
                Vector2 u=Vector2.UnitX.RotatedBy(NovaAngle+j*PI/4);
                Fire(NPC.Center+u*46,u,5,16,8);
            }
        }
    }
    private void Pattern(int skill,Vector2 d){
        int side=(Stage==7?Cycle/2:Cycle)%2==0?1:-1;
        switch(skill){
            case 0:
                // A single thrust. Below half life the copper echo follows
                // its original path once the dash has finished.
                if(Enraged)Fire(NPC.Center,d,0,24,8);
                break;
            case 1:
                if(Enraged||Tier>0)Fire(NPC.Center,d.RotatedBy(.30*side),0,6,7);
                break;
            case 2:
                Fire(NPC.Center,d,0,0,10);
                if(Enraged)Fire(NPC.Center,d.RotatedBy(.26*side),1,10,10);
                break;
            case 3:
                for(int k=0;k<4;k++){
                    Vector2 v=Vector2.UnitX.RotatedBy(MathHelper.PiOver4+MathHelper.PiOver2*k);
                    Fire(focus+v*280,-v,0,30+9*(k%2),10);
                }
                break;
            case 4:
                for(int i=-1;i<=1;i+=2)Fire(NPC.Center,d.RotatedBy(i*.26),i>0?0:1,0,10);
                break;
            case 5:
                for(int i=-1;i<=1;i+=2){
                    var at=focus+new Vector2(i*250,-200);
                    Fire(at,(focus-at).SafeNormalize(d),i<0?0:1,22,11);
                }
                break;
            case 6:
                for(int i=0;i<6;i++){
                    // Alternate the extra lane left/right. The central lane can
                    // never be a permanent safe spot. The gaps are 104px wide.
                    int center=(Cycle/12&1)==0?2:3;
                    var at=focus+new Vector2((i-center)*104,-320-24*(i%2));
                    Fire(at,Vector2.UnitY,0,26+Math.Min(i,5-i)*10,12);
                }
                break;
        }
    }
    private bool nextFractal;
    private byte terraIndex;
    // The host stamps one choice on the echo. Projectile AI carries that
    // choice for its whole flight, even when several echoes overlap.
    internal int EchoWeapon(int style){
        if(!TrialShot.IsEcho(style))return 0;
        return Stage switch{
            6=>TrialShot.Terra+terraIndex,
            7=>nextFractal?OrbitDeck.Fractal:OrbitDeck.Zenith,
            _=>0
        };
    }
    private void SpendEcho(int weapon){
        if(weapon is >=TrialShot.Terra and <=TrialShot.TrueLight)terraIndex=(byte)((terraIndex+1)%3);
        else if(weapon is OrbitDeck.Fractal or OrbitDeck.Zenith)nextFractal=!nextFractal;
    }
    private bool Fire(Vector2 at,Vector2 direction,int style,int delay,float speed,bool counter=false){
        var vel=direction*(speed+Tier*.9f)*(TrialShot.IsSpell(style)?1:Fury);
        // Enemy projectiles deal twice their stored damage. Touch already
        // incorporates our difficulty curve, so do not scale these a second time.
        float ratio=style switch {
            _ when TrialShot.IsEcho(style)=>Stage==3?.21f:Stage<=5?.255f:.30f,
            TrialShot.Reflection or TrialShot.Left or TrialShot.Right=>.31f,
            TrialShot.Flare or TrialShot.Rift=>.325f,
            TrialShot.DrawCut=>counter?.225f:Stage==3?.30f:.34f,
            TrialShot.Whip=>.39f,
            TrialShot.Spell=>Stage==5?.30f:.34f,TrialShot.Prism=>.40f,
            _=>mode==0?(style==3?.40f:.47f):style is 3 or 5?.345f:.425f
        };
        // Ritual damage is its own budget. All other styles preserve their share of Touch.
        int power=TrialShot.IsSpell(style)?
            (int)MathF.Ceiling(TrialScale.Lethal(Stage,Tier,mode,refinement,Touch)*.5f*(1+.0125f*Charge)):
            Strike(ShotDamage(ratio));
        if(DuelField.Bounded)at=DuelField.Clamp(at,DuelField.Bounds,16,16);
        int code=TrialShot.WithFace(style,Stage,Face)|(counter?TrialShot.CounterFlag:0);
        int weapon=EchoWeapon(style);
        code|=weapon<<TrialShot.WeaponShift;
        int id=Projectile.NewProjectile(NPC.GetSource_FromAI(),at,vel,ModContent.ProjectileType<TrialBlade>(),power,1,Main.myPlayer,NPC.whoAmI,delay,code);
        if(id>=Main.maxProjectiles)return false;
        if(weapon!=0)SpendEcho(weapon);
        return true;
    }
    public override bool PreDraw(SpriteBatch b,Vector2 screenPos,Color light){if(!RiteCanvas.Shows(this))RiteArt.Draw(b,this,screenPos);return false;}
}
[AutoloadBossHead] public sealed class TrialBlight:TrialAvatar { internal override int Stage=>2; }
[AutoloadBossHead] public sealed class TrialNight:TrialAvatar { internal override int Stage=>3; }
[AutoloadBossHead] public sealed class TrialHoly:TrialAvatar { internal override int Stage=>4; }
[AutoloadBossHead] public sealed class TrialHero:TrialAvatar { internal override int Stage=>5; }
[AutoloadBossHead] public sealed class TrialTerra:TrialAvatar { internal override int Stage=>6; }
[AutoloadBossHead] public sealed class TrialZenith:TrialAvatar { internal override int Stage=>7; }
public sealed partial class TrialBlade:ModProjectile {
    public override string Texture=>"ProjectZenith/Remnant/TrialBlade";
    public override void SetStaticDefaults(){
        ProjectileID.Sets.PlayerHurtDamageIgnoresDifficultyScaling[Type]=true;
        ProjectileID.Sets.DrawScreenCheckFluff[Type]=(int)TrialShot.Reach+128;
    }
    public override void SetDefaults(){
        retired=false;stops=returns=0;scored=null;terminal=false;traced=false;fractureSet=false;
        Projectile.width=Projectile.height=TrialSize.Shot;Projectile.hostile=true;
        Projectile.tileCollide=false;Projectile.ignoreWater=true;Projectile.timeLeft=145;Projectile.penetrate=-1;
    }
    // A barrage or a reflected pellet must not shelter its target from a
    // telegraphed strike. The channel does not turn the strike into true damage.
    internal static int ImpactSlot(int style)=>style is TrialShot.DrawCut or TrialShot.Whip or
        TrialShot.Spell or TrialShot.Prism or TrialShot.Well?ImmunityCooldownID.Bosses:ImmunityCooldownID.General;
    private bool fractureSet;
    private int Style=>TrialShot.Kind(Projectile);
    public override void ModifyHitPlayer(Player target,ref Player.HurtModifiers modifiers){
        if(TrialShot.IsSpell(Style)||Style==TrialShot.Well)RiteImpact.Fixed(ref modifiers,Projectile.damage);
    }
    public override void OnHitPlayer(Player target,Player.HurtInfo info){
        int index=(int)Projectile.ai[0];
        if((uint)index<Main.maxNPCs&&Main.npc[index] is {active:true,ModNPC:TrialAvatar owner})
        {
            if(Style==TrialShot.DrawCut)(scored??=new bool[Main.maxPlayers])[target.whoAmI]=true;
            TrialPressure.Inflict(target,owner,info);
            if(Style==TrialShot.Whip&&info.Damage>0)target.GetModPlayer<DuelImpulse>().Lash(owner);
            if(SoulWorld.Host&&TrialShot.Seed(Style,owner.Stage))Projectile.Kill();
        }
    }
    public override bool CanHitPlayer(Player target)=>DuelField.Allows(target.whoAmI)&&
        (Style!=TrialShot.DrawCut||scored==null||!scored[target.whoAmI]);
    public override bool ShouldUpdatePosition()=>!TrialShot.Stationary(Style)&&Projectile.ai[1]<=0 && Style is not (TrialShot.Whip or TrialShot.Prism);
    public override bool? CanDamage(){
        int t=TrialShot.Age(Projectile);
        if(TrialShot.Stationary(Style))return CanStrike()?null:false;
        if(Projectile.ai[1]>0)return false;
        if(Style==TrialShot.Whip && (t<8||t>19))return false;
        if(Style==TrialShot.Prism && (t<TrialShot.Charge||t>=TrialShot.Charge+TrialShot.Live))return false;
        return null;
    }
    public override void ModifyDamageHitbox(ref Rectangle hitbox){
        if(TrialShot.IsEcho(Style)||Style==TrialShot.Whip)return;
        int side=TrialSize.Core(Style);
        if(side!=TrialSize.Shot)hitbox=Utils.CenteredRectangle(Projectile.Center,new Vector2(side));
    }
    public override bool? Colliding(Rectangle projHitbox,Rectangle targetHitbox){
        // Only the bright core hits. Fading images, wing tips and tails never do.
        if(TrialShot.Stationary(Style))return CanStrike()&&InsideAttack(targetHitbox);
        if(TrialShot.IsEcho(Style))return Utils.CenteredRectangle(Projectile.Center,new Vector2(34,46)*TrialSize.Growth).Intersects(targetHitbox);
        if(Style is not (TrialShot.Spell or TrialShot.Whip or TrialShot.Prism))return null;
        int id=(int)Projectile.ai[0];
        if((uint)id>=Main.maxNPCs||Main.npc[id].ModNPC is not TrialAvatar a || CanDamage()==false)return false;
        Vector2 dir=Projectile.velocity.SafeNormalize(Vector2.UnitX);
        float dist=0;
        if(Style==TrialShot.Prism){
            return a.InRite&&(TrialShot.BeamHit(targetHitbox,a.NPC.Center,a.CastDir)||
                TrialShot.BeamHit(targetHitbox,a.NPC.Center,-a.CastDir));
        }
        if(Style==TrialShot.Spell){
            int age=TrialShot.Age(Projectile);
            if(!(a.InRite||a.Recovering||a.Spent)||age>=TrialShot.FlightTicks||DuelField.Bounded&&!DuelField.Bounds.Intersects(targetHitbox))return false;
            float side=TrialShot.SpellSize(a.Stage,age);
            var center=Projectile.Center;
            var last=traced?flightFrom:center;
            if(a.Stage is 3 or 5){
                Vector2 axis=dir*(side*(a.Stage==3?.44f:.37f));
                return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(),targetHitbox.Size(),
                    last-axis,center+axis,side*(a.Stage==3?.14f:.12f),ref dist);
            }
            var nearest=Vector2.Clamp(center,targetHitbox.TopLeft(),targetHitbox.BottomRight());
            float radius=side*(a.Stage switch{2=>.22f,6=>.25f,_=>.28f});
            return Vector2.DistanceSquared(nearest,center)<=radius*radius||
                (last!=center&&Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(),targetHitbox.Size(),last,center,2*radius,ref dist));
        }
        Vector2 hand=TrialShot.Anchor(a,dir),start=hand;
        for(int i=1;i<=TrialShot.Links;i++){
            Vector2 end=TrialShot.Cord(hand,dir,TrialShot.Length(a.Stage),TrialShot.Age(Projectile),i);
            bool clipped=DuelField.Trim(start,ref end);
            if(Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(),targetHitbox.Size(),start,end,11*TrialSize.Growth,ref dist))return true;
            if(clipped)break;
            start=end;
        }
        return false;
    }
    public override void AI(){
        int id=(int)Projectile.ai[0];
        if((uint)id>=Main.maxNPCs || !Main.npc[id].active||Main.npc[id].ModNPC is not TrialAvatar boss || !boss.NPC.HasValidTarget){
            Retire();return;
        }
        if(!fractureSet){
            CooldownSlot=ImpactSlot(Style);
            TrialFracture.ProjectileHit(Projectile,boss.Stage,Style);fractureSet=true;
        }
        int t=TrialShot.Age(Projectile);
        if(Style==TrialShot.Spell&&(terminal||t>=TrialShot.FlightTicks)){Retire();return;}
        if(Style==TrialShot.Return&&t>=88){Retire();return;}
        bool finishing=Style==TrialShot.Spell&&(boss.Recovering||boss.Spent);
        if(!finishing&&(boss.InRite!=TrialShot.IsSpell(Style)||boss.Recovering)||
            (Style==TrialShot.Whip&&t>=28)||(Style==TrialShot.Prism&&(boss.RiteFrame>=boss.RiteEnd||t>=TrialShot.Charge+TrialShot.Live+TrialShot.Fade))){
            Retire();return;
        }
        if(TrialShot.Stationary(Style)){UpdateAttack(boss);return;}
        if(Style==TrialShot.Prism){
            // The networked ritual clock is authoritative on every peer.
            Projectile.Center=boss.NPC.Center;
            Projectile.velocity=boss.CastDir;
        }
        if(Projectile.ai[1]>0)Projectile.ai[1]--;
        if(Projectile.ai[1]<=0){
            if(Style is TrialShot.Left or TrialShot.Right){
                if(TrialShot.Seed(Style,boss.Stage)){
                    Projectile.tileCollide=true;
                    if(t>=TrialImpact.FlightEnd){Projectile.Kill();return;}
                }
                // Brief guided flight then a straight, committed throw.
                if(t<=25){
                    var aim=Main.player[boss.NPC.target].Center-Projectile.Center;
                    float change=MathHelper.WrapAngle(aim.ToRotation()-Projectile.velocity.ToRotation());
                    Projectile.velocity=Projectile.velocity.RotatedBy(Math.Clamp(change,-.082f,.082f));
                    if(t==25&&SoulWorld.Host)Projectile.netUpdate=true;
                }
            }else if(Style==TrialShot.Spell){
                Travel(boss.Stage,t);
            }
        }
        Projectile.rotation=Projectile.velocity.ToRotation();
        if(!Main.dedServ)Lighting.AddLight(Projectile.Center,.12f,.22f,.26f);
    }
    public override bool PreDraw(ref Color lightColor){
        int i=(int)Projectile.ai[0];
        if((uint)i<Main.maxNPCs && Main.npc[i].ModNPC is TrialAvatar boss&&(!TrialShot.Sampled(Projectile,boss)||!RiteCanvas.Shows(boss)))RiteArt.Blade(Projectile,boss);
        return false;
    }
}

