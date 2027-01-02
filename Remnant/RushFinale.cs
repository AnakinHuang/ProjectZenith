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
public sealed partial class RushFinale:ModSystem {
    private const BindingFlags Static=BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
    private static FieldInfo active,stage;
    private static MethodInfo dialogue;
    private static object bridge;
    private static int last=-1,auricIndex=-1,beforeAuric=-1,afterAuric=-1;
    private static Action<NPC> finish;
    private static bool installed,cross;
    private static int speech,beat;
    private static FieldInfo countdown,fast;
    internal static int Speech=>speech;
    internal static bool Active=>active?.GetValue(null) is true;
    internal static bool Auric=>installed&&auricIndex>=0&&Active&&stage.GetValue(null) is int at&&at==auricIndex;
    internal static bool Last=>installed&&last>=0&&Active&&stage.GetValue(null) is int at&&at==last;
    internal static int Life(int normal)=>(int)Math.Clamp((6L*normal+2)/5,1,int.MaxValue);
    public override void PostSetupContent(){
        if(!ModLoader.TryGetMod("CalamityMod",out var cal))return;
        var rush=cal.Code.GetType("CalamityMod.Events.BossRushEvent");
        active=rush?.GetField("BossRushActive",Static);
        stage=rush?.GetField("BossRushStage",Static);
        if(active==null||stage==null||!cal.TryFind<ModNPC>("SupremeCalamitas",out var witch)){
            Mod.Logger.Warn("Boss Rush API unavailable. The Remnant trial remains available.");return;
        }
        var config=ModContent.GetInstance<ZenithBalance>();
        bool addGod=config.ZenithRushFinale,addArmor=config.AuricRush;
        if(!addGod&&!addArmor)return;
        if(cal.Call("GetBossRushEntries") is not RushList entries||entries.Count==0){
            Mod.Logger.Warn("Unknown Boss Rush roster. No changes made.");return;
        }
        int previous=entries[^1].id;
        cross=ModLoader.HasMod("FargowiltasCrossmod")&&ModLoader.TryGetMod("FargowiltasSouls",out var souls)&&
            souls.TryFind<ModNPC>("MutantBoss",out var mutant)&&previous==mutant.Type;
        countdown=rush.GetField("BossRushSpawnCountdown",Static);
        int god=ModContent.NPCType<ZenithGod>(),armor=TrialFight.TypeFor(7);
        if(entries.Exists(e=>e.id==god||e.id==armor)){
            Mod.Logger.Warn("The roster already includes a Zenith trial. Kept the installed roster.");return;
        }
        // Insert by identity. A modded roster can put other encounters
        // between Yharon and Draedon, or replace either one.
        int slot=cal.TryFind<ModNPC>("Draedon",out var engineer)?entries.FindIndex(e=>e.id==engineer.Type):-1;
        int yharon=cal.TryFind<ModNPC>("Yharon",out var dragon)?entries.FindIndex(e=>e.id==dragon.Type):-1;
        if(addArmor&&(yharon<0||slot<=yharon)){
            Mod.Logger.Warn("Auric trial skipped. Unable to identify the Yharon / Draedon interval.");
            addArmor=false;
        }
        IDictionary<int,Action<NPC>> deaths=null;
        IDictionary lines=null;
        Array sequence=null;
        if(addGod){
            var voice=cal.Code.GetType("CalamityMod.Systems.BossRushDialogueSystem");
            dialogue=voice?.GetMethod("StartDialogue",Static);
            fast=voice?.GetField("GottaGoFast",Static);
            var line=voice?.GetNestedType("BossRushDialogueEvent",BindingFlags.Public|BindingFlags.NonPublic);
            var ctor=line?.GetConstructor(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic,
                null,[typeof(string),typeof(int),typeof(Func<bool>)],null);
            deaths=rush.GetField("BossDeathEffects",Static)?.GetValue(null) as IDictionary<int,Action<NPC>>;
            lines=voice?.GetField("BossRushDialogue",Static)?.GetValue(null) as IDictionary;
            if(previous!=witch.Type&&(!cross||countdown==null)||!entries.Exists(e=>e.id==witch.Type)||
                deaths==null||!deaths.TryGetValue(previous,out finish)||finish==null||deaths.ContainsKey(god)||
                dialogue==null||ctor==null||lines==null){
                Mod.Logger.Warn("Unrecognised Boss Rush ending. Kept the installed finale.");
                addGod=false;
            }else if(!cross){
                var phase=dialogue.GetParameters()[0].ParameterType;
                int unused=2048;
                do{bridge=Enum.ToObject(phase,unused++);}while(lines.Contains(bridge));
                sequence=Array.CreateInstance(line,3);
                string[] words=["First","Second","Third"];
                for(int i=0;i<words.Length;i++)
                    sequence.SetValue(ctor.Invoke(["Mods.ProjectZenith.Rush."+words[i],i==2?120:162,null]),i);
            }
        }
        if(!addGod&&!addArmor)return;
        var original=new RushList(entries);
        if(addArmor)entries.Insert(slot,(armor,0,SpawnAuric,180,true,.20f,[armor,ModContent.NPCType<TrialDragon>()],null));
        if(addGod)entries.Add((god,0,Spawn,180,true,.28f,[god,ModContent.NPCType<CrownWyrm>()],null));
        try{
            if(sequence!=null)lines.Add(bridge,sequence);
            Commit(cal,"SetBossRushEntries",entries);
            if(addGod){
                // Transfer the previous ending only when adding a new last death.
                Commit(cal,"CreateCustomDeathEffectForBossRush",previous,(Action<NPC>)Interlude);
                Commit(cal,"CreateCustomDeathEffectForBossRush",god,(Action<NPC>)Finish);
            }
            var verify=cal.Call("GetBossRushEntries") as RushList;
            if(verify==null||verify.Count!=entries.Count||addArmor&&verify[slot].id!=armor||
                verify[^1].id!=(addGod?god:previous)||addGod&&
                (!deaths.ContainsKey(god)||deaths[previous]!=(Action<NPC>)Interlude))
                throw new InvalidOperationException("Boss Rush entry was not retained");
            auricIndex=addArmor?slot:-1;last=addGod?entries.Count-1:-1;installed=true;
            if(addArmor){
                beforeAuric=entries[auricIndex-1].id;
                afterAuric=entries[auricIndex+1].id;
            }
            if(addArmor)Mod.Logger.Info($"Boss Rush · Auric trial is entry {auricIndex+1} before Draedon.");
            if(addGod)Mod.Logger.Info($"Boss Rush · Zenith God is entry {last+1}. Native first/repeat endings deferred.");
        }catch(Exception ex){
            if(sequence!=null)lines.Remove(bridge);
            if(addGod){deaths[previous]=finish;deaths.Remove(god);}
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
        RememberParty(previous);
        if(!cross){dialogue.Invoke(null,[bridge]);return;}
        // Souls DLC replaces Tick, swallowing every unknown dialogue phase.
        // Pace these three localised messages on the host's actual countdown.
        beat=fast?.GetValue(null) is true?40:150;
        speech=1;countdown.SetValue(null,3*beat);
        Say("Mutant");
    }
    // Calamity may advance the stage before or after GlobalNPC.OnKill.
    // Observe the actual predecessor without replacing its death effects.
    private static bool AuricHandoff=>installed&&auricIndex>0&&Active&&
        stage.GetValue(null) is int at&&(at==auricIndex-1||at==auricIndex);
    internal static bool ReleaseAuric=>!Active||afterAuric>=0&&NPC.AnyNPCs(afterAuric);
    internal static void RememberAuricParty(NPC npc){
        if(npc.type==beforeAuric&&SoulWorld.Host&&AuricHandoff)RememberParty(npc);
    }
    public override void PostUpdateWorld(){
        if((haveFight||party.Count!=0)&&!Last&&!AuricHandoff)ForgetParty();
        if(speech==0)return;
        if(!Last||!SoulWorld.Host||DuelField.Running){speech=0;return;}
        int left=(int)countdown.GetValue(null);
        if(speech==1&&left<=2*beat){Say("Second");speech=2;}
        if(left<=beat){Say("Third");speech=0;}
    }
    public override void ClearWorld(){speech=0;ForgetParty();}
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
    private static void SpawnAuric(int type){
        if(!SoulWorld.Host||type!=TrialFight.TypeFor(7)||!Auric||TrialFight.Active||
            DuelField.Running||SoulWorld.Awakening>0)return;
        var leader=ChooseLeader();
        if(leader==null)return;
        bool requested=DuelField.Planned;
        var fighters=Roster(leader,requested);
        if(!DuelField.RushRoster(leader,fighters,out var spawn,auric:true))return;
        if(!TrialFight.Start(null,leader,7,spawn)){DuelField.Finish();return;}
        foreach(var p in fighters)DuelField.Ground(p);
        ForgetParty();
        ModContent.GetInstance<RushFinale>().Mod.Logger.Debug($"[PZ auric] start leader={leader.whoAmI} members={fighters.Count} requested={requested} walls={DuelField.Walls} span={DuelField.Radius} distance={leader.Distance(spawn):F0} clear={DuelField.Safe(Main.npc[DuelField.Boss].position,TrialSize.Width,TrialSize.Height)}");
        if(requested&&!DuelField.Walls)Say("AuricNoRoom");
        Say("Auric");Say("Seventh",auricIndex+1);
    }
    private static void Spawn(int type){
        if(!SoulWorld.Host||type!=ModContent.NPCType<ZenithGod>()||!Last||TrialFight.Active)return;
        if(DuelField.Running||SoulWorld.Awakening>0)return;
        var leader=ChooseLeader();
        if(leader==null)return;
        bool requested=DuelField.Planned;
        var fighters=Roster(leader,requested);
        if(!DuelField.RushRoster(leader,fighters,out var spawn))return;
        if(!ZenithGod.Start(null,leader,true,spawn)){DuelField.Finish();return;}
        foreach(var p in fighters)DuelField.Ground(p);
        ForgetParty();
        if(requested&&!DuelField.Walls)Say("NoRoom");
        speech=0;Say("Last",last+1);
    }
    public override void Unload(){
        ForgetParty();active=stage=countdown=fast=null;cross=false;speech=0;dialogue=null;bridge=null;finish=null;installed=false;last=auricIndex=beforeAuric=afterAuric=-1;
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

