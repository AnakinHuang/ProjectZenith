using Microsoft.Xna.Framework;
using Terraria;
namespace ProjectZenith.Common;

public sealed partial class ZenithGod {
    private TrialThreat hunt;
    private TrialReceipt receipt;
    internal void ObserveStrike(Player sender,int amount)=>receipt.Observe(NPC,sender,amount);
    internal void ForgetAttacker(int id){
        hunt?.Forget(id);receipt.Forget(id);
        if(queuedTarget==id)queuedTarget=-1;
    }
    internal void Credit(Player p,int amount){
        if(!SoulWorld.Host||amount<=0||!Live||NPC.dontTakeDamage||NPC.immortal||Phased||
            Move is GodMove.Arrival or GodMove.Prism||!Enrolled(p)||!TrialThreat.InRange(p,NPC.Center))return;
        (hunt??=new()).Add(p,System.Math.Min(amount,NPC.lifeMax));
    }
    private int SelectOpponent(){
        // Time is incremented after selection. Commit each telegraph once.
        bool open=!Retreating&&Evade==0&&(Move switch{
            GodMove.Approach=>true,
            GodMove.Blink=>!Rift&&pass<passes&&Time==Warn+25,
            GodMove.Vortex=>Time is 15 or 57 or 99,
            GodMove.Serpent=>queuedTarget<0&&(Time is 30 or 72),
            GodMove.Collapse=>Time is 65 or 126,
            _=>false
        });
        int id=(hunt??=new()).Choose(NPC.target,NPC.Center,open,true);
        if(id>=Main.maxPlayers&&!DuelField.Bounded)id=DuelField.Nearest(NPC.Center);
        if(id!=NPC.target){NPC.target=id;NPC.netUpdate=true;}
        return id;
    }
    // Observe past world positions only. Braking, a hard turn or teleport
    // immediately cancels prediction. Called once per launch on the host.
    private Vector2 Intercept(Player p,float ticks,float cap)=>
        Trim(p.Center+(hunt?.Lead(p,ticks,cap)??Vector2.Zero),24);
}
