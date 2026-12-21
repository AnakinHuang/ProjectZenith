using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ProjectZenith.Common;

public sealed partial class ObstacleJump
{
    private Vector2 before;
    private bool monitor, supported;
    private int safeguard;

    // Same two-pixel quantization as WaterCollision. Only the top tile
    // counts, so a submerged swimmer cannot step up a column of water.
    private static bool Surface(Player p, Vector2 at, float depth, out float line)
    {
        line = float.MaxValue;
        if (p.gravDir <= 0 || !(p.waterWalk || p.waterWalk2) || p.controlDown) return false;
        float feet = at.Y + p.height;
        int first = (int)((at.X + .01f) / 16);
        int last = (int)((at.X + p.width - .01f) / 16);
        for (int x = first; x <= last; x++)
        for (int y = (int)((feet - depth) / 16); y <= (int)((feet + 2f) / 16); y++) {
            if (!WorldGen.InWorld(x,y,2)) continue;
            var t = Main.tile[x,y];
            if (t.LiquidAmount == 0 || Main.tile[x,y-1].LiquidAmount != 0 ||
                (Solid(t) && !t.IsHalfBlock && t.Slope == 0) ||
                t.LiquidType == LiquidID.Shimmer || (t.LiquidType == LiquidID.Lava && !p.waterWalk)) continue;
            float top = y * 16 + 14 - 2 * (t.LiquidAmount / 32);
            if (feet >= top - 2f && feet <= top + depth) line = Math.Min(line,top);
        }
        return line != float.MaxValue;
    }

    private static bool Floor(Player p, float feet, int g) =>
        Collision.SolidCollision(new Vector2(p.position.X+1, g>0 ? feet-.25f : feet-2.25f),p.width-2,3,g>0) ||
        // The only contact can be the last pixel at a ramp crest.
        (Inside(p,p.position+Vector2.UnitY*g) && !Inside(p,p.position));

    // AABB overlap with the occupied half of a slope. SolidCollision alone
    // also reports the empty triangle on a slope as a wall.
    internal static bool Inside(Player p, Vector2 at)
    {
        const float eps = .025f;
        float l=at.X+eps, r=at.X+p.width-eps, u=at.Y+eps, d=at.Y+p.height-eps;
        for (int i=(int)(l/16);i<=(int)(r/16);i++)
        for (int j=(int)(u/16);j<=(int)(d/16);j++) {
            if (!WorldGen.InWorld(i,j,1)) continue;
            var t=Main.tile[i,j];
            if (!Solid(t)) continue;
            float x=i*16, y=j*16;
            if (t.IsHalfBlock && d<=y+8) continue;
            switch ((int)t.Slope) {
                case 1: if (d-y<=l-x) continue; break;
                case 2: if (d-y<=x+16-r) continue; break;
                case 3: if (u-y>=x+16-l) continue; break;
                case 4: if (u-y>=r-x) continue; break;
            }
            return true;
        }
        return false;
    }

    private void BeginStep(Player p)
    {
        before=p.position;
        monitor=true;
        supported=p.gravDir>0 && Math.Abs(p.velocity.Y)<1.3f &&
            (Floor(p,p.Bottom.Y,1) || Surface(p,before,1f,out _));
        if (safeguard>0) safeguard--;
    }

    // Clip only the blocked component of a recent assisted hop. Starting
    // inside a tile, a teleport or changing the hitbox is not a walking step.
    private static Vector2 Slide(Player p, Vector2 origin, Vector2 delta)
    {
        if (!Inside(p,origin+delta)) return origin+delta;
        float lo=0,hi=1;
        for (int i=0;i<12;i++) {
            float f=(lo+hi)*.5f;
            if (Inside(p,origin+delta*f)) hi=f; else lo=f;
        }
        return origin+delta*lo;
    }

    internal void FinishStep(Player p, bool equipped)
    {
        if (!monitor) return;
        monitor=false;
        if (!equipped || p.whoAmI!=Main.myPlayer || p.dead || !p.active ||
            p.controlDown || p.mount.Active || p.pulley || p.grapCount>0) return;
        Vector2 move=p.position-before;
        if (!float.IsFinite(move.LengthSquared()) || Math.Abs(move.X)>48 || Math.Abs(move.Y)>48) return;
        if (safeguard>0 && Inside(p,p.position) && !Inside(p,before)) {
            // Allow the player to rise alongside a cliff, and land on its
            // top once the feet clear it, without snapping through the lip.
            Vector2 start=Slide(p,before,new Vector2(0,move.Y));
            Vector2 end=Slide(p,start,new Vector2(move.X,0));
            if (Math.Abs(p.position.X-end.X)>.025f) p.velocity.X=0;
            if (Math.Abs(p.position.Y-end.Y)>.025f) p.velocity.Y=0;
            p.position=end;
        }
        // At the low edge of a descending step the adjacent slope can
        // repeatedly cancel gravity one tile above the actual floor. Only
        // settle onto a verified flat support within this tick's fall.
        if (stalled>=2 && p.gravDir>0 && p.velocity.Y>1f && Math.Abs(move.X)<.04f &&
            Math.Abs(move.Y)<.5f && !p.wet && !Inside(p,p.position)) {
            float feet=p.Bottom.Y;
            float down=Math.Min(p.velocity.Y,16);
            int row=(int)((feet+down)/16);
            float drop=float.MaxValue;
            for (int i=(int)((p.position.X+.025f)/16);i<=(int)((p.position.X+p.width-.025f)/16);i++)
            for (int j=row-1;j<=row;j++) {
                if(!WorldGen.InWorld(i,j,2)) continue;
                var t=Main.tile[i,j];
                if(!Solid(t) || t.Slope!=0) continue;
                float diff=j*16+(t.IsHalfBlock?8:0)-feet;
                if(diff>=0 && diff<=down+.01f) drop=Math.Min(drop,diff);
            }
            if (drop!=float.MaxValue && !Inside(p,p.position+Vector2.UnitY*drop) &&
                !Surface(p,p.position+Vector2.UnitY*drop,down,out _)) {
                p.position.Y+=drop;
                p.velocity.Y=0;
            }
        }
        // StepDown can lower a foot onto a half slab *after* checking
        // water walking. Bridge at most one tile from firm footing and
        // only when the actual hitbox has reached the open surface.
        if (!supported || p.justJumped || p.velocity.Y<-.01f || p.velocity.Y>1.3f ||
            !Surface(p,p.position,16.01f,out float line)) return;
        float rise=p.Bottom.Y-line;
        if (rise<=0 || before.Y+p.height-line>16.01f) return;
        var to=new Vector2(p.position.X,line-p.height);
        if (Inside(p,to)) return;
        p.position=to;
        p.velocity.Y=0;
    }
}
