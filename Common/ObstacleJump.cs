using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

// Check the final control state immediately before Terraria consumes it.
// Restoring only simulated input keeps flight, hover, rockets and the next
// frame's physical controls independent of the walk assist.
public sealed class LedgeInput : ModSystem
{
    // Local input preference. Changing this must never clear a real jump or
    // disable autoJump supplied by the wings or another accessory.
    internal static bool Enabled => ModContent.GetInstance<VortexDisplay>()?.AutoVault != false;
    public override void Load()=>On_Player.JumpMovement+=Jump;
    public override void Unload()=>On_Player.JumpMovement-=Jump;
    private static void Jump(On_Player.orig_JumpMovement orig, Player p) {
        if (Main.netMode==NetmodeID.Server || Main.myPlayer!=p.whoAmI || !p.TryGetModPlayer<ZenithPlayer>(out var state)) {
            orig(p); return;
        }
        var help=state.obstacleJump;
        help.BeforeMovement(p,state.Wings && state.WingRank>=6 && Enabled && !p.GetModPlayer<ZenithRush>().Pose.Moving);
        try { orig(p); }
        finally { help.AfterJump(p); }
    }
}

// A short, local press of the normal jump key for a walkable ledge.
// The equipped item owns held-key repeat. This helper only assists walking.
public sealed partial class ObstacleJump
{
    private int heading, remaining, previousX=-1, previousY;
    private bool assisted;
    private int stalled;
    private float lastEdge;
    public int LastRise { get; private set; }
    public int Launches { get; private set; }
    public void Reset() {
        monitor=supported=false;
        safeguard=heading=stalled=remaining=0;
        previousX=-1;
        assisted=false;
    }
    public void BeforeMovement(Player p, bool equipped) {
        if (!equipped || Main.netMode==NetmodeID.Server || p.whoAmI!=Main.myPlayer ||
            !p.active || p.dead || p.CCed || p.mount.Active || p.pulley || p.grapCount>0 ||
            p.controlDown || p.controlUp ||
            p.controlJump || p.controlLeft==p.controlRight || p.gravDir==0f) {
            Reset();return;
        }
        int dir=p.controlRight?1:-1;
        float edge=p.position.X+(dir>0?p.width:0);
        if (heading!=dir) {Reset();heading=dir;lastEdge=edge;BeginStep(p);return;}
        BeginStep(p);
        // HorizontalMovement runs before JumpMovement. Acceleration can
        // therefore give a stationary player a nonzero attempted velocity.
        // Compare the actual leading edge after last tick's collision.
        stalled=Math.Abs(edge-lastEdge)<.04f ? Math.Min(stalled+1,6) : 0;
        lastEdge=edge;
        if (p.velocity.X*dir<-.01f) {remaining=0;return;}
        if (remaining>0) {
            // Preserve the rising part of an ordinary jump only. The very
            // last jump tick would instead start wings or rocket boots.
            if (p.jump<=1 || p.velocity.Y*p.gravDir>=0) {remaining=0;return;}
        } else {
            if (Math.Abs(p.velocity.Y)>1.25f || p.jump>0 && p.velocity.Y*p.gravDir<0) { return; }
            int hold=Plan(p,dir,out int x,out int y);
            if (hold<=0) {previousX=-1;return;}
            // If blocked after takeoff, don't repeatedly ram the same wall.
            if (x==previousX && y==previousY) return;
            previousX=x; previousY=y; remaining=hold;
            // Plan has verified an actual supporting surface. Ignore the
            // subpixel landing velocity that can survive DryCollision.
            p.velocity.Y=0;
            p.jump=0;
            p.releaseJump=true;
            safeguard=90;
            Launches++;
        }
        assisted=true;
        p.controlJump=true;
        remaining--;
    }

    // Restore the real input before hovering, posing and other equipment.
    public void AfterJump(Player p) {
        if (!assisted)return;
        p.controlJump=false;
        assisted=false;
    }

    private static bool Solid(Tile t) => t.HasUnactuatedTile && Main.tileSolid[t.TileType] && !Main.tileSolidTop[t.TileType];
    private static bool Door(Tile t)=>TileLoader.IsClosedDoor(t)||t.TileType==TileID.TallGateClosed||t.TileType==TileID.TrapdoorClosed;

