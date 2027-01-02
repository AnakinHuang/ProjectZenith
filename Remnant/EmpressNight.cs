using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using static ProjectZenith.Common.Chapters;

namespace ProjectZenith.Common;

// A server-issued pair belongs to this summon only. Never recover a missing
// half by searching for another Empress of the same type.
public sealed partial class EmpressDay {
    private static uint serial;
    private uint bond;
    private int otherSlot=-1, combinedMax;
    private bool lastHalf, cleared;
    internal bool Fractal=>bond!=0;
    internal static bool DarkOpen=>!Chapters.Cal&&((SoulWorld.Collected|SoulWorld.Loose|SoulWorld.Offered)&B(Moon))==0;
    internal bool NightClear=>Fractal&&lastHalf&&cleared&&!Main.dayTime&&!Chapters.Cal;
    private NPC Partner(NPC self){
        if(!Fractal||lastHalf||(uint)otherSlot>=Main.maxNPCs||otherSlot==self.whoAmI)return null;
        var other=Main.npc[otherSlot];
        return other is {active:true,type:NPCID.HallowBoss}&&other.TryGetGlobalNPC<EmpressDay>(out var half)&&
            half.bond==bond&&half.otherSlot==self.whoAmI&&!half.lastHalf?other:null;
    }
    internal bool Bar(NPC npc,out int life,out int max){
        life=npc.life;max=combinedMax;
        if(!Fractal||max<=0)return false;
        if(Partner(npc) is {} other)life+=Math.Max(0,other.life);
        return true;
    }
    private void BindHalf(NPC npc,NPC other,uint id,int life,(int hp,int def,float dr) profile){
        bond=id;otherSlot=other.whoAmI;combinedMax=profile.hp;
        npc.BossBar=ModContent.GetInstance<RemnantLifeBar>();
        SetProfile(npc,life,profile.def,profile.dr);
    }
    private void Split(NPC npc,Player owner){
        // Preserve vanilla phase, projectile and contact damage. Offset the
        // second attack sequence by two native actions, not a faster AI clock.
        foreach(var live in Main.ActiveNPCs)
            if(live!=npc&&live.type==NPCID.HallowBoss)return;
        var profile=Budget(npc);
        var origin=npc.Center;
        float middle=MathHelper.Clamp(origin.X,480,Main.maxTilesX*16-480);
        var apart=new Vector2(188,0);
        int slot=NPC.NewNPC(npc.GetSource_FromAI(),(int)(middle+apart.X),(int)origin.Y,
            NPCID.HallowBoss,1,ai2:2,Target:owner.whoAmI);
        if((uint)slot>=Main.maxNPCs||Main.npc[slot] is not {active:true,type:NPCID.HallowBoss} twin){
            SoulWire.Voice("NightFull",owner);
            return;
        }
        var hub=new Vector2(middle,origin.Y);
        npc.Center=hub-apart;twin.Center=hub+apart;
        twin.timeLeft*=20;
        if(++serial==0)serial++;
        int half=profile.hp/2;
        BindHalf(npc,twin,serial,profile.hp-half,profile);
        twin.GetGlobalNPC<EmpressDay>().BindHalf(twin,npc,serial,half,profile);
        SyncHalf(twin);
        Mod.Logger.Debug($"[PZ fractal] start pair={bond} hp={combinedMax} defense={armour} dr={reduction:F2}");
    }
    private static void SyncHalf(NPC npc){
        npc.netUpdate=true;
        if(Main.netMode==NetmodeID.Server)NetMessage.SendData(MessageID.SyncNPC,-1,-1,null,npc.whoAmI);
    }
    private static void RetireHalf(NPC npc){
        npc.life=0;npc.active=false;SyncHalf(npc);
    }
    private bool NightContinues(NPC npc){
        if(!SoulWorld.Host)return !Main.dayTime;
        var other=Partner(npc);
        bool alive=false;
        foreach(var p in Main.ActivePlayers)
            if(!p.dead&&!p.ghost&&p.statLife>0){alive=true;break;}
        if(!Main.dayTime&&alive&&(lastHalf||other!=null))return true;
        // No loot, progression or daytime enrage on sunrise, wipe or despawn.
        if(other!=null)RetireHalf(other);
        RetireHalf(npc);
        if(Main.dayTime&&alive)SoulWire.Voice("NightDawn");
        Mod.Logger.Debug($"[PZ fractal] cancel pair={bond} dawn={Main.dayTime} living={alive} last={lastHalf}");
        return false;
    }
    public override bool CheckDead(NPC npc){
        if(!Fractal||!SoulWorld.Host)return true;
        if(!npc.active||!NightContinues(npc))return false;
        if(lastHalf){
            cleared=true;
            Mod.Logger.Debug($"[PZ fractal] clear pair={bond}");
            return true;
        }
        var other=Partner(npc);
        var survivor=other.GetGlobalNPC<EmpressDay>();
        survivor.lastHalf=true;
        // Preserve participation for either body, including separate co-op
        // targets and simultaneous lethal hits. Only the survivor enters
        // vanilla kill credit, bags, bestiary and the world soul ledger.
        foreach(var p in Main.ActivePlayers){
            int i=p.whoAmI;
            if(npc.playerInteraction[i]||npc.lastInteraction==i)other.playerInteraction[i]=true;
        }
        RetireHalf(npc);SyncHalf(other);
        Mod.Logger.Debug($"[PZ fractal] half pair={bond} remaining={other.life}");
        return false;
    }
    public override bool PreKill(NPC npc)=>!Fractal||NightClear;
}
