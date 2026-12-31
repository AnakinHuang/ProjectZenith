using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using ProjectZenith.Buffs;

namespace ProjectZenith.Common;

// Called by OnHitPlayer only. Count a blocked contact before evaluating
// damage; dodged, immune and cancelled attacks never add pressure.
public sealed class TrialPressure : ModPlayer {
    internal static int Id=>ModContent.BuffType<ZenithPressure>();
    internal int Stage {get;private set;}
    internal int Age {get;private set;}
    internal int Stacks {get;private set;}
    private int quiet,gate,source=-1;
    private bool bound,hardest;
    internal int PowerLoss=>Stage switch{6=>3,7=>5,_=>0};
    internal int Dps=>Stage switch{6=>4,7=>8,_=>0};
    internal int Cap=>Stage switch{5=>4,6=>10,7=>20,_=>0};
    internal int Erosion {get;private set;}
    internal static int Time(int stage)=>stage switch{5=>120,6=>180,7=>240,_=>0};
    internal static int Reserve(int stage)=>stage switch{5=>90,6=>140,7=>240,_=>int.MaxValue};
    internal static int Pierce(int defense,int stage,int stacks,bool extreme){
        int pct=stage switch {5=>20,6=>38,7=>extreme?78:62,_=>0};
        return (int)(Math.Max(0L,(long)defense-Reserve(stage))*pct*Math.Clamp(stacks-1,0,3)/300);
    }
    internal static void Inflict(Player player,TrialAvatar boss,Player.HurtInfo info){
        if(info.Cancelled||!player.active||player.dead||player.ghost||!DuelField.Allows(player.whoAmI))return;
        if(!TrialParty.Controls(player))return;
        int stage=boss.Stage,duration=Time(stage);
        if(duration==0||player.buffImmune[Id])return;
        var state=player.GetModPlayer<TrialPressure>();
        bool fresh=!player.HasBuff(Id)||state.source!=boss.NPC.whoAmI||state.Stage!=stage;
        player.AddBuff(Id,duration);
        if(!player.HasBuff(Id))return;
        state.source=boss.NPC.whoAmI;state.bound=DuelField.Fighting;
        state.Commit(stage,boss.ExtremePressure,fresh);
        if(boss.Graded)state.Stacks=Math.Min(state.Stacks,Math.Min(4,2+boss.Refinement));
    }
    internal void Commit(int stage,bool extreme,bool fresh){
        if(fresh){Age=Erosion=0;Stacks=1;}
        else if(gate==0)Stacks=Math.Min(4,Stacks+1);
        if(fresh||gate==0)gate=24;
        Stage=stage;hardest=extreme;quiet=0;
    }
    private void Clear(){
        Stage=Age=quiet=gate=Erosion=Stacks=0;
        source=-1;bound=hardest=false;
    }
    public override void UpdateDead()=>Clear();
    public override void OnEnterWorld()=>Clear();
    public override void ResetEffects(){
        if(Stage==0)return;
        if(!Player.HasBuff(Id)){Clear();return;}
        if(bound&&(!DuelField.Fighting||!DuelField.Member(Player.whoAmI)||DuelField.Boss!=source)){
            Player.ClearBuff(Id);Clear();
        }
    }
    internal void Tick(){
        if(Stage==0){
            foreach(var n in Main.ActiveNPCs)
                if(n.ModNPC is TrialAvatar a&&a.Stage>=5){
                    source=n.whoAmI;bound=DuelField.Fighting;
                    Commit(a.Stage,a.ExtremePressure,true);break;
                }
        }
        if(Stage==0)return;
        quiet++;if(gate>0)gate--;
        Age=Math.Clamp(Age+(quiet>75?-3:1),0,120);
        if(quiet>=75&&(quiet-75)%20==0)Stacks=Math.Max(1,Stacks-1);
    }
    private bool Active=>Stage!=0&&!Player.dead&&!Player.ghost&&Player.HasBuff(Id)&&!Player.buffImmune[Id];
    internal int Chip(int defense,int native){
        // Decay after a gap. Count damage that Calamity already applied toward
        // the flat loss rather than subtracting both amounts in full.
        int ramp=(Cap*Math.Min(120,Age+20*Math.Max(0,Stacks-1))+119)/120;
        return Math.Clamp(ramp-native,0,Math.Max(0,defense));
    }
    public override void PostUpdateEquips(){
        Erosion=Active?Chip((int)Player.statDefense,TrialFracture.Current(Player)):0;
        if(Erosion>0)Player.statDefense-=Erosion;
    }
    private int Penetration=>Pierce((int)Player.statDefense,Stage,Stacks,hardest);
    internal void Apply(int owner,ref Player.HurtModifiers modifiers){
        if(Active&&owner==source&&source>=0&&Stacks>1)
            modifiers.ArmorPenetration+=Penetration;
    }
    public override void ModifyHitByNPC(NPC npc,ref Player.HurtModifiers modifiers){
        if(npc.ModNPC is TrialAvatar)Apply(npc.whoAmI,ref modifiers);
    }
    public override void ModifyHitByProjectile(Projectile q,ref Player.HurtModifiers modifiers){
        if(q.ModProjectile is TrialBlade)Apply((int)q.ai[0],ref modifiers);
    }
    public override void ModifyHitNPC(NPC target,ref NPC.HitModifiers modifiers){
        if(Active&&PowerLoss>0)modifiers.FinalDamage*=1-PowerLoss*.01f;
    }
    public override void UpdateBadLifeRegen(){
        if(!Active||Dps==0)return;
        Player.lifeRegenTime=0;
        Player.lifeRegen=Math.Min(0,Player.lifeRegen)-2*Dps;
    }
    internal string Status(){
        if(!Active)return "";
        bool cn=JourneyText.CN;
        string text=cn?$"威压 {Stacks}/4  ·  防御 −{Erosion}  ·  残影破甲 {Penetration}\n避开攻击 1.25 秒后逐层恢复":
            $"Pressure {Stacks}/4  ·  Defense −{Erosion}  ·  Avatar penetration {Penetration}\nStacks fade after 1.25s without a hit";
        if(Dps!=0)text+=cn?$"\n造成的伤害降低 {PowerLoss}%，每秒损失 {Dps} 点生命":$"\nDeal {PowerLoss}% less damage and lose {Dps} life per second";
        return text+(cn?"\n格挡也会累积，闪避和无敌帧不计":"\nBlocks count. Dodges and immune frames do not.");
    }
}
public partial class TrialAvatar {
    internal bool ExtremePressure=>mode==3&&Tier==3;
    public override void OnHitPlayer(Player target,Player.HurtInfo hurtInfo)=>
        TrialPressure.Inflict(target,this,hurtInfo);
}
