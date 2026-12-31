using System;
using Microsoft.Xna.Framework;
using Terraria;

namespace ProjectZenith.Common;

// One roll per attack, never one per peer or per turn. The high end of
// the previous trial remains below a five-pass final assault.
internal static class RushSeries {
    // Minimum visible, stationary ticks after the previous stroke, including
    // the turn tick. The warning line is fixed for the entire interval.
    internal static int Pause(int stage,int tier)=>stage switch {
        8=>tier switch{0=>21,1=>18,2=>16,_=>14},
        7=>tier switch{0=>22,1=>20,2=>18,_=>16},
        5 or 6=>tier switch{0=>24,1=>21,2=>19,_=>17},
        _=>25-2*tier
    };
    internal static (int low,int high) Range(int stage,int tier,int forge,int phase){
        if(stage==8){
            int min=tier>=2?3:2;
            int max=tier switch{0=>3,1=>4,2 when phase<2=>4,_=>5};
            if(phase==3||tier==3&&phase>=2)min=Math.Min(max-1,min+1);
            return (min,max);
        }
        int limit=stage switch{
            1=>tier==3&&phase>0?2:1,
            2 or 3=>tier>=2||tier==1&&phase>0?2:1,
            4 or 5=>tier==3&&phase>0?3:tier>=1||phase>0?2:1,
            6=>tier>=2?3:2,
            7=>Math.Min(tier>=2?4:tier==1?3:2,forge<0?3:forge==0?2:forge<3?3:4),
            _=>1
        };
        return (stage>=6&&limit>=3&&(tier>=2||phase>0)?2:1,limit);
    }
    internal static int Pick(int stage,int tier,int forge,int phase){
        var (low,high)=Range(stage,tier,forge,phase);
        return low==high?low:Main.rand.Next(low,high+1);
    }
}

public sealed partial class ZenithGod {
    private int passes=1,pass=1;
    internal bool FirstRush=>Move==GodMove.Blink&&pass==1&&!Rift;
    private int TurnDelay=>RushSeries.Pause(8,Tier);
    private void BeginSeries(GodMove next){
        Rift=Sheltered&&next is GodMove.Blink or GodMove.Pursuit;
        pass=1;
        passes=next==GodMove.Blink&&!Rift&&SoulWorld.Host?RushSeries.Pick(8,Tier,-1,Phase):1;
    }
    private void AdvanceCharge(Player p,bool host){
        if(Rift){
            if(Dashing){
                float step=Math.Clamp(riftLength-(Time-Warn)*ChargeSpeed,0,ChargeSpeed);
                NPC.velocity=Direction*step;
                if(step>0)NPC.damage=ContactPower;
                if(Time==Warn&&host&&step>0)Spawn(GodShot.Trace,riftStart,Direction*ChargeSpeed,p.whoAmI);
            }else NPC.velocity=Vector2.Zero;
            if(host&&Time>=Warn+StrokeTicks+20)Enter(GodMove.Approach,p);
            return;
        }
        if(Dashing){
            // Stop cleanly at a rail, with no sideways slide or contact
            // damage after the visible stroke ends.
            NPC.velocity=Direction*RayLength(ChargeSpeed);
            if(NPC.velocity.LengthSquared()>=16)NPC.damage=Impact;
        }else if(Time<Warn)NPC.velocity=Vector2.Zero;
        else NPC.velocity*=.79f;
        if(Move==GodMove.Blink&&Time==Warn+26&&pass<passes){
            var line=p.Center-NPC.Center;
            // Lock one short lead before showing the new line. Don't turn
            // into a point-blank hit or linger against the wall.
            var lead=p.velocity*3;
            if(lead.LengthSquared()>64*64)lead=lead.SafeNormalize(Vector2.Zero)*64;
            var heading=(line+lead).SafeNormalize(Vector2.UnitX*Face);
            if(line.LengthSquared()<170*170||RayLength(320,heading)<180){
                passes=pass;
            }else{
                pass++;Direction=heading;NPC.ai[1]=0;
                NPC.direction=NPC.spriteDirection=Direction.X<0?-1:1;
                NPC.velocity=Vector2.Zero;
            }
            if(host)NPC.netUpdate=true;
            return;
        }
        // One finisher and one recovery for the whole series.
        if(host&&Move==GodMove.Blink&&Phase==0&&Time==Warn+31&&(blinkNumber++&1)==0&&NPC.Distance(p.Center)>225)Fan(p);
        if(host&&Time>=Warn+(Furious?44:49))Enter(GodMove.Approach,p);
    }
}

public partial class TrialAvatar {
    // Hold the score on the last tick of its initial pass. The extra
    // strokes never replay a volley, delayed cut or stance change.
    private int extraPasses,returnAge;
    private Vector2 returnVelocity;
    private int Pivot=>RushSeries.Pause(Stage,Tier);
    internal int TurnAge=>returnAge;
    internal Vector2 LockedPath=>returnVelocity*RushTicks;
    internal bool Turning=>returnAge>0&&returnAge<=Pivot;
    internal int StrokeAge=>returnAge>0?returnAge-Pivot-1:Tick-Warn;
    private void StopSeries(){extraPasses=returnAge=0;returnVelocity=default;}
    private void PlanSeries(){
        StopSeries();
        if(SoulWorld.Host&&Dash&&!OpeningPass&&!SideCut)
            extraPasses=RushSeries.Pick(Stage,Tier,Graded?refinement:-1,Enraged?1:0)-1;
    }
    private bool ContinueSeries(Player p){
        if(extraPasses==0&&returnAge==0)return false;
        if(!Charges||Reposition||Evading||Tick<Warn||Tick>=Warn+RushTicks){StopSeries();return false;}
        // This hook runs before the normal clock advances on *every* tick.
        // Keep the roll during the initial stroke, including on a remote peer.
        if(Tick<Warn+RushTicks-1)return false;
        if(returnAge==0||returnAge==Pivot+RushTicks){
            if(extraPasses==0){StopSeries();return false;}
            focus=Predict(p,3);
            Vector2 path=Run();
            if(p.Distance(NPC.Center)<106||path.LengthSquared()<132*132){
                StopSeries();if(SoulWorld.Host)NPC.netUpdate=true;return false;
            }
            extraPasses--;returnAge=0;
            returnVelocity=path/RushTicks;
            NPC.direction=NPC.spriteDirection=path.X<0?-1:1;
            if(SoulWorld.Host)NPC.netUpdate=true;
        }
        returnAge++;
        NPC.velocity=Turning?Vector2.Zero:returnVelocity;
        NPC.damage=Turning?0:Strike(Touch);
        NPC.dontTakeDamage=false;
        return true;
    }
}
