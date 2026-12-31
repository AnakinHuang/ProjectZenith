using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using RushList=System.Collections.Generic.List<(int id,int time,System.Action<int> spawn,int wait,bool sound,float dim,int[] allowed,int[] after)>;

namespace ProjectZenith.Common;

// Optional integration. Calamity owns the stage, countdown, network packets,
// completion ratio, first/repeat dialogue selection and final reward.
public sealed class RushFinale:ModSystem {
    private const BindingFlags Static=BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
    private static FieldInfo active,stage;
    private static MethodInfo dialogue;
    private static object bridge;
    private static int last=-1;
    private static Action<NPC> finish;
    private static bool installed,cross;
    private static int speech,beat;
    private static FieldInfo countdown,fast;
    internal static int Speech=>speech;
    internal static bool Active=>active?.GetValue(null) is true;
    internal static bool Last=>installed&&Active&&stage.GetValue(null) is int at&&at==last;
    internal static int Life(int normal)=>(int)Math.Clamp((6L*normal+2)/5,1,int.MaxValue);
    public override void PostSetupContent(){
        if(!ModLoader.TryGetMod("CalamityMod",out var cal))return;
        var rush=cal.Code.GetType("CalamityMod.Events.BossRushEvent");
        active=rush?.GetField("BossRushActive",Static);
        stage=rush?.GetField("BossRushStage",Static);
        if(active==null||stage==null||!cal.TryFind<ModNPC>("SupremeCalamitas",out var witch)){
            Mod.Logger.Warn("Boss Rush API unavailable. The Remnant trial remains available.");return;
        }
        var voice=cal.Code.GetType("CalamityMod.Systems.BossRushDialogueSystem");
        dialogue=voice?.GetMethod("StartDialogue",Static);
        var line=voice?.GetNestedType("BossRushDialogueEvent",BindingFlags.Public|BindingFlags.NonPublic);
        var ctor=line?.GetConstructor(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic,
            null,[typeof(string),typeof(int),typeof(Func<bool>)],null);
        if(cal.Call("GetBossRushEntries") is not RushList entries||entries.Count==0||
            rush.GetField("BossDeathEffects",Static)?.GetValue(null) is not IDictionary<int,Action<NPC>> deaths||
            !deaths.TryGetValue(entries[^1].id,out finish)||finish==null||dialogue==null||ctor==null||
            voice.GetField("BossRushDialogue",Static)?.GetValue(null) is not IDictionary lines){
            Mod.Logger.Warn("Unknown Boss Rush roster or dialogue API. Kept the original finale.");return;
        }
        int previous=entries[^1].id;
        cross=ModLoader.HasMod("FargowiltasCrossmod")&&ModLoader.TryGetMod("FargowiltasSouls",out var souls)&&
            souls.TryFind<ModNPC>("MutantBoss",out var mutant)&&previous==mutant.Type;
        countdown=rush.GetField("BossRushSpawnCountdown",Static);
        fast=voice.GetField("GottaGoFast",Static);
        if(previous!=witch.Type&&(!cross||countdown==null)){
            Mod.Logger.Warn("Unrecognised Boss Rush ending. Kept the installed roster.");return;
        }
        int god=ModContent.NPCType<ZenithGod>();
        if(entries.Exists(e=>e.id==god)||!entries.Exists(e=>e.id==witch.Type)){
            Mod.Logger.Warn("Boss Rush roster has already been replaced. No duplicate Zenith God added.");return;
        }
        var phase=dialogue.GetParameters()[0].ParameterType;
        int unused=2048;
        do{bridge=Enum.ToObject(phase,unused++);}while(lines.Contains(bridge));
        Array sequence=Array.CreateInstance(line,3);
        string[] words=["First","Second","Third"];
        for(int i=0;i<words.Length;i++)
            sequence.SetValue(ctor.Invoke(["Mods.ProjectZenith.Rush."+words[i],i==2?120:162,null]),i);
        // The previous final callback plays the *ending*. It must run only
        // once, on the new last death, before Calamity sets downedBossRush.
        // Every original spawn delegate, time override and multipart list is preserved.
        var original=new RushList(entries);
        entries.Add((god,0,Spawn,180,true,.28f,[god,ModContent.NPCType<CrownWyrm>()],null));
        try{
            if(!cross)lines.Add(bridge,sequence);
            Commit(cal,"SetBossRushEntries",entries);
            Commit(cal,"CreateCustomDeathEffectForBossRush",previous,(Action<NPC>)Interlude);
            Commit(cal,"CreateCustomDeathEffectForBossRush",god,(Action<NPC>)Finish);
            var verify=cal.Call("GetBossRushEntries") as RushList;
            if(verify==null||verify.Count!=entries.Count||verify[^1].id!=god||
                !deaths.ContainsKey(god)||deaths[previous]!=(Action<NPC>)Interlude)
                throw new InvalidOperationException("Boss Rush entry was not retained");
            last=entries.Count-1;installed=true;
            Mod.Logger.Info($"Boss Rush · Zenith God is entry {last+1}. Native first/repeat endings deferred.");
        }catch(Exception ex){
            if(!cross)lines.Remove(bridge);
            deaths[previous]=finish;deaths.Remove(god);
            cal.Call("SetBossRushEntries",original);
            Mod.Logger.Warn("Restored the prior Boss Rush roster: "+ex.Message);
        }
    }
    private static void Commit(Mod cal,string name,params object[] values){
        var args=new object[values.Length+1];args[0]=name;
        Array.Copy(values,0,args,1,values.Length);
        if(cal.Call(args) is Exception failure)throw failure;
    }
    private static void Interlude(NPC previous){
        if(!Last||!SoulWorld.Host)return;
        if(!cross){dialogue.Invoke(null,[bridge]);return;}
        // Souls DLC replaces Tick, swallowing every unknown dialogue phase.
        // Pace these three localised messages on the host's actual countdown.
        beat=fast?.GetValue(null) is true?40:150;
        speech=1;countdown.SetValue(null,3*beat);
        Say("Mutant");
    }
    public override void PostUpdateWorld(){
        if(speech==0)return;
        if(!Last||!SoulWorld.Host||DuelField.Running){speech=0;return;}
        int left=(int)countdown.GetValue(null);
        if(speech==1&&left<=2*beat){Say("Second");speech=2;}
        if(left<=beat){Say("Third");speech=0;}
    }
    public override void ClearWorld()=>speech=0;
    private static void Finish(NPC npc){
        if(cross&&SoulWorld.Host)Say("Home");
        finish(npc);
    }
    private static void Say(string key,params object[] args){
        var text=Terraria.Localization.NetworkText.FromKey("Mods.ProjectZenith.Rush."+key,args);
        Color color=new(238,206,138);
        if(Main.netMode==NetmodeID.Server)Terraria.Chat.ChatHelper.BroadcastChatMessage(text,color);
        else if(!Main.dedServ)Main.NewText(text.ToString(),color);
    }
    private static void Spawn(int type){
        if(!SoulWorld.Host||type!=ModContent.NPCType<ZenithGod>()||!Last||TrialFight.Active)return;
        if(DuelField.Running||SoulWorld.Awakening>0)return;
        var middle=new Vector2(Main.maxTilesX*8,Main.maxTilesY*8);
        Player leader=null;
        foreach(var p in Main.ActivePlayers)if(!p.dead&&!p.ghost&&
            (leader==null||p.DistanceSQ(middle)<leader.DistanceSQ(middle)))leader=p;
        if(leader==null||!DuelField.RushRoster(leader))return;
        if(!ZenithGod.Start(null,leader,true)){DuelField.Finish();return;}
        speech=0;Say("Last",last+1);
    }
    public override void Unload(){
        active=stage=countdown=fast=null;cross=false;speech=0;dialogue=null;bridge=null;finish=null;installed=false;last=-1;
    }
}

