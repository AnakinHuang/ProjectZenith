using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

internal enum Remark { None, Thought, Pass, Bruise, Potion, Clear, Answer, Musing }

// A local listener. It never touches the attack RNG, broadcasts chat, or
// attributes the actions of a bot or teammate to the reader.
internal struct DuelLines {
    internal const int Pause=14*60;
    private int age,last,said,bruise,priorPotion,priorHP,turns;
    private bool charged,near,untouched,observing,clean;
    internal void Break(){
        charged=near=untouched=observing=clean=false;
        bruise=turns=priorPotion=priorHP=0;
    }
    private bool Free(Remark line)=>(said&(1<<(int)line))==0;
    private Remark Offer(Remark line){
        if(age<5*60||last!=0&&age-last<Pause||!Free(line))return Remark.None;
        said|=1<<(int)line;last=age;
        return line;
    }
    internal Remark Hit(){
        untouched=clean=false;
        bool twice=bruise>0&&age-bruise is >=10 and <=180;
        bruise=age;
        return twice&&!observing?Offer(Remark.Bruise):Remark.None;
    }
    internal Remark Riposte()=>Offer(Remark.Answer);
    internal Remark Step(bool rush,bool close,bool sweep,bool early,bool recovery,
        int hp,int max,int potion){
        age++;
        bool drink=priorHP>0&&priorHP*5L<=max*2L&&hp>priorHP&&potion>priorPotion+10;
        priorHP=hp;priorPotion=potion;
        if(sweep){
            if(!observing){observing=true;clean=early&&(bruise==0||age-bruise>1);turns=0;}
            turns++;charged=false;
            return Remark.None;
        }
        if(observing){
            observing=false;
            if(clean&&recovery&&turns>=90)return Offer(Remark.Clear);
        }
        if(recovery){charged=false;return Remark.None;}
        if(rush){
            if(!charged){charged=true;near=false;untouched=bruise==0||age-bruise>1;}
            near|=close;
        }else if(charged){
            charged=false;
            if(near&&untouched)return Offer(Remark.Pass);
        }
        if(drink)return Offer(Remark.Potion);
        // Fallback lines wait longer than earned ones. No delayed taunts.
        if(!rush&&age-last>=21*60){
            if(Free(Remark.Thought))return Offer(Remark.Thought);
            if(Free(Remark.Musing))return Offer(Remark.Musing);
        }
        return Remark.None;
    }
}

public sealed class TrialRemarks:ModPlayer {
    private ModNPC speaker;
    private DuelLines lines;
    internal static string Key(Remark line,int stage)=>RemnantStory.Root+"Duel"+line+stage;
    private bool Listen(){
        if(Main.dedServ||Player.whoAmI!=Main.myPlayer||TerraBotWard.Owns(Player))return false;
        if(!DuelField.Fighting||(uint)DuelField.Boss>=Main.maxNPCs){
            speaker=null;lines=default;return false;
        }
        var n=Main.npc[DuelField.Boss];
        if(!ReferenceEquals(speaker,n.ModNPC)){speaker=n.ModNPC;lines=default;}
        if(!n.active||!DuelField.InReach(Player.whoAmI,n.Center)||!Player.active||
            Player.ghost||Player.dead||Player.statLife<=0||!ModContent.GetInstance<VortexDisplay>().TrialRemarks||
            !(speaker switch{
                TrialAvatar a=>a.Clock>=78,
                ZenithGod g=>g.Live&&!g.Curtain&&g.Move!=GodMove.Arrival,
                _=>false
            })){
            lines.Break();return false;
        }
        return true;
    }
    private void Say(Remark line){
        if(line==Remark.None)return;
        int stage=speaker is TrialAvatar a?a.Stage:8;
        string words=Language.GetTextValue(Key(line,stage));
        Main.NewText(speaker.NPC.TypeName+"  "+words,stage==8?new Color(255,222,148):new Color(152,231,225));
    }
    public override void OnEnterWorld(){speaker=null;lines=default;}
    public override void UpdateDead()=>lines.Break();
    private bool Recovery=>speaker is TrialAvatar {Recovering:true} or ZenithGod {Move:GodMove.Spent};
    public override void OnHitNPC(NPC target,NPC.HitInfo hit,int damageDone){
        if(damageDone<=0||hit.InstantKill||target.ModNPC is not (TrialAvatar or ZenithGod)||
            !Listen()||!ReferenceEquals(target,speaker.NPC)||!Recovery)return;
        Say(lines.Riposte());
    }
    public override void OnHurt(Player.HurtInfo info){
        if(info.Cancelled||info.Damage<=0||!Listen()||info.DamageSource is not {} source)return;
        int boss=speaker.NPC.whoAmI;
        int q=source.SourceProjectileLocalIndex,n=source.SourceNPCIndex;
        if((uint)q<Main.maxProjectiles){
            var shot=Main.projectile[q];
            if(shot.type!=source.SourceProjectileType||shot.ModProjectile is not (TrialBlade or GodStrike)||
                !shot.hostile||(int)shot.ai[0]!=boss)return;
        }else if(n!=boss&&((uint)n>=Main.maxNPCs||
            Main.npc[n].ModNPC is not TrialDragon dragon||dragon.Owner!=boss))return;
        Say(lines.Hit());
    }
    public override void PostUpdate(){
        if(!Listen())return;
        bool rush,sweep,early;
        if(speaker is TrialAvatar a){
            rush=a.Dash;sweep=a.InRite;early=a.RiteFrame<TrialAvatar.Gather;
        }else{
            var g=(ZenithGod)speaker;
            rush=g.Dashing;sweep=g.Move==GodMove.Prism;early=g.Time<ZenithGod.Gather;
        }
        Say(lines.Step(rush,rush&&speaker.NPC.DistanceSQ(Player.Center)<=168*168,
            sweep,early,Recovery,Player.statLife,Player.statLifeMax2,Player.potionDelay));
    }
}
