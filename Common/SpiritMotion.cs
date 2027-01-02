using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.GameInput;

namespace ProjectZenith.Common;

internal sealed partial class SpiritBond
{
    // Sample player actions before movement and mount/flight hooks consume them.
    // Physical WASD is also available with alternate movement bindings.
    internal const float Reach=120f;
    private Vector2 drift;
    private WingMotion solo;
    private Point requested;
    private bool sampled;
    private int loggedAxes,loggedPose;
    private bool loggedReturn,loggedReady;
    private void ClearMotion(){
        drift=default;solo=default;requested=default;sampled=false;
        loggedAxes=loggedPose=0;loggedReturn=loggedReady=false;
    }

    internal static Vector2 Steer(Vector2 offset,int horizontal,int vertical){
        Vector2 delta=new Vector2(horizontal,vertical)*Reach-offset;
        float length=delta.Length();
        if(length<.4f)return offset+delta;
        // Match the wisp's 12 px/tick chase and ease out over the last 10 px.
        return offset+delta*(length>10f?System.Math.Min(1f,12f/length):.4f);
    }
    private static bool ReadingText=>Main.drawingPlayerChat || Main.blockInput || Main.editSign ||
        Main.editChest || PlayerInput.WritingText || !Main.hasFocus;
    internal void Sample(bool left,bool right,bool up,bool down){
        requested=new((right?1:0)-(left?1:0),(down?1:0)-(up?1:0));
        sampled=true;
    }
    public override void ProcessTriggers(TriggersSet keys){
        if(Main.dedServ || Player.whoAmI!=Main.myPlayer || !HasCompanion)return;
        if(ReadingText){ Sample(false,false,false,false);return; }
        var k=Main.keyState;
        Sample(keys.Left||k.IsKeyDown(Keys.A),keys.Right||k.IsKeyDown(Keys.D),
               keys.Up||k.IsKeyDown(Keys.W),keys.Down||k.IsKeyDown(Keys.S));
    }
    public override void PostUpdate(){
        if(!Main.dedServ)UpdateMotion();
    }
    private static int Axes(Vector2 v)=>(v.X<0?1:v.X>0?2:0)|(v.Y<0?4:v.Y>0?8:0);
    internal void ReportPose(bool full,float carrier,int parts){
        if(Main.dedServ || Player.whoAmI!=Main.myPlayer || drift.LengthSquared()<64)return;
        int mask=Axes(drift);
        if((loggedPose&mask)==mask)return;
        loggedPose|=mask;
        Mod.Logger.Debug($"[PZ soul] draw full={full} carrier={carrier:F2} parts={parts} drift={drift}");
    }
    internal void UpdateMotion(){
        if(Main.gameMenu || !HasCompanion){UsedSoul=null;ClearMotion();return;}
        var p=Player;
        bool local=!Main.dedServ && p.whoAmI==Main.myPlayer;
        bool full=p.GetModPlayer<ZenithPlayer>().Full;
        if(local&&!loggedReady){
            loggedReady=true;
            Mod.Logger.Debug($"[PZ soul] ready full={full} hidden={p.GetModPlayer<ZenithPlayer>().Hidden} detail={VortexDisplay.CurrentDetail} carrier={p.GetModPlayer<ZenithPlayer>().Carrier} sampled={sampled} cc={p.CCed}");
        }
        if(!sampled){
            if(local)ProcessTriggers(PlayerInput.Triggers.Current);
            else Sample(p.controlLeft,p.controlRight,p.controlUp,p.controlDown);
        }
        sampled=false;
        if(!Steering || p.CCed || local && ReadingText || full && Main.LocalPlayer.GetModPlayer<ZenithPlayer>().Hidden)
            requested=default;
        var prev=drift;
        drift=Steer(drift,requested.X,requested.Y);
        if(local){
            int mask=Axes(requested.ToVector2());
            if((loggedAxes&mask)!=mask){
                loggedAxes|=mask;
                Mod.Logger.Debug($"[PZ soul] input={requested} full={full} drift={drift}");
            }
            if(!loggedReturn && prev!=Vector2.Zero && drift==Vector2.Zero){
                loggedReturn=true;
                Mod.Logger.Debug("[PZ soul] returned to rest");
            }
        }
        if(!full)
            solo.Update(p.direction,p.velocity.X,p.velocity.Y*p.gravDir,
                p.velocity.Y!=0 || p.wingTime>0 && p.controlJump,false,p.width);
    }

    internal Vector2 LocalOffset=>drift==Vector2.Zero || !HasCompanion ? Vector2.Zero :
        new Vector2(drift.X,drift.Y*Player.gravDir)/Regalia.Size;
    internal WingMotion Solo=>Pose(solo);
    internal WingMotion Pose(WingMotion original){
        // WingMotion is a struct. Never move sockets used by real attacks.
        original.Follow+=LocalOffset;
        return original;
    }
}
