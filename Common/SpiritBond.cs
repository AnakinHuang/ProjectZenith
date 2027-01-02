using System;
using System.IO;
using System.Text;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using ProjectZenith.Buffs;
using ProjectZenith.Items;

namespace ProjectZenith.Common;

internal sealed partial class SpiritBond : ModPlayer
{
    internal const int Cap=15000;
    private static readonly int[] Marks=[500,1000,1500,2500,3500,5000,6666,9999,12500,Cap];
    private static ZenithBalance Settings=>ModContent.GetInstance<ZenithBalance>();
    private static string Text(string key,params object[] args)=>GearText.Text("SoulPet."+key,args);
    private bool imported;
    internal int Kills {get;private set;}

    // Only the active, visible pet grants stats and earns kills. The item
    // switch controls movement of the armor apparition independently.
    private ZenithSoul EquippedSoul=>Player.miscEquips[0] is {IsAir:false,ModItem:ZenithSoul soul}?soul:null;
    internal ZenithSoul UsedSoul;
    private bool Steering=>(EquippedSoul??UsedSoul)?.Steering??true;
    private bool Alive=>Player.active && !Player.dead && !Player.ghost;
    internal bool Bonded=>Alive && !Player.hideMisc[0] && Player.HasBuff<ZenithCompanion>();
    private bool HasCompanion=>Alive && (EquippedSoul!=null || Bonded);
    public override void Initialize(){
        Kills=0;
        ClearSession();
    }
    private void ClearSession(){
        imported=false;
        UsedSoul=null;
        ClearMotion();
        shieldClock=dodgeClock=default;
    }
    public override void OnEnterWorld(){
        ClearSession();
        if(Main.netMode==NetmodeID.MultiplayerClient && Player.whoAmI==Main.myPlayer)Send(-1);
    }
    public override void PlayerDisconnect(){
        ClearSession();
        if(Main.netMode==NetmodeID.Server)Kills=0;
    }
    public override void SaveData(TagCompound tag){
        if(Kills>0)tag["souls"]=Kills;
    }
    public override void LoadData(TagCompound tag)=>Kills=Math.Clamp(tag.GetInt("souls"),0,Cap);

    // Characters travel between worlds. Import the owner's saved count once
    // on entry. In-session increments come only from host-side NPC deaths.
    private void Send(int to){
        var m=Mod.GetPacket();
        m.Write((byte)20);
        m.Write((byte)Player.whoAmI);
        m.Write((ushort)Kills);
        m.Send(to);
    }
    public override void SyncPlayer(int toWho,int fromWho,bool newPlayer){
        if(Main.netMode==NetmodeID.Server && imported)Send(toWho);
    }
    internal static void Receive(BinaryReader input,int sender){
        int owner=input.ReadByte(),kills=input.ReadUInt16();
        if((uint)owner>=Main.maxPlayers || kills>Cap)return;
        var p=Main.player[owner];
        if(p==null || !p.TryGetModPlayer<SpiritBond>(out var state))return;
        if(Main.netMode==NetmodeID.Server){
            if(owner!=sender || !p.active || state.imported)return;
            state.imported=true;
            state.Kills=kills;
            state.Send(-1);
        }else if(Main.netMode==NetmodeID.MultiplayerClient && sender>=Main.maxPlayers){
            bool gained=state.Kills+1==kills;
            state.Kills=kills;
            if(gained)state.Announce();
        }
    }

    internal void Earn(){
        if(Kills>=Cap || !Bonded || Main.netMode==NetmodeID.MultiplayerClient)return;
        if(Main.netMode==NetmodeID.Server && !imported)return;
        Kills++;
        if(Main.netMode==NetmodeID.Server)Send(Array.IndexOf(Marks,Kills)>=0?-1:Player.whoAmI);
        Announce();
    }
    private void Announce(){
        if(!Main.dedServ && Player.whoAmI==Main.myPlayer && Array.IndexOf(Marks,Kills)>=0)
            Main.NewText(Text("Milestone",Kills,Achievement(Kills)),131,229,229);
    }

    public override void PostUpdateBuffs(){
        if(Kills<Marks[0] || !Bonded)return;
        var cfg=Settings;
        Player.moveSpeed+=cfg.SpiritSpeed*.01f;
        if(Kills>=1000)Player.statDefense+=cfg.SpiritDefense;
        if(Kills>=1500)Player.endurance+=cfg.SpiritEndurance*.01f;
        if(Kills>=2500){
            Player.maxMinions+=cfg.SpiritMinions;
            Player.maxTurrets+=cfg.SpiritSentries;
        }
        if(Kills>=3500)Player.GetDamage(DamageClass.Generic)+=cfg.SpiritDamage*.01f;
        if(Kills>=5000)Player.GetCritChance(DamageClass.Generic)+=cfg.SpiritCrit;
        if(Kills>=6666)Player.GetArmorPenetration(DamageClass.Generic)+=cfg.SpiritPierce;
    }

    // The armor multiplies life in PostUpdateEquips. Add this flat amount
    // afterwards so the gain matches the tooltip with or without armor.
    private int LifeGain(int mark)=>(int)((long)Player.statLifeMax*Settings.SpiritLife/(mark>=12500?100:200));
    public override void PostUpdateMiscEffects(){
        if(Kills>=9999 && Bonded)Player.statLifeMax2+=LifeGain(Kills);
    }

