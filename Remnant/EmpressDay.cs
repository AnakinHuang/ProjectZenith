using System;
using System.IO;
using Terraria;
using Terraria.ModLoader.IO;
using static ProjectZenith.Common.Chapters;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

// A separate record per Empress. Observe the host's actual health deltas;
// HitEffect runs before checkDead, PreAI also sees damage from ticking debuffs.
public sealed partial class EmpressDay : GlobalNPC
{
    public override bool InstancePerEntity => true;
    public override bool AppliesToEntity(NPC npc, bool lateInstantiation) => npc.type == NPCID.HallowBoss;
    private int last = -1;
    private bool dayDamage, nightDamage;
    internal void Begin(int life){
        last = life;
        dayDamage = nightDamage = false;
    }
    internal void Sample(int life, bool day){
        if(last > 0 && life < last){
            if(day) dayDamage = true;
            else nightDamage = true;
        }
        last = life;
    }
    internal bool OnlyDay => dayDamage && !nightDamage;
    internal bool TookDamage => dayDamage || nightDamage;
    internal bool Radiant {get;private set;}
    private bool nativeReduction;
    private int armour;
    private float reduction;
    internal static bool LightOpen=>!SoulWorld.RadiantVictory&&((SoulWorld.Collected|SoulWorld.Loose|SoulWorld.Offered)&B(Sun))==0;
    private static bool Rush()=>ModLoader.TryGetMod("CalamityMod",out var cal)&&
        cal.Code.GetType("CalamityMod.Events.BossRushEvent")?.GetField("BossRushActive")?.GetValue(null) is true;
    internal static bool ValidSite(Player p)=>p!=null&&p.active&&!p.dead&&!p.ghost&&Main.dayTime&&p.ZoneHallow&&!Rush();
    internal static (int hp,int def,float dr) Profile(int party){
        int? local=TrialParty.RadiantCount();
        if(ModContent.TryFind<ModNPC>("CalamityMod/PrimordialWyrmHead",out var wyrm)){
            // A fresh sample picks up the current difficulty, world settings, player
            // count and Calamity's health boost exactly once. No live NPC is spawned.
            var sample=new NPC();
            sample.SetDefaults(wyrm.Type,new NPCSpawnParams{playerCountForMultiplayerDifficultyOverride=local});
            float dr=TrialArmour.BaseDR(sample);
            return (sample.lifeMax,sample.defDefense is >0 and <500?sample.defDefense:100,dr is >0 and <.8f?dr:.40f);
        }
        var final=FinalRules.Current().Budget(local??Math.Max(1,party));
        return ((int)Math.Round(final.hp*.70),Math.Max(1,final.armor-24),.30f);
    }
    private static (int hp,int def,float dr) Budget(NPC npc){
        int party=0;
        foreach(var v in Main.ActivePlayers)if(!v.dead&&v.Distance(npc.Center)<4800)party++;
        return Profile(party);
    }
    private void Empower(NPC npc){
        var stats=Budget(npc);
        Radiant=true;
        SetProfile(npc,stats.hp,stats.def,stats.dr);
    }
    private void SetProfile(NPC npc,int hp,int defense,float dr){
        npc.life=npc.lifeMax=hp;
        npc.defense=npc.defDefense=armour=defense;
        reduction=dr;
        nativeReduction=TrialArmour.SetDayDR(npc,reduction);
        Begin(npc.life);npc.netUpdate=true;
    }
    public override void OnSpawn(NPC npc,IEntitySource source){
        Begin(npc.life);
        if(!SoulWorld.Host||source is not EntitySource_BossSpawn spawn)return;
        if(Main.dayTime?!LightOpen:!DarkOpen)return;
        Player p=spawn.Target as Player;
        // A lacewing can have an unset target. Never use an unrelated geared
        // spectator when the engine has identified the summoning player.
        if(p==null||!p.active||p.whoAmI>=Main.maxPlayers){
            int closest=Player.FindClosest(npc.position,npc.width,npc.height);
            if((uint)closest>=Main.maxPlayers)return;
            p=Main.player[closest];
        }
        if(Main.dayTime?!ValidSite(p):p.dead||p.ghost||DuelField.Running||SoulWorld.Awakening>0||Rush())return;
        var j=SoulWorld.For(p);SoulWorld.Record(p,j);
        if(!j.Complete)return;
        if(Main.dayTime)Empower(npc);
        else Split(npc,p);
    }
    // A pre-B5 light receipt is not evidence of an empowered kill. Keep normal
    // lacewings untouched and offer the older world a separate first challenge.
    internal static bool Legacy=>!SoulWorld.RadiantVictory&&((SoulWorld.Collected|SoulWorld.Offered)&B(Sun))!=0;
    internal static void Summon(Player p,bool legacy=false){
        const int seal=TrialSeal.Sunrise;
        if(!SoulWorld.Host||!ValidSite(p)||TrialFight.Busy()||DuelField.Running||SoulWorld.Awakening>0)return;
        if(legacy?(!Legacy||!SoulWorld.For(p).Complete):!TrialSeal.Unlocked(seal))return;
        int slot=legacy?TrialSeal.Find(p,ItemID.EmpressButterfly):TrialSeal.Slot(p,seal);
        if(slot<0)return;
        int at=NPC.NewNPC(p.GetSource_ItemUse(p.inventory[slot]),
            (int)p.Center.X,Math.Max(80,(int)p.Center.Y-200),NPCID.HallowBoss,1,Target:p.whoAmI);
        if((uint)at>=Main.maxNPCs||Main.npc[at] is not {active:true,type:NPCID.HallowBoss} n)return;
        n.GetGlobalNPC<EmpressDay>().Empower(n);
        n.timeLeft*=20;
        TrialSeal.SpendAt(p,slot);
        if(Main.netMode==NetmodeID.Server)NetMessage.SendData(MessageID.SyncNPC,-1,-1,null,at);
        SoulWire.Voice("Sunlit");
    }
    public override void ModifyTypeName(NPC npc,ref string typeName){
        if(Fractal)typeName=T("第一分形 · 光之女皇","First Fractal · Empress of Light");
        else if(Radiant)typeName=T("天顶 · 光之女皇","Zenith · Empress of Light");
    }
    public override void ModifyIncomingHit(NPC npc,ref NPC.HitModifiers modifiers){
        if((Radiant||Fractal)&&!nativeReduction)modifiers.FinalDamage*=1f-reduction;
    }
    public override void SendExtraAI(NPC npc,BitWriter bits,BinaryWriter w){
        bits.WriteBit(Radiant);bits.WriteBit(Fractal);
        if(!Radiant&&!Fractal)return;
        if(Fractal){
            w.Write(bond);w.Write((byte)otherSlot);w.Write(combinedMax);bits.WriteBit(lastHalf);
        }
        w.Write(npc.lifeMax);w.Write(npc.life);w.Write(armour);w.Write(reduction);
    }
    public override void ReceiveExtraAI(NPC npc,BitReader bits,BinaryReader r){
        Radiant=bits.ReadBit();bond=0;
        if(bits.ReadBit()){
            bond=r.ReadUInt32();otherSlot=r.ReadByte();combinedMax=r.ReadInt32();lastHalf=bits.ReadBit();
            npc.BossBar=ModContent.GetInstance<RemnantLifeBar>();
        }
        if(!Radiant&&!Fractal)return;
        npc.lifeMax=r.ReadInt32();npc.life=r.ReadInt32();npc.defense=npc.defDefense=armour=r.ReadInt32();reduction=r.ReadSingle();
        nativeReduction=TrialArmour.SetDayDR(npc,reduction);
    }
    private void Observe(NPC npc){
        if(SoulWorld.Host) Sample(npc.life, Main.dayTime);
    }
    public override bool PreAI(NPC npc){
        if(Fractal&&!NightContinues(npc))return false;
        Observe(npc);return true;
    }
    public override void PostAI(NPC npc){
        if(Radiant||Fractal){
            npc.defense=npc.defDefense=armour;
            if(nativeReduction&&Math.Abs(TrialArmour.BaseDR(npc)-reduction)>.0001f)TrialArmour.SetDayDR(npc,reduction);
        }
        Observe(npc);
    }
    public override void HitEffect(NPC npc, NPC.HitInfo hit) => Observe(npc);
    internal static int Resolve(NPC npc){
        if(npc.type != NPCID.HallowBoss)
            return SoulWorld.Special(npc.type,Chapters.Cal,Main.dayTime,false);
        bool vanilla = npc.AI_120_HallowBoss_IsGenuinelyEnraged();
        if(npc.TryGetGlobalNPC<EmpressDay>(out var log)){
            if(log.Fractal)return log.NightClear?Chapters.Moon:-1;
            log.Observe(npc);
            if(log.TookDamage)return log.OnlyDay?Chapters.Sun:-1;
            if(log.Radiant&&!vanilla)return -1;
        }
        // An external kill with no observable hit history uses the native
        // Terraprisma condition, which does not ask the current time again.
        return SoulWorld.Special(npc.type,Chapters.Cal,Main.dayTime,vanilla);
    }
}
