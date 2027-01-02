using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ProjectZenith.Common;

// A Rush callback supplies the new NPC type, not a player slot. Keep the previous
// boss's party over the dialogue, but sample live positions only at spawn time.
public sealed partial class RushFinale {
    private readonly record struct Fighter(Player Body,string Name,bool Target);
    private static readonly Dictionary<int,Fighter> party=new();
    private static Vector2 lastFight;
    private static bool haveFight;
    private static void ForgetParty(){
        party.Clear();haveFight=false;lastFight=default;
    }
    private static bool Alive(Player p)=>p!=null&&p.active&&!p.dead&&!p.ghost&&p.statLife>0&&
        (uint)p.whoAmI<Main.maxPlayers&&ReferenceEquals(Main.player[p.whoAmI],p)&&
        float.IsFinite(p.Center.X)&&float.IsFinite(p.Center.Y);
    private static bool Bot(Player p)=>TrialParty.IsBot(p.whoAmI)||TerraBotWard.Owns(p);
    private static void RememberParty(NPC previous){
        ForgetParty();
        if(previous==null)return;
        lastFight=previous.Center;
        haveFight=previous.width>0&&previous.height>0&&lastFight.X>=16&&lastFight.Y>=16&&
            lastFight.X<Main.maxTilesX*16&&lastFight.Y<Main.maxTilesY*16;
        foreach(var p in Main.ActivePlayers){
            int id=p.whoAmI;
            if(p.ghost||(!previous.playerInteraction[id]&&previous.target!=id))continue;
            party[id]=new(p,p.name,previous.target==id);
        }
    }
    private static bool Returning(Player p,out bool target){
        bool found=party.TryGetValue(p.whoAmI,out var f)&&ReferenceEquals(f.Body,p)&&f.Name==p.name;
        target=found&&f.Target;
        return found;
    }
    private static Player ChooseLeader(){
        Player best=null;int priority=-1;float distance=float.MaxValue;
        foreach(var p in Main.ActivePlayers){
            if(!Alive(p)||Bot(p))continue;
            // Never consult the server's local-player sentinel or a world spawn.
            if(Main.netMode==NetmodeID.SinglePlayer&&p.whoAmI==Main.myPlayer)return p;
            float d=haveFight?p.DistanceSQ(lastFight):0;
            int score=Returning(p,out bool target)?(target?2:1):0;
            // A target who died and respawned in town during the dialogue
            // should not outrank another fighter still next to the kill.
            if(score>0&&haveFight&&d<=DuelField.OpenRange*DuelField.OpenRange)score+=2;
            if(score<priority||score==priority&&d>=distance)continue;
            best=p;priority=score;distance=d;
        }
        return best;
    }
    private static List<Player> Roster(Player leader,bool walls){
        var result=new List<Player>{leader};
        foreach(var p in Main.ActivePlayers){
            if(!Alive(p)||p==leader||Bot(p))continue;
            bool close=p.DistanceSQ(leader.Center)<=DuelField.OpenRange*DuelField.OpenRange;
            if(close||walls&&Returning(p,out _))result.Add(p);
        }
        foreach(var p in Main.ActivePlayers){
            if(!Alive(p)||!Bot(p)||TerraBotWard.Linked&&!TerraBotWard.Owns(p))continue;
            // A companion that respawned in town cannot move the arena. It
            // may return with an enrolled owner or its own previous combat seat.
            bool close=p.DistanceSQ(leader.Center)<=DuelField.OpenRange*DuelField.OpenRange;
            if(close||walls&&(Returning(p,out _)||TrialParty.FollowsAny(p,result)))result.Add(p);
        }
        return result;
    }
}

