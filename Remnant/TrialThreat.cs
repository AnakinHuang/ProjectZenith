using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

// One ledger per encounter. Damage is post-mitigation. Multiple pellets in
// the same short interval count only once towards cadence, never towards DPS.
internal sealed partial class TrialThreat {
    private struct History {
        internal float Damage,Tempo,Recent;
        internal int Beat,Last,Run;
        internal Vector2 Pos,Track;
        internal bool Seen;
        internal void Sample(Vector2 now){
            var delta=now-Pos;Pos=now;
            float length=delta.LengthSquared();
            if(!Seen||!(length>=4&&length<=96*96)){
                Track=default;Run=0;Seen=true;return;
            }
            if(Run==0||Vector2.Dot(delta,Track)<.70f*MathF.Sqrt(length*Track.LengthSquared())){
                Track=delta;Run=1;return;
            }
            Track=Vector2.Lerp(Track,delta,.34f);Run=Math.Min(12,Run+1);
        }
        internal float Weight(int now,bool final){
            if(Last==0)return 0;
            return Math.Clamp(1-(now-Last-(final?60:105))/30f,0,1);
        }
    }
    private readonly History[] memory=new History[Main.maxPlayers];
    private int age,changed=-90;
    private static bool Eligible(Player p)=>p.active&&!p.dead&&!p.ghost&&(uint)p.whoAmI<Main.maxPlayers&&
        ReferenceEquals(Main.player[p.whoAmI],p)&&DuelField.Allows(p.whoAmI);
    internal static bool InRange(Player p,Vector2 at)=>Eligible(p)&&
        (DuelField.Bounded||p.DistanceSQ(at)<=(DuelField.Fighting?DuelField.OpenRange*DuelField.OpenRange:3100f*3100));
    internal void Forget(int id)=>memory[id]=default;
    internal Vector2 Lead(Player p,float ticks,float limit){
        ref var h=ref memory[p.whoAmI];
        if(h.Run<5)return Vector2.Zero;
        var v=h.Track*(ticks*Math.Min(1,(h.Run-4)/6f));
        return v.LengthSquared()<=limit*limit?v:v.SafeNormalize(Vector2.Zero)*limit;
    }
    internal void Add(Player p,int amount){
        if(amount<=0||!Eligible(p))return;
        ref var h=ref memory[p.whoAmI];
        if(h.Beat==0||age+1-h.Beat>=6){
            h.Tempo=Math.Min(30,h.Tempo+1);
            h.Beat=age+1;
        }
        h.Last=age+1;h.Damage+=amount;h.Recent+=amount;
    }
    internal int Choose(int current,Vector2 centre,bool open,bool final=false){
        age++;
        bool valid=false;
        float damage=1,tempo=3,recent=1;
        foreach(var p in Main.ActivePlayers){
            ref var h=ref memory[p.whoAmI];
            if(!InRange(p,centre)){h=default;continue;}
            valid|=current==p.whoAmI;
            if(final)h.Sample(p.Center);
            h.Damage*=.9942404f;h.Tempo*=.9942404f;h.Recent*=.984715f;
            if(h.Last!=0&&age-h.Last>300){h.Damage=h.Tempo=h.Recent=0;h.Last=h.Beat=0;}
            // Stop a retired damage leader from setting the denominator forever.
            if(h.Weight(age,final)<=0)continue;
            damage=Math.Max(damage,h.Damage);tempo=Math.Max(tempo,h.Tempo);
            recent=Math.Max(recent,h.Recent);
        }
        if(valid&&(!open||age-changed<(final?42:75)))return current;
        int best=Main.maxPlayers;
        float top=-2,old=-2;
        foreach(var p in Main.ActivePlayers){
            if(!InRange(p,centre))continue;
            ref var h=ref memory[p.whoAmI];
            float near=1/(1+p.Distance(centre)/420);
            float gear=Math.Clamp(p.aggro/1200f,-.16f,.16f);
            float output=final?.36f*h.Damage/damage+.32f*h.Recent/recent+.16f*h.Tempo/tempo:
                .58f*h.Damage/damage+.22f*h.Tempo/tempo;
            float rank=output*h.Weight(age,final)+(final?.16f:.20f)*near+gear;
            if(p.whoAmI==current)old=rank;
            if(rank>top){best=p.whoAmI;top=rank;}
        }
        if(valid&&(best==current||top-old<(final?.035f:.055f)))return current;
        if(best!=current)changed=age;
        return best;
    }
}

// Host confirms an inbound strike synchronously. A packet alone earns no credit.
internal struct TrialReceipt {
    private Player source;
    private int expected;
    private ulong stamp;
    internal void Observe(NPC n,Player p,int amount){
        this=default;
        if(Main.netMode!=NetmodeID.Server||!n.active||amount<=0||!TrialThreat.InRange(p,n.Center))return;
        source=p;expected=amount;stamp=Main.GameUpdateCount;
    }
    internal Player Take(NPC.HitInfo hit){
        Player p=source;source=null;
        if(p==null||stamp!=Main.GameUpdateCount||expected!=hit.Damage||hit.InstantKill||
            !ReferenceEquals(Main.player[p.whoAmI],p))return null;
        return p;
    }
    internal void Forget(int id){if(source?.whoAmI==id)this=default;}
}

public partial class TrialAvatar {
    private TrialThreat threat;
    private TrialReceipt receipt;
    internal void ObserveStrike(Player sender,int amount)=>receipt.Observe(NPC,sender,amount);
    internal void ForgetAttacker(int id){threat?.Forget(id);receipt.Forget(id);}
    private void ConfirmStrike(NPC.HitInfo hit){
        if(receipt.Take(hit) is Player p&&!fourth)Credit(p,hit.Damage);
    }
    internal void Credit(Player p,int damage){
        if(!SoulWorld.Host||damage<=0||Clock<78||Evading||NPC.dontTakeDamage||NPC.immortal||
            InRite||!TrialThreat.InRange(p,NPC.Center))return;
        (threat??=new()).Add(p,Math.Min(damage,NPC.lifeMax));
    }
    private void SelectOpponent(){
        if(!SoulWorld.Host)return;
        // Decide on approach and between attacks. Neither a committed line,
        // a parry nor the revolving cast can pivot to chase a damage spike.
        bool open=!InRite&&!Recovering&&!Evading&&!Reposition&&!Countering&&!Committed&&
            (Clock==77||Clock>=78&&(Tick==Span-1||Tick==Warn+43||Tick==0));
        int id=(threat??=new()).Choose(NPC.target,NPC.Center,open);
        // Keep a living owner for waves already in flight while the fight
        // counts down to disengagement. The distance check still blocks
        // targeting, damage to the boss and new attack cycles.
        if(id>=Main.maxPlayers&&DuelField.Fighting&&!DuelField.Bounded)
            id=DuelField.Nearest(NPC.Center);
        if(NPC.target==id)return;
        NPC.target=id;
        NPC.netUpdate=true;
    }
}
