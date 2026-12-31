using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ProjectZenith.Common;

// No no-clip flag or intermediate player position. A crossing consists of
// one checked move. The origin can be on a slope or in midair.
public readonly record struct RiftPath(float Travel, bool Blocked, int Columns, Vector2 Exit)
{
    public const int Limit=16, Maximum=20;
    // Half of the nominal 504 px dash distance, rounded to a whole tile.
    public static int Allowance(int bonus) =>
        Math.Clamp((504*(100+Math.Clamp(bonus,0,25))+1600)/3200,Limit,Maximum);

    public bool Crosses => Columns > 0;

    private static bool Solid(Tile tile) => tile.HasUnactuatedTile &&
        Main.tileSolid[tile.TileType] && !Main.tileSolidTop[tile.TileType];

    // Player boxes exclude their right/bottom edge. Subtracting .001f
    // rounds back to the edge deep underground and far from world spawn.
    private static int Before(float edge) => (int)MathF.Ceiling(edge/16f)-1;

    // Sloped cells may be used as footing, but a partial gap is never a
    // valid exit. Platforms and actuated tiles do not obstruct a dash.
    public static bool Clear(Vector2 at, int width, int height, bool landing)
    {
        if(!float.IsFinite(at.X) || !float.IsFinite(at.Y) || width<=0 || height<=0 ||
            width>128 || height>256 || at.X<0 || at.Y<0) return false;
        int left=(int)(at.X/16),right=Before(at.X+width);
        int top=(int)(at.Y/16),bottom=Before(at.Y+height);
        if(!WorldGen.InWorld(left,top,44) || !WorldGen.InWorld(right,bottom,44))return false;
        for(int x=left;x<=right;x++)
        for(int y=top;y<=bottom;y++){
            var tile=Main.tile[x,y];
            if(Solid(tile) && (!tile.IsHalfBlock || at.Y+height>y*16+8))return false;
            if(!landing)continue;
            if(tile.LiquidAmount>0 && tile.LiquidType is LiquidID.Lava or LiquidID.Shimmer)return false;
            if(tile.HasUnactuatedTile && (TileID.Sets.TouchDamageImmediate[tile.TileType]>0 ||
                TileID.Sets.TouchDamageHot[tile.TileType]))return false;
        }
        return !landing || !Collision.SolidCollision(at,width,height);
    }

    private static bool UnsafeFooting(Vector2 pos,Player p,int gravity)
    {
        int row=(int)MathF.Floor((pos.Y+(gravity>0?p.height+.25f:-.25f))/16);
        int right=Before(pos.X+p.width);
        for(int x=(int)(pos.X/16);x<=right;x++){
            var tile=Main.tile[x,row];
            if(tile.LiquidAmount>0&&tile.LiquidType is LiquidID.Lava or LiquidID.Shimmer)return true;
            if(tile.HasUnactuatedTile&&(TileID.Sets.TouchDamageImmediate[tile.TileType]>0||
                TileID.Sets.TouchDamageHot[tile.TileType]))return true;
        }
        return false;
    }

    // Try the level corridor first. Only raise the feet off a ledge.
    // If the original head is obstructed, this is still part of the
    // barrier, not a place to climb through a ceiling.
    private static bool Landing(Player p,Vector2 pos,int side,out Vector2 exit,out bool danger)
    {
        exit=pos;danger=false;
        int g=p.gravDir>0?1:-1;
        float feet=pos.Y+(g>0?p.height:0);
        float first=g>0?feet-MathF.Floor(feet/16)*16:MathF.Ceiling(feet/16)*16-feet;
        if(first<.01f)first=16;
        for(float lift=0;lift<=32.001f;lift=lift==0?first:lift+16){
            // A step starts at the edge by the wall, not in the middle
            // of the character. Never raise through a floating obstruction.
            if(lift>0){
                var support=Main.tile[side>0?(int)(pos.X/16):Before(pos.X+p.width),
                    (int)((feet-(lift-.25f)*g)/16)];
                if(!Solid(support)||support.IsHalfBlock||support.Slope!=0)return false;
                if(TileID.Sets.TouchDamageImmediate[support.TileType]>0||
                    TileID.Sets.TouchDamageHot[support.TileType]){danger=true;return false;}
            }
            var at=pos-Vector2.UnitY*(lift*g);
            if(!Clear(at,p.width,p.height,false)){
                if(lift==0&&!Clear(new Vector2(at.X,g>0?at.Y:at.Y+p.height-4),p.width,4,false))
                    return false;
                continue;
            }
            if(!Clear(at,p.width,p.height,true)||UnsafeFooting(at,p,g)){
                danger=true;
                return false;
            }
            exit=at;
            return true;
        }
        return false;
    }

    // The first clear player box can be a small opening inside a Living
    // Tree. Prefer the far side of a short enclosed pocket. Count the
    // pocket too. Reject a dangerous candidate instead of skipping past it.
    private static bool Pocket(Player p,Vector2 at,int side)
    {
        for(int i=1;i<=3;i++){
            var next=at+new Vector2(16*i*side,0);
            if(!Clear(next,p.width,p.height,false))return true;
        }
        return false;
    }
    public static RiftPath Scan(Player p,int side,float stride,bool allow,int limit=Limit)
    {
        Vector2 pos=p.position;
        var free=new RiftPath(stride,false,0,default);
        if(side is not (-1 or 1) || !float.IsFinite(stride) || stride<=0 || stride>48)return default;
        // Reuse the jump solver's triangle test at takeoff. A foot in
        // the empty half of a slope is not embedded in the wall.
        if(!float.IsFinite(pos.X)||!float.IsFinite(pos.Y)||p.width<=0||p.height<=0||
            p.width>128||p.height>256||!WorldGen.InWorld((int)pos.X/16,(int)pos.Y/16,44)||
            ObstacleJump.Inside(p,pos))return free;
        limit=Math.Clamp(limit,1,Maximum);
        float edge=pos.X+(side>0?p.width:0);
        int first=side>0?(int)(edge/16):Before(edge);
        int top=(int)(pos.Y/16),bottom=Before(pos.Y+p.height);
        for(int x=first;;x+=side) {
            float distance=(x*16+(side<0?16:0)-edge)*side;
            if(distance>stride+.001f)return free;
            if(!WorldGen.InWorld(x,top,44)||!WorldGen.InWorld(x,bottom,44))return new(0,true,0,default);
            bool wall=false;
            for(int y=top;y<=bottom && !wall;y++){
                var tile=Main.tile[x,y];
                if(!Solid(tile) || tile.IsHalfBlock && pos.Y+p.height<=y*16+8)continue;
                // A slope underfoot is an ordinary walking surface.
                if(tile.Slope!=0 && (p.gravDir>0?pos.Y+p.height-y*16:(y+1)*16-pos.Y)<=16f)continue;
                wall=true;
            }
            if(!wall)continue;
            float step=Math.Clamp(distance,0,stride);
            var stop=new RiftPath(step,true,0,default);
            if(!allow||distance<-.025f)return stop;
            for(int n=1;n<=limit;n++){
                // Count the barrier from its near face to its far face.
                // A complete player-width opening is required beyond it.
                int column=x+side*n;
                if(!WorldGen.InWorld(column,top,44)||!WorldGen.InWorld(column,bottom,44))break;
                if (!NPC.downedGolemBoss) {
                    for(int y=top;y<=bottom;y++) {
                        var t=Main.tile[column-side,y];
                        if(t.HasTile && t.TileType==Terraria.ID.TileID.LihzahrdBrick ||
                            Main.tile[column,y].WallType==Terraria.ID.WallID.LihzahrdBrickUnsafe) return stop;
                    }
                }
                var dest=new Vector2((side>0?column*16:(column+1)*16-p.width)+side*.5f,pos.Y);
                if(!Landing(p,dest,side,out var exit,out bool danger)){
                    if(danger)return stop;
                    continue;
                }
                var success=new RiftPath(step,true,n,exit);
                if(!Pocket(p,exit,side))return success;
            }
            // A second trunk wall just beyond the budget is not an exit.
            return stop;
        }
    }
}