internal static partial class DuelField {
    // Prefer a legal pocket close to the players (including the Underworld).
    // Test the actual frame, landing area and complete scaled NPC hitbox.
    // In VII the last stand converges here even after both wall contractions.
    private static bool RushSite(Point from,List<Player> fighters,bool auric,out Point site,out Vector2 body){
        int span=auric?Initial:96;
        int width=auric?TrialSize.Width:100,height=auric?TrialSize.Height:100;
        int left=Border+span,top=Border+Height(span);
        int right=Main.maxTilesX-left,bottom=Main.maxTilesY-top;
        site=default;body=default;
        if(right<left||bottom<top)return false;
        int cx=Math.Clamp(from.X,left,right),cy=Math.Clamp(from.Y-6,top,bottom);
        bool Try(Point c,out Vector2 at){
            at=default;
            if(!InWorld(c,span)||Box(c,span).Contains(Main.spawnTileX*16,Main.spawnTileY*16)||!Room(c,span))return false;
            var hub=c.ToVector2()*16;
            foreach(var p in fighters)if(!Safe(hub-p.Size*.5f,p.width,p.height))return false;
            // Reserve room to orbit the 176px inner wall without tunnelling.
            if(auric&&!Safe(hub-new Vector2(320),640,640))return false;
            for(int i=0;i<5;i++){
                at=hub+(i switch{
                    0=>new Vector2(0,-248),1=>new Vector2(224,-208),2=>new Vector2(-224,-208),
                    3=>new Vector2(196,-104),_=>new Vector2(-196,-104)});
                if(Safe(at-new Vector2(width,height)*.5f,width,height))return true;
            }
            return false;
        }
        for(int ring=0;ring<=10;ring++)
            for(int dy=-ring;dy<=ring;dy++)
                for(int dx=-ring;dx<=ring;dx++){
                    if(Math.Max(Math.Abs(dx),Math.Abs(dy))!=ring)continue;
                    site=new(cx+dx*24,cy+dy*18);
                    if(Try(site,out body))return true;
                }
        // A cavern or a very dense town may have no local room. Look for
        // open sky over the party, without constructing or destroying tiles.
        for(int y=cy-192;y>=top;y-=32)
            for(int k=0;k<=12;k++){
                site=new(cx+(k+1)/2*96*(k%2==1?-1:1),y);
                if(Try(site,out body))return true;
            }
        for(int y=top;y<=Math.Min(bottom,top+192);y+=32)
            for(int x=left;x<=right;x+=64){
                site=new(x,y);
                if(Try(site,out body))return true;
            }
        return false;
    }
    // Unbounded fights keep every player in place. The flying boss can
    // phase through terrain, but prefer a clear visible opening if available.
    private static Vector2 OpenAuricSpawn(Player leader,Vector2 preferred){
        int w=TrialSize.Width,h=TrialSize.Height;
        bool Clear(Vector2 at)=>Vector2.DistanceSquared(at,leader.Center)>=160*160&&
            Safe(at-new Vector2(w,h)*.5f,w,h);
        if(Clear(preferred))return preferred;
        for(int ring=0;ring<5;ring++){
            float range=ring==0?248:ring==1?192:128+ring*96;
            for(int i=0;i<24;i++){
                int step=(i+1)/2*(i%2==0?-1:1);
                var at=leader.Center-Vector2.UnitY.RotatedBy(step*MathHelper.TwoPi/24)*range;
                if(Clear(at))return at;
            }
        }
        return preferred;
    }
    internal static bool RushRoster(Player leader,List<Player> fighters,out Vector2 spawn,bool auric=false){
        spawn=default;
        if(!SoulWorld.Host||!(auric?RushFinale.Auric:RushFinale.Last)||Running||fighters.Count==0||fighters[0]!=leader)return false;
        Reset();LockRules();
        Point tile=leader.Center.ToTileCoordinates();
        if(Walls&&!RushSite(tile,fighters,auric,out Centre,out spawn)){
            // A tiny custom world may have no legal bounded arena. Leave
            // every actor free instead of stranding the native countdown.
            Walls=Mounts=false;
            fighters.RemoveAll(p=>p!=leader&&p.DistanceSQ(leader.Center)>OpenRange*OpenRange);
        }
        if(!Walls){
            // Centre is a bookkeeping anchor only. No town, tile or box filter.
            Centre=tile;
            spawn=Clamp(leader.Center+new Vector2(0,-248),
                new Rectangle(160,160,16*(Main.maxTilesX-20),16*(Main.maxTilesY-20)),64,64);
            if((spawn-leader.Center).LengthSquared()<120*120)
                spawn=Clamp(leader.Center+new Vector2(leader.direction*235,96),
                    new Rectangle(160,160,16*(Main.maxTilesX-20),16*(Main.maxTilesY-20)),64,64);
        }
        if(auric&&!Walls)spawn=OpenAuricSpawn(leader,spawn);
        rushField=true;
        Leader=leader.whoAmI;Stage=auric?7:8;Refinement=auric?3:0;Radius=Goal=auric?Initial:96;Sky=Walls;
        foreach(var p in fighters)joined[p.whoAmI]=true;
        if(!Walls)return true;
        foreach(var p in fighters){
            int id=p.whoAmI;
            origin[id]=p.position;
            var landing=Centre.ToVector2()*16-p.Size*.5f;
            Warp(p,landing);
            if(!Fits(p.position,p)||!Safe(p.position,p.width,p.height)){Finish();return false;}
            lastSafe[id]=p.position;
        }
        return true;
    }
}