internal static partial class DuelField {
    // Boss Rush uses its current arena. Do not consume seals, move bystanders,
    // require character progression or send fighters back to the Remnant.
    internal static bool RushRoster(Player leader){
        if(!SoulWorld.Host||!RushFinale.Last||Running||!leader.active||leader.dead||leader.ghost)return false;
        const int span=96;
        var tile=leader.Center.ToTileCoordinates();
        int edge=Border+span,top=Border+Height(span);
        if(Main.maxTilesX<2*edge||Main.maxTilesY<2*top)return false;
        Reset();
        Centre=new(Math.Clamp(tile.X,edge,Main.maxTilesX-edge),
            Math.Clamp(tile.Y-6,top,Main.maxTilesY-top));
        Radius=Goal=span;Stage=8;Leader=leader.whoAmI;
        LockRules();
        if(!Fits(leader.position,leader)){
            // Edge of the world. Recenter in legal world coordinates while
            // retaining the native fight location.
            Centre=new(Math.Clamp(tile.X,span+1,Main.maxTilesX-span-1),
                Math.Clamp(tile.Y,Height(span)+1,Main.maxTilesY-Height(span)-1));
        }
        foreach(var p in Main.ActivePlayers)if(!p.dead&&!p.ghost&&Fits(p.position,p))
            joined[p.whoAmI]=true;
        if(!Member(Leader)){Reset();return false;}
        return true;
    }
}

public sealed partial class ZenithGod {
    internal bool Rush {get;private set;}
    internal bool Curtain {get;private set;}
    private bool released;
    private void StartRush(){
        Rush=true;
        // Calamity 2.2.4's last boss, 750k -> 900k / 1200k -> 1440k.
        // Apply once to the final live pool, after difficulty and party sizing.
        NPC.life=NPC.lifeMax=RushFinale.Life(NPC.lifeMax);
    }
    internal bool HoldRush(){
        if(!Rush||released)return false;
        NPC.life=1;NPC.damage=0;NPC.velocity=Vector2.Zero;NPC.dontTakeDamage=true;NPC.netUpdate=true;
        if(!Curtain&&SoulWorld.Host){
            Curtain=true;Conclude(true);
        }
        return true;
    }
    internal void ReleaseRush(){
        if(!SoulWorld.Host||!Curtain||released||!RushFinale.Last||!NPC.active)return;
        released=true;NPC.dontTakeDamage=false;NPC.life=0;
        // Use the real NPC death path. The native global advances the stage,
        // synchronises it and creates exactly one terminal reward effect.
        NPC.checkDead();
        NPC.netUpdate=true;
    }
    internal void AbortRush(){
        ClearShots();NPC.active=false;NPC.netUpdate=true;SoulWorld.Awakening=0;
        if(Main.netMode==NetmodeID.Server)NetMessage.SendData(MessageID.SyncNPC,-1,-1,null,NPC.whoAmI);
        foreach(var p in Main.ActivePlayers)
            if(p.GetModPlayer<FarewellMemory>().Encounter==Battle)p.GetModPlayer<FarewellMemory>().Watch(0);
        DuelField.Finish();SoulWire.Broadcast();
    }
}