    private int Plan(Player p,int dir,out int x,out int y) {
        int g=p.gravDir>0?1:-1;
        float feet=p.position.Y+(g>0?p.height:0);
        float edge=p.position.X+(dir>0?p.width:0);
        int look=Math.Clamp((int)MathF.Ceiling(Math.Max(0,p.velocity.X*dir)*2f+p.runAcceleration+3),5,28);
        x=(int)MathF.Floor((edge+dir*.25f)/16f);
        y=(int)MathF.Floor((feet-g*.75f)/16f);
        if (!WorldGen.InWorld(x,y,4))return 0;
        bool shore=Surface(p,p.position,p.height*.65f,out _);
        if (!shore && (p.wet || !Floor(p,feet,g))) return 0;
        // The front may start above a half-block or a one-tile gap. Probe
        // the whole leading edge and stop at its nearest solid column.
        int endX=(int)MathF.Floor((edge+dir*(look-.1f))/16f);
        int first=y, baseRow=y;
        bool found=false;
        for(;dir*(endX-x)>=0;x+=dir){
            if(!WorldGen.InWorld(x,y,4))return 0;
            for(int h=0;h<Math.Min(4,(p.height+15)/16);++h){
                int row=baseRow-h*g;
                var part=Main.tile[x,row];
                if(!Solid(part))continue;
                if(Door(part))return 0;
                first=row;found=true;break;
            }
            if(found)break;
        }
        if(!found)return 0;
        float speed=Player.jumpSpeed, gravity=p.gravity;
        if (!float.IsFinite(speed+gravity)||speed<=gravity||gravity<=0||Player.jumpHeight<1)return 0;
        int maxHold=Math.Min(Player.jumpHeight,60);
        float stride=speed-gravity;
        int coast=Math.Clamp((int)MathF.Ceiling(stride/gravity)-1,0,360);
        float drift=coast*stride-gravity*coast*(coast+1)*.5f;
        float maximum=Math.Min(512f,stride*maxHold+drift);
        int rise=0; y=first;
        for(int step=0;step<34;step++,y-=g) {
            if(!WorldGen.InWorld(x,y,3))return 0;
            var side=Main.tile[x,y];
            if (!Solid(side))break;
            if (Door(side)) return 0;
            float lip=y*16+(g<0?16:side.IsHalfBlock?8:0);
            rise=(int)MathF.Ceiling((feet-lip)*g-.05f);
            if (rise>maximum)return 0;
        }
        if (rise<=0)return 0;
        // Give StepUp first refusal. Assist a single ledge only if the
        // wearer is still pushing into its face and has actually stopped.
        float gap=dir>0?x*16-edge:edge-(x+1)*16;
        if (rise<=16 && (stalled<2||gap>.75f)){
            return 0;
        }
        // A player is wider than a block. Account for the next contiguous
        // stair when the landing straddles two columns (including half slabs).
        int adjacent=x+dir, landing=p.width;
        for(int j=-1;j<3 && WorldGen.InWorld(adjacent,y-j*g,3);j++) {
            int row=y-j*g;
            var next=Main.tile[adjacent,row];
            if(!Solid(next)) break;
            if(Door(next)) return 0;
            float lip=row*16+(g<0?16:next.IsHalfBlock?8:0);
            int higher=(int)MathF.Ceiling((feet-lip)*g-.05f);
            if(higher+1>maximum) {
                // A second step beyond the current jump can still be
                // walked from the first tile. Check the swept body through
                // that first landing instead of requiring both in one hop.
                if (higher-rise<=16) landing=Math.Min(p.width,16);
                break;
            }
            rise=Math.Max(rise,higher);
        }
        int hold=Math.Clamp((int)MathF.Ceiling((rise+10f-drift)/stride),1,maxHold);
        if (hold*stride+drift<rise+1) return 0;
        // Reserve the player's full hitbox through the climb and over the
        // lip. A boosted jump need not have room for its unused full apex.
        int lift=rise+3;
        float headY=g>0?p.position.Y-lift:p.position.Y+p.height;
        float topY=g>0?p.position.Y-lift:p.position.Y+rise;
        int noseWidth=(int)MathF.Ceiling(Math.Max(0,gap))+landing;
        float noseX=dir>0?edge:edge-noseWidth;
        if(Collision.SolidCollision(new Vector2(p.position.X,headY),p.width,lift)||
           Collision.SolidCollision(new Vector2(noseX,topY),noseWidth,p.height+lift-rise)){
            return 0;
        }
        LastRise=rise;
        return p.wet ? Math.Min(maxHold,hold+3) : hold;
    }
}