    internal string Status()=>Text("Count",Kills,Cap);
    private string Achievement(int mark){
        var cfg=Settings;
        return mark switch {
            500=>Text("Speed",cfg.SpiritSpeed),
            1000=>Text("Defense",cfg.SpiritDefense),
            1500=>Text("Endurance",cfg.SpiritEndurance),
            2500=>Text("Slots",cfg.SpiritMinions,cfg.SpiritSentries),
            3500=>Text("Damage",cfg.SpiritDamage),
            5000=>Text("Crit",cfg.SpiritCrit),
            6666=>Text("Pierce",cfg.SpiritPierce),
            9999=>Text("Life",Player.statLifeMax,(cfg.SpiritLife*.5f).ToString("0.#"),LifeGain(mark)),
            12500=>Text("LifeFull",Player.statLifeMax,cfg.SpiritLife,LifeGain(mark)),
            _=>Text("Recovery",cfg.SpiritGuard,cfg.SpiritDodge)
        };
    }
    internal string Next(){
        foreach(int mark in Marks)if(Kills<mark)return Text("Next",mark,Achievement(mark));
        return Text("Complete");
    }
    private string Times(){
        var set=Player.GetModPlayer<ZenithPlayer>();
        var gear=Ascent.At(Ascent.Final);
        int shield=gear.WardTicks,dodge=gear.DodgeSeconds*60;
        int link=set.LinkPercent;
        int guard=RecoveryClock.Reduction(link,Settings.SpiritGuard);
        int evade=RecoveryClock.Reduction(link,Settings.SpiritDodge);
        string Seconds(int ticks,int reduction)=>GearText.Seconds(RecoveryClock.Duration(ticks,reduction));
        string details=Text("Times",Seconds(shield,0),Seconds(shield,guard),Seconds(dodge,0),Seconds(dodge,evade));
        if(link>0)details=Text("Combined",link,guard,evade)+"\n"+details;
        return details+(set.Crowned && Bonded ? "" : "\n"+Text("NeedSet"));
    }
    internal string Summary(bool all){
        StringBuilder text=new();
        if(!all && Kills<Marks[0])text.Append(Text("First"));
        foreach(int mark in Marks){
            if(!all && Kills>=12500 && mark==9999)continue;
            if(text.Length>0)text.Append('\n');
            if(!all && Kills<mark){text.Append(Next());break;}
            if(all)text.Append(Kills>=mark?"[c/83E5E5:":"[c/AAAAAA:").Append(mark).Append("]  ");
            text.Append(Achievement(mark));
            if(mark==Cap)text.Append('\n').Append(Times());
        }
        return text.ToString();
    }

    // Both sources reduce the same base duration. One clock per resource
    // keeps fractional work out of the Sigil's unrelated speed bonuses.
    internal struct RecoveryClock
    {
        private int carry,rate;
        internal static int Reduction(int link,int soul)=>Math.Clamp(link+soul,0,99);
        internal static int Duration(int ticks,int reduction,int credit=0)=>
            ticks<=0?0:(ticks*(100-reduction)-credit+99)/100;
        internal int Advance(int reduction,bool running){
            if(rate!=reduction || !running){rate=reduction;carry=0;}
            if(!running)return 0;
            int cost=100-rate;
            carry+=100;
            int steps=carry/cost;
            carry%=cost;
            return steps;
        }
        internal readonly int Remaining(int ticks)=>Duration(ticks,rate,carry);
    }
    private RecoveryClock shieldClock,dodgeClock;
    internal void StepWard(Resonance ward,bool equipped,bool alive,bool finalSet,int link){
        bool eligible=alive && equipped && finalSet;
        bool soul=eligible && Kills>=Cap && Bonded;
        if(!eligible)link=0;
        int guard=RecoveryClock.Reduction(link,soul?Settings.SpiritGuard:0);
        int evade=RecoveryClock.Reduction(link,soul?Settings.SpiritDodge:0);
        int layers=shieldClock.Advance(guard,alive && equipped && !ward.DodgeReady);
        int cooldown=dodgeClock.Advance(evade,ward.Cooldown>0);
        ward.Step(equipped,alive,layers,cooldown);
    }
    internal int ShieldTicks(int ticks)=>shieldClock.Remaining(ticks);
    internal int DodgeTicks(Resonance ward){
        if(ward.DodgeReady)return 0;
        int charge=(Resonance.MaxLayers+1-ward.Layers)*Resonance.LayerTicks-ward.Meter;
        return Math.Max(shieldClock.Remaining(charge),dodgeClock.Remaining(ward.Cooldown));
    }
}

public sealed class SpiritKills : GlobalNPC
{
    // The host runs this once for a dead NPC, even when multiple minions hit.
    internal static bool Counts(NPC npc)=>!npc.friendly && !npc.townNPC && !npc.CountsAsACritter &&
        !npc.SpawnedFromStatue && !npc.immortal && (npc.realLife<0 || npc.realLife==npc.whoAmI) &&
        npc.type is not (NPCID.TargetDummy or NPCID.BlueSlime or NPCID.SlimeSpiked or NPCID.EaterofWorldsBody or NPCID.TheDestroyerBody);
    public override void OnKill(NPC npc){
        if(Main.netMode==NetmodeID.MultiplayerClient || (uint)npc.lastInteraction>=Main.maxPlayers || !Counts(npc))return;
        Main.player[npc.lastInteraction].GetModPlayer<SpiritBond>().Earn();
    }
}
