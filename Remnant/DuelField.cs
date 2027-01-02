using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using static ProjectZenith.Common.Chapters;

namespace ProjectZenith.Common;

// A server-owned, ephemeral duel. The lattice never installs tiles or saves
// arena state. In particular an interrupted save cannot leave walls in a base.
internal static partial class DuelField {
    internal const int Initial=84, Border=44;
    internal static int Leader=-1, Stage, Timer, Radius=Initial, Goal=Initial, Boss=-1;
    internal static int Refinement;
    private static int closing;
    internal static bool Closing=>closing>0;
    internal const int Waiting=30000;
    internal static bool Lobby=>Running&&Timer==Waiting;
    internal static bool Sky;
    private static bool rushField; // host-only return and retirement policy
    // The server locks this choice when opening the lobby. The roster,
    // boss budget, rewards and invitations do not depend on wall physics.
    internal static bool Walls { get; private set; }
    internal static bool Mounts { get; private set; }
    internal static bool PermitMounts=>ModContent.GetInstance<ZenithBalance>().TrialMounts;
    private static void LockRules(){
        Walls=Planned;
        Mounts=Walls&&PermitMounts;
    }
    internal static bool Bounded=>(Fighting||Closing)&&Walls;
    internal static bool UseWalls(TrialBoundary setting,int difficulty)=>setting switch {
        TrialBoundary.Always=>true, TrialBoundary.Never=>false, _=>difficulty==3
    };
    internal static bool Planned=>UseWalls(ModContent.GetInstance<ZenithBalance>().TrialWalls,TrialFight.Difficulty);
    internal static Point Centre;
    private static int keeper=-1, tick;
    private static readonly bool[] joined=new bool[256];
    // Server-only. A vacant slot, a new bot, or a new connection is never an invitation.
    private readonly record struct ReturnSeat(Player Body,string Name,bool Bot);
    private static readonly ReturnSeat[] returning=new ReturnSeat[256];
    internal static bool Awaiting(int id)=>(uint)id<Main.maxPlayers&&returning[id].Body!=null;
    private static void ForgetCombat(int id){
        lastSafe[id]=default;reEntry[id]=0;RiteBoundary.Forget(id);
        if((uint)Boss>=Main.maxNPCs)return;
        switch(Main.npc[Boss].ModNPC){
            case TrialAvatar a:a.ForgetAttacker(id);break;
            case ZenithGod g:g.ForgetAttacker(id);break;
        }
    }
    private static bool Rejoin(NPC boss){
        bool changed=false;
        for(int i=0;i<Main.maxPlayers;i++){
            var seat=returning[i];
            if(seat.Body==null)continue;
            Player p=Main.player[i];
            if(!ReferenceEquals(p,seat.Body)||!p.active||p.ghost||p.name!=seat.Name||
                seat.Bot!=TrialParty.IsBot(i)||boss.ModNPC is ZenithGod g&&!g.Enrolled(p)){
                returning[i]=default;origin[i]=default;continue;
            }
            if(p.dead||p.statLife<=0||seat.Bot&&TerraBotWard.Linked&&!TerraBotWard.Owns(p))continue;
            if(Bounded?(!Fits(p.position,p)||!Safe(p.position,p.width,p.height)):
                !(p.DistanceSQ(boss.Center)<=OpenRange*OpenRange))continue;
            // No warp from spawn, level rescale, new loot registration or fresh encounter.
            returning[i]=default;ForgetCombat(i);joined[i]=true;
            lastSafe[i]=p.position;changed=true;
        }
        return changed;
    }
    private static readonly Vector2[] origin=new Vector2[256], lastSafe=new Vector2[256];
    private static readonly int[] reEntry=new int[256];
    internal static bool Running=>Leader>=0;
    internal static bool Fighting=>Running&&Boss>=0&&!Closing;
    // Remember the local invitation only for the farewell camera. The
    // authoritative roster still removes a fallen player immediately.
    internal static bool LocalEntrant {get;private set;}
    internal static bool HasRoster=>Running&&Timer==0;
    internal static int Count {get{int n=0;foreach(bool b in joined)if(b)n++;return n;}}
    internal static bool Member(int id)=>(uint)id<Main.maxPlayers&&joined[id];
    internal static bool Allows(int id)=>!Fighting||Member(id);
    internal static int Height(int radius)=>radius==96?60:48-(Initial-radius)/2;
    internal static Rectangle Box(Point centre,int radius){
        int h=Height(radius);
        return new((centre.X-radius)*16,(centre.Y-h)*16,radius*32,h*32);
    }
    internal static Rectangle Bounds=>Box(Centre,Radius);
    internal static bool Inside(Vector2 p)=>!Bounded||Bounds.Contains(p.ToPoint());
    internal static Vector2 Clamp(Vector2 c,Rectangle b,float dx,float dy)=>
        new(Math.Clamp(c.X,b.Left+dx,b.Right-dx),Math.Clamp(c.Y,b.Top+dy,b.Bottom-dy));
    // Clip line weapons and their visible telegraph against the same plane.
    internal static float Limit(Vector2 p,Vector2 d,float length,int padding=0){
        if(!Bounded)return length;
        var box=Bounds;
        if(padding>0)box.Inflate(-padding,-padding);
        if(d.X!=0)length=Math.Min(length,((d.X>0?box.Right:box.Left)-p.X)/d.X);
        if(d.Y!=0)length=Math.Min(length,((d.Y>0?box.Bottom:box.Top)-p.Y)/d.Y);
        return Math.Max(0,length);
    }
    internal static bool Trim(Vector2 prev,ref Vector2 end){
        if(!Bounded||Inside(end))return false;
        Vector2 delta=end-prev;
        end=prev+delta*Limit(prev,delta,1);
        return true;
    }
    internal static Vector2 Spawn(Player p){
        var pt=p.Center+new Vector2(p.direction*235,-105);
        return Walls?Clamp(pt,Bounds,80,105):pt;
    }
    // Excessive separation is checked per owner, including long-lived minions.
    // A nearby partner cannot extend a remote player's attack range.
    internal const int OpenRange=4200;
    internal static bool InReach(int id,Vector2 boss){
        if(!Fighting)return true;
        if(!Member(id))return false;
        var p=Main.player[id];
        return p!=null&&p.active&&!p.ghost&&!p.dead&&
            (Bounded?Fits(p.position,p):p.DistanceSQ(boss)<=OpenRange*OpenRange);
    }
    // Check direct strikes, net strikes and target selection against the same roster.
    internal static bool MayAttack(Player p,NPC target){
        if(!Fighting||target?.ModNPC is not (TrialAvatar or ZenithGod or TrialDragon or CrownWyrm))return true;
        if(p==null||(uint)p.whoAmI>=Main.maxPlayers||!ReferenceEquals(Main.player[p.whoAmI],p)||
            !p.active||p.dead||p.ghost||!Member(p.whoAmI))return false;
        NPC anchor=(target.ModNPC is TrialDragon or CrownWyrm)&&(uint)Boss<Main.maxNPCs?Main.npc[Boss]:target;
        return anchor!=null&&InReach(p.whoAmI,anchor.Center);
    }
    internal static int Nearest(Vector2 pos){
        int id=Main.maxPlayers;float dist=float.MaxValue;
        foreach(var p in Main.ActivePlayers){
            if(p.dead||p.ghost||!Member(p.whoAmI))continue;
            float d=Vector2.DistanceSquared(p.Center,pos);
            if(d<dist){id=p.whoAmI;dist=d;}
        }
        return id;
    }
    internal static void Sync(int toWho=-1){
        if(Main.netMode!=NetmodeID.Server)return;
        var w=SoulWire.Packet(SoulAction.FieldState);
        Write(w);w.Send(toWho);
    }
    internal static void Write(BinaryWriter w){
        w.Write((short)Leader);if(!Running)return;
        w.Write((byte)Stage);w.Write((short)Timer);w.Write((short)Boss);w.Write(Sky);w.Write(Walls);w.Write(Mounts);w.Write((byte)Refinement);w.Write((short)closing);
        w.Write((short)Centre.X);w.Write((short)Centre.Y);w.Write((byte)Radius);w.Write((byte)Goal);
        w.Write((byte)Count);
        for(int i=0;i<Main.maxPlayers;i++)if(joined[i])w.Write((byte)i);
    }
    internal static void Read(BinaryReader r){
        int id=r.ReadInt16();
        if(id<0){Reset();return;}
        bool start=!Running||!Fighting;
        Leader=id;Stage=r.ReadByte();Timer=r.ReadInt16();Boss=r.ReadInt16();Sky=r.ReadBoolean();Walls=r.ReadBoolean();Mounts=r.ReadBoolean()&&Walls;Refinement=r.ReadByte();closing=r.ReadInt16();
        Centre=new(r.ReadInt16(),r.ReadInt16());Radius=r.ReadByte();Goal=r.ReadByte();
        bool prior=Member(Main.myPlayer);
        Array.Clear(joined);
        for(int i=r.ReadByte();i>0;i--)joined[r.ReadByte()]=true;
        if(prior!=Member(Main.myPlayer)&&(uint)Main.myPlayer<Main.maxPlayers){
            RiteBoundary.Forget(Main.myPlayer);lastSafe[Main.myPlayer]=default;
        }
        if(start&&Fighting){Array.Clear(lastSafe);LocalEntrant=Member(Main.myPlayer);}
    }
    internal static void Reset(){
        RiteBoundary.Reset();
        keeper=Boss=Leader=-1;Stage=Refinement=closing=Timer=tick=0;Radius=Goal=Initial;rushField=Sky=Walls=Mounts=LocalEntrant=false;
        Centre=default;Array.Clear(joined);Array.Clear(returning);Array.Clear(lastSafe);Array.Clear(origin);Array.Clear(reEntry);
    }
    // Independent of Main.LocalPlayer; the server rejects housing, real town
    // residents and their homes even if the player has remote NPC chat.
    internal static bool InWorld(Point at,int r=Initial)=>at.X-r>=Border&&at.X+r<=Main.maxTilesX-Border&&
        at.Y-Height(r)>=Border&&at.Y+Height(r)<=Main.maxTilesY-Border;
    internal static bool NearTown(Point c,int r=Initial){
        var b=Box(c,r);b.Inflate(16*14,16*12);
        foreach(var n in Main.ActiveNPCs){
            if(!n.townNPC&&n.ModNPC is not AscentKeeper)continue;
            if(b.Intersects(n.Hitbox)||(!n.homeless&&n.homeTileX>0&&b.Contains(n.homeTileX*16,n.homeTileY*16)))return true;
        }
        return false;
    }
    internal static bool Safe(Vector2 pos,int w,int h){
        if(!float.IsFinite(pos.X)||!float.IsFinite(pos.Y)||pos.X<240||pos.Y<240||
            pos.X+w>Main.maxTilesX*16-240||pos.Y+h>Main.maxTilesY*16-240)return false;
        if(Collision.SolidCollision(pos,w,h)||Collision.LavaCollision(pos,w,h))return false;
        for(int y=(int)pos.Y/16;y<=((int)pos.Y+h-1)/16;y++)for(int x=(int)pos.X/16;x<=((int)pos.X+w-1)/16;x++){
            var t=Main.tile[x,y];
            if(t.LiquidAmount>96||t.HasUnactuatedTile&&t.TileType is TileID.Spikes or TileID.WoodenSpikes or TileID.DemonAltar)return false;
        }
        return true;
    }
    private static bool Room(Point c,int r=Initial){
        if(!InWorld(c,r)||NearTown(c,r)||!Safe(c.ToVector2()*16-new Vector2(48,48),96,96))return false;
        // Permit normal terrain, arenas, rails and platforms, but reject a
        // pocket inside a mountain. Stop sampling as soon as it is too solid.
        int solid=0;
        for(int y=-36;y<=36;y+=6)for(int x=-72;x<=72;x+=6)
            if(WorldGen.SolidTile(c.X+x,c.Y+y)&&++solid>118)return false;
        return true;
    }
    internal static bool Locate(Point from,Func<Point,bool> usable,out Point target){
        // Straight up, then both sides. Every location is inside world margins.
        for(int dy=96;from.Y-dy>=Border+48;dy+=48)
            for(int k=0;k<=6;k++){
                int off=(k+1)/2*112*(k%2==1?-1:1);
                Point next=new(from.X+off,from.Y-dy);
                if(InWorld(next)&&usable(next)){target=next;return true;}
            }
        target=default;return false;
    }
    internal static bool Eligible(int stage,Player p)=>stage==8?SoulWorld.End(SoulWorld.For(p)):SoulWorld.Ready(stage);
    internal static void Arrange(Player p,int npc,int stage,bool sky){
        if(!SoulWorld.Host||stage is <1 or >8||Running||TrialFight.Busy()||SoulWorld.Awakening>0||p.ghost||
            !Eligible(stage,p)||npc==TrialSeal.Portable&&!TrialSeal.Has(p,stage)){
            SoulWire.Voice("Fight",p);return;
        }
        Point here=p.Center.ToTileCoordinates();
        Point site=new(here.X,here.Y-11);
        int span=stage==8?96:Initial;
        if(sky?!Locate(here,c=>Room(c,span),out site):!InWorld(site,span)||NearTown(site,span)||!Safe(p.position,p.width,p.height)){
            SoulWire.Voice(sky?"Sky":"Ground",p);return;
        }
        Reset();Leader=p.whoAmI;joined[Leader]=true;keeper=npc;Stage=stage;Radius=Goal=span;Refinement=TrialAvatar.Bracket(p,stage);
        Centre=site;Sky=sky;LockRules();Timer=Waiting;
        Sync();
    }
    internal static bool Nearby(Player p)=>Running&&(uint)Leader<Main.maxPlayers&&
        p.Distance(Main.player[Leader].Center)<=1350&&
        (Sky||!Walls||Box(Centre,Initial-6).Contains(p.Hitbox));
    internal static void ReadyUp(Player p,int stage){
        if(!SoulWorld.Host||!Lobby||Stage!=stage||p.whoAmI!=Leader||!p.active||p.dead||p.ghost)return;
        if(keeper==TrialSeal.Portable&&!TrialSeal.Has(p,stage)){SoulWire.Voice("SealBack",p);return;}
        Timer=Main.netMode==NetmodeID.Server?180:60;Sync();
    }
    internal static void Respond(Player p,bool enter){
        if(!SoulWorld.Host||!Running||p.ghost)return;
        int id=p.whoAmI;
        if(enter){
            if(Timer<=0||Member(id)||!Nearby(p))return;
            joined[id]=true;
        } else {
            if(!Member(id))return;
            if(Leader==id&&Timer>0){Finish();return;}
            if(Timer==0)return;
            joined[id]=false;
        }
        Sync();
    }
    internal static void Drop(int id){
        if(!SoulWorld.Host||!Running||(uint)id>=Main.maxPlayers)return;
        if(!Member(id)&&!Awaiting(id))return;
        returning[id]=default;ForgetCombat(id);
        if(id==Leader&&Timer>0){Finish();return;}
        joined[id]=false;origin[id]=lastSafe[id]=default;Sync();
    }
    internal static void Bind(int index){
        if(!Running)return;
        Boss=index;LocalEntrant=Member(Main.myPlayer);Sync();
    }
    internal static void Warp(Player p,Vector2 dest){
        p.RemoveAllGrapplingHooks();p.velocity=Vector2.Zero;
        // A fallback site or a return seat can lie beyond a remote player's loaded map.
        if(Main.netMode==NetmodeID.Server&&!TrialParty.IsBot(p.whoAmI)&&!TerraBotWard.Owns(p)&&
            Netplay.Clients[p.whoAmI] is {IsActive:true,State:10})
            RemoteClient.CheckSection(p.whoAmI,dest);
        p.Teleport(dest,TeleportationStyleID.RodOfDiscord);
        p.fallStart=p.fallStart2=(int)(dest.Y/16);
        if(Main.netMode==NetmodeID.Server)
            NetMessage.SendData(MessageID.TeleportEntity,-1,-1,null,0,p.whoAmI,dest.X,dest.Y,TeleportationStyleID.RodOfDiscord);
    }
    internal static void Retire(int ticks){
        if(!Running||ticks<=0){Finish();return;}
        closing=ticks;Sync();
    }
    private static bool ReturnHome(Player p,Vector2 home){
        if(Safe(home,p.width,p.height)){Warp(p,home);return true;}
        // Lava can flow over a former seat during a long Rush fight.
        // Prefer a nearby clear position over abandoning a player in the sky.
        if(!rushField)return false;
        for(int d=1;d<=12;d++)for(int y=-d;y<=d;y++)for(int x=-d;x<=d;x++){
            if(Math.Max(Math.Abs(x),Math.Abs(y))!=d)continue;
            var at=home+new Vector2(x,y)*16;
            if(Safe(at,p.width,p.height)){Warp(p,at);return true;}
        }
        return false;
    }
    internal static void Finish(){
        if(!Running)return;
        int exact=0,near=0,blocked=0;
        if(SoulWorld.Host&&Sky){
            foreach(var p in Main.ActivePlayers){
                var home=origin[p.whoAmI];
                if(p.dead||p.ghost||!Member(p.whoAmI)||home==Vector2.Zero)continue;
                if(!ReturnHome(p,home))blocked++;
                else if(Vector2.DistanceSquared(p.position,home)<1)exact++;
                else near++;
            }
        }
        if(rushField&&Stage==7)
            ModContent.GetInstance<RushFinale>().Mod.Logger.Debug($"[PZ auric] release walls={Walls} exact={exact} nearby={near} blocked={blocked}");
        Reset();Sync();
    }
    private static void Cancel(string reason){
        if((uint)Leader<Main.maxPlayers&&Main.player[Leader].active)SoulWire.Voice(reason,Main.player[Leader]);
        Finish();
    }
    // Keep the pre-warp checks on both ends. Never infer participation from a bot's creator.
    private static System.Collections.Generic.List<(string key,string name)> EnrolFollowers(){
        if(!TrialParty.Available)return null;
        var notices=new System.Collections.Generic.List<(string key,string name)>();
        foreach(var follower in Main.ActivePlayers){
            int id=follower.whoAmI;
            if(Member(id)||follower.dead||follower.ghost||!TrialParty.IsBot(id))continue;
            if(!TrialParty.Joins(follower)){
                if(follower.Distance(Main.player[Leader].Center)<=1350)notices.Add(("BotOut",follower.name));
                continue;
            }
            if(!Safe(follower.position,follower.width,follower.height)||
               Sky&&!Safe(Centre.ToVector2()*16-follower.Size/2,follower.width,follower.height)){
                notices.Add(("BotSite",follower.name));
                continue;
            }
            joined[id]=true;
            notices.Add(("BotJoined",follower.name));
        }
        return notices;
    }
    private static void Begin(Player leader){
        if(Stage==7){
            SoulWorld.Record(leader,SoulWorld.For(leader));
            if(TrialAvatar.Bracket(leader,Stage)!=Refinement){
                SoulWire.Broadcast();
                int next=TrialAvatar.Bracket(leader,7);
                foreach(var v in Main.ActivePlayers)if(Member(v.whoAmI))
                    SoulWire.Voice("Gained",v,SoulWire.TierText(next));
                Finish();return;
            }
        }
        if(TrialFight.Busy()||SoulWorld.Awakening>0||!Eligible(Stage,leader)||!TrialSeal.Source(leader,keeper,Stage)||
            NearTown(Centre,Radius)||!InWorld(Centre,Radius)||!Nearby(leader)||Sky&&!Room(Centre,Radius)||
            !Walls&&!Sky&&NearTown(leader.Center.ToTileCoordinates())){
            Cancel("Gate");return;
        }
        for(int i=0;i<Main.maxPlayers;i++){
            if(!joined[i])continue;
            var p=Main.player[i];
            if(!p.active||p.dead||p.ghost||!Nearby(p)||!Safe(p.position,p.width,p.height)){
                if(i==Leader){Cancel("Step");return;}
                joined[i]=false;continue;
            }
            if(!Sky)continue;
            var dest=Centre.ToVector2()*16-p.Size/2;
            if(!Safe(dest,p.width,p.height)){Cancel("Site");return;}
        }
        // Bots cannot click the invitation. Enrol only confirmed followers
        // after checking their leaders, before scaling life or teleporting anyone.
        var companions=EnrolFollowers();
        // Do not move the leader until *all* distances have been checked
        // against the same pre-warp location.
        if(Sky)foreach(var p in Main.ActivePlayers)if(Member(p.whoAmI)){
            origin[p.whoAmI]=p.position;
            Warp(p,Centre.ToVector2()*16-p.Size/2);
        }
        bool portable=keeper==TrialSeal.Portable;
        if(!TrialFight.Start(portable?null:Main.npc[keeper],leader,Stage)){
            Cancel("Fail");return;
        }
        if(portable)TrialSeal.Spend(leader,Stage);
        if(Bounded)foreach(Player p in Main.ActivePlayers)Ground(p);
        if(Stage==7&&TrialAvatar.Mode()>0)
            foreach(var member in Main.ActivePlayers)if(Member(member.whoAmI))
                SoulWire.Voice("Locked",member,SoulWire.TierText(Refinement));
        SoulWire.Voice("Challenge"+Stage);
        if(companions!=null)foreach(var notice in companions)
            SoulWire.Voice(notice.key,leader,notice.name);
    }
    internal static int Phase(int previous,int life,int max,bool rite)=>
        Math.Min(previous,rite||life*4L<=max?56:life*2L<=max?70:Initial);
    internal static void Tick(){
        if(!Running)return;
        if(!SoulWorld.Host){
            if(Timer>1&&!Lobby)Timer--;
            return;
        }
        var finale=(uint)Boss<Main.maxNPCs?Main.npc[Boss].ModNPC as ZenithGod:null;
        if(finale is {Rush:true}&&(!RushFinale.Last||!finale.NPC.active&&!Closing)){
            finale.AbortRush();return;
        }
        if(Closing){
            // A faster native countdown or cancellation can precede the
            // end of the farewell. Never cage the start of the next battle.
            if(rushField&&Stage==7&&RushFinale.ReleaseAuric){Finish();return;}
            if(--closing==0){
                if(finale is {Rush:true,Curtain:true})finale.ReleaseRush();
                Finish();
            }
            return;
        }
        tick++;
        if(Timer>0){
            var leader=Main.player[Leader];
            // During manual preparation a portable seal may be picked up,
            // sorted or moved between slots. Verify it on Start and at spawn.
            if(RushFinale.Active||!leader.active||leader.dead||leader.ghost||
                ((!Lobby||keeper!=TrialSeal.Portable)&&!TrialSeal.Source(leader,keeper,Stage))){
                Finish();return;
            }
            if(Lobby)return;
            if(--Timer==0)Begin(leader);
            else if(Timer%60==0)Sync();
            return;
        }
        if((uint)Boss>=Main.maxNPCs||!Main.npc[Boss].active||(Stage==8?Main.npc[Boss].ModNPC is not ZenithGod:Main.npc[Boss].ModNPC is not TrialAvatar)){Finish();return;}
        if(Stage==7&&Main.npc[Boss].ModNPC is TrialAvatar { AuricEntry:true } auric&&!RushFinale.Auric){
            auric.AbortAuric();return;
        }
        bool change=false;
        for(int i=0;i<Main.maxPlayers;i++)if(joined[i]&&
            (!Main.player[i].active||Main.player[i].dead||Main.player[i].ghost)){
            Player p=Main.player[i];
            if(Stage==8)((ZenithGod)Main.npc[Boss].ModNPC).NoteFall(p);
            if(p.active&&p.dead&&!p.ghost)returning[i]=new(p,p.name,TrialParty.IsBot(i));
            else{origin[i]=default;returning[i]=default;}
            ForgetCombat(i);joined[i]=false;change=true;
        }
        // A team wipe is final, even if a previous casualty respawns this tick.
        if(Count>0)change|=Rejoin(Main.npc[Boss]);
        if(!Walls||Stage==8){
            if(change||tick%120==0)Sync();
            return;
        }
        var boss=(TrialAvatar)Main.npc[Boss].ModNPC;
        var npc=boss.NPC;
        int next=Phase(Goal,npc.life,npc.lifeMax,boss.InRite);
        if(next<Goal){
            Goal=next;change=true;
            foreach(var p in Main.ActivePlayers)if(Member(p.whoAmI))
                SoulWire.Voice(Goal==70?"WallNear":"LastCircle",p);
        }
        if(Radius>Goal&&tick%6==0){Radius--;change=true;}
        if(change||tick%120==0)Sync();
    }
    internal static void ConfineBoss(NPC n){
        if(!Bounded||Boss!=n.whoAmI)return;
        var b=Bounds;
        // Pull the focus off the rail during gathering. A prism needs enough
        // room for both hands, both muzzles and the ends of the near beam.
        float pad=n.ModNPC is TrialAvatar a&&a.InRite?Math.Min(1,a.RiteFrame/48f)*148:0;
        float x=Math.Max(n.width/2+16,pad),y=Math.Max(n.height/2+16,pad);
        Vector2 pos=Clamp(n.Center,b,x,y);
        n.Center=pos;n.velocity=Clamp(pos+n.velocity,b,x,y)-pos;
    }
    internal static bool Wall(int x,int y){
        if(!Bounded)return false;
        int dx=Math.Abs(2*(x-Centre.X)+1),dy=Math.Abs(2*(y-Centre.Y)+1);
        int w=2*Radius+1,h=2*Height(Radius)+1;
        return (dx==w&&dy<=h)||(dy==h&&dx<=w);
    }
    // Stop velocity before vanilla tile collision. Preserve unblocked axes,
    // fall state, and reserve relocation for teleports and a closing wall.
    internal static bool Confined(Player p)=>Bounded&&Member(p.whoAmI)&&p.active&&!p.dead&&!p.ghost;
    internal static bool NoMount(Player p)=>Confined(p)&&!Mounts;
    // Only the server and the owning peer change mount state. Quick Mount
    // and items are intercepted separately. Also catch mounts granted by buffs.
    internal static void Ground(Player p){
        if(!NoMount(p)||(!SoulWorld.Host&&p.whoAmI!=Main.myPlayer))return;
        p.controlMount=false;
        if(p.mount.Active){
            p.mount.Dismount(p);
            p.fallStart=p.fallStart2=(int)(p.position.Y/16);
        }
    }
    internal static void Move(Player p){
        Ground(p);
        if(!Bounded||!Member(p.whoAmI)||p.dead||p.ghost||!Bounds.Contains(p.Hitbox))return;
        Vector2 target=p.position+p.velocity;
        var limited=Clamp(target+p.Size*.5f,Bounds,p.width*.5f,p.height*.5f)-p.Size*.5f;
        if(target.Y!=limited.Y&&p.velocity.Y*p.gravDir>0)p.fallStart=p.fallStart2=(int)(p.position.Y/16);
        if(limited.X!=target.X)p.velocity.X=limited.X-p.position.X;
        if(limited.Y!=target.Y)p.velocity.Y=limited.Y-p.position.Y;
    }
    internal static bool Fits(Vector2 pos,Player p)=>pos.X>=Bounds.Left&&pos.X+p.width<=Bounds.Right&&
        pos.Y>=Bounds.Top&&pos.Y+p.height<=Bounds.Bottom;
    private static bool Relocate(Player p,Vector2 want,out Vector2 at){
        bool Ok(Vector2 pos)=>Fits(pos,p)&&Safe(pos,p.width,p.height);
        at=want;
        if(Ok(at))return true;
        Vector2 last=lastSafe[p.whoAmI];
        if(last!=default&&Ok(last)){at=last;return true;}
        var mid=Centre.ToVector2()*16-p.Size/2;
        if(Ok(mid)){at=mid;return true;}
        // A shrink can push a climber against solid terrain. Pull inward
        // first. Only a blocked column needs a broader search.
        for(int i=1;i<=40;i++){
            at=Vector2.Lerp(want,mid,i/40f);
            if(Ok(at))return true;
        }
        for(int y=0;y<Height(Radius)-2;y+=2)for(int x=0;x<Radius-2;x+=2)
            for(int m=0;m<4;m++){
                at=mid+new Vector2((m&1)==0?x:-x,m<2?y:-y)*16;
                if(Ok(at))return true;
            }
        return false;
    }
    internal static void Hold(Player p){
        int id=p.whoAmI;
        if(!Bounded||!Member(id)||p.dead||p.ghost||(!SoulWorld.Host&&id!=Main.myPlayer))return;
        Ground(p);
        if(Fits(p.position,p)){
            if(Safe(p.position,p.width,p.height))lastSafe[id]=p.position;
            if(reEntry[id]>0)reEntry[id]--;
            return;
        }
        var edge=Clamp(p.Center,Bounds,p.width*.5f,p.height*.5f)-p.Size*.5f;
        bool escape=Vector2.DistanceSquared(p.position,edge)>48*48;
        if(!Relocate(p,escape?lastSafe[id]:edge,out var safe)){
            // A completely filled arena must never trap a player in blocks.
            if(SoulWorld.Host){
                // If terrain has completely sealed the arena, let the player
                // out rather than repeatedly searching or forcing a solid tile.
                if(origin[id]!=default)ReturnHome(p,origin[id]);
                Drop(id);
            }
            return;
        }
        if(escape||Vector2.DistanceSquared(edge,safe)>32*32){ 
            if(SoulWorld.Host){
                Warp(p,safe);
                if(escape&&reEntry[id]==0){
                    SoulWire.Voice("WallHeld",p);reEntry[id]=120;
                }
            }else{p.position=safe;p.velocity=Vector2.Zero;}
        }else{
            if(safe.X!=p.position.X)p.velocity.X=0;
            if(safe.Y!=p.position.Y){p.velocity.Y=0;p.fallStart=p.fallStart2=(int)(safe.Y/16);}
            p.position=safe;
        }
        lastSafe[id]=p.position;
    }
}

public sealed class DuelMember:ModPlayer {
    // Common item, projectile, minion and ApplyDamageToNPC callback. Remote
    // clients' strikes use the host receipt in HitEffect instead.
    public override void OnHitNPC(NPC target,NPC.HitInfo hit,int damageDone){
        if(!SoulWorld.Host||damageDone<=0||hit.InstantKill)return;
        switch(target.ModNPC){
            case TrialAvatar a:a.Credit(Player,damageDone);break;
            case ZenithGod g:g.Credit(Player,damageDone);break;
        }
    }
    internal static bool Watching(Player p){
        if(!DuelField.Member(p.whoAmI)||!p.active||p.dead||p.ghost)return false;
        if(DuelField.Closing)return true;
        if(!DuelField.Fighting||(uint)DuelField.Boss>=Main.maxNPCs)return false;
        return Main.npc[DuelField.Boss].ModNPC switch {
            ZenithGod god=>god.Move==GodMove.Arrival,
            TrialAvatar a=>a.Clock<78,
            _=>false
        };
    }
    internal const int RecoilTicks=30;
    private Vector2 push;
    private int drift;
    private bool holdX;
    private float anchor;
    // Limit the focus shift before blending to avoid a camera jump on release.
    internal static float FrameX(float focus,float actor,float pad){
        float half=Main.screenWidth*.5f/Math.Max(1,Main.GameViewMatrix.Zoom.X);
        float slack=Math.Min(120,Math.Max(0,half-pad));
        return Math.Clamp(focus,actor-slack,actor+slack);
    }
    internal void Pulse(Vector2 force){
        if(!ZenithArrival.Battle||!ZenithArrival.ValidBurst(force,true))return;
        push=force;drift=RecoilTicks;
        // Retire the old hold immediately, even if a packet arrives between
        // the pre- and post-movement hooks. Rebind only at the new position.
        holdX=false;
    }
    private void Pause(){
        if(!Watching(Player)){drift=0;holdX=false;return;}
        if(!SoulWorld.Host&&Player.whoAmI!=Main.myPlayer)return;
        if(Player.mount.Active)Player.mount.Dismount(Player);
        if(Player.grapCount>0)Player.RemoveAllGrapplingHooks();
        if(!ZenithArrival.Battle)drift=0;
        if(drift>0){
            holdX=false;
            // Vanilla integrates this velocity once. The lift and the horizontal
            // anchor may resume only after the complete outward stroke.
            float strength=drift--/(float)RecoilTicks;
            var step=push*strength;
            Player.velocity=Collision.TileCollision(Player.position,step,Player.width,Player.height,false,false,(int)Player.gravDir);
            DuelField.Move(Player);
            // Stop the blocked component. Preserve sliding along a wall.
            if(Math.Abs(Player.velocity.X-step.X)>.01f)push.X=0;
            if(Math.Abs(Player.velocity.Y-step.Y)>.01f)push.Y=0;
        }else{
            if(!holdX){holdX=true;anchor=Player.position.X;}
            Player.velocity=Vector2.Zero;
        }
        Player.fallStart=Player.fallStart2=(int)(Player.position.Y/16);
        Player.wingTime=Player.wingTimeMax;
    }
    public override bool CanHitNPC(NPC target)=>DuelField.MayAttack(Player,target);
    public override bool ImmuneTo(Terraria.DataStructures.PlayerDeathReason source,int cooldownCounter,bool dodgeable)=>Watching(Player);
    public override void ModifyScreenPosition(){
        if(Player.whoAmI!=Main.myPlayer||Main.gameMenu||Main.mapFullscreen||!DuelField.LocalEntrant||
           DuelField.Stage==8||!DuelField.Fighting||(uint)DuelField.Boss>=Main.maxNPCs||
           Main.npc[DuelField.Boss].ModNPC is not TrialAvatar a||a.Clock>=78)return;
        var target=(Player.Center+a.NPC.Center)*.5f-new Vector2(Main.screenWidth,Main.screenHeight)*.5f;
        target.X=FrameX(target.X+Main.screenWidth*.5f,a.NPC.Center.X,186)-Main.screenWidth*.5f;
        float t=MathHelper.SmoothStep(0,1,Math.Clamp(Math.Min(a.Clock,78-a.Clock)/16f,0,1));
        Main.screenPosition=Vector2.Lerp(Main.screenPosition,target,t).Floor();
    }
    private bool MountBlocked=>DuelField.NoMount(Player)||
        DuelField.Fighting&&DuelField.Stage==8&&DuelField.Member(Player.whoAmI)&&Player.GetModPlayer<GodMotion>().FlightTicks>0;
    public override void SetControls(){
        if(MountBlocked)Player.controlMount=false;
        if(!Watching(Player))return;
        Player.controlUp=Player.controlDown=Player.controlLeft=Player.controlRight=Player.controlJump=false;
        Player.controlUseItem=Player.controlUseTile=Player.controlHook=Player.controlMount=false;
    }
    public override void PreUpdateMovement(){Pause();RiteBoundary.Guide(Player);DuelField.Move(Player);}
    public override void PostUpdate(){
        if(!holdX)return;
        if(!Watching(Player)){holdX=false;return;}
        var pos=new Vector2(anchor,Player.position.Y);
        if((!DuelField.Bounded||DuelField.Fits(pos,Player))&&!Collision.SolidCollision(pos,Player.width,Player.height)){
            Player.position.X=anchor;Player.velocity.X=0;
        }else anchor=Player.position.X;
    }
    public override void UpdateDead(){holdX=false;drift=0;}
    public override void OnEnterWorld(){holdX=false;drift=0;}
    public override void PlayerDisconnect()=>DuelField.Drop(Player.whoAmI);
    public override bool CanUseItem(Item item){
        if(Watching(Player))return false;
        if(item.type is ItemID.RodofDiscord or ItemID.RodOfHarmony&&
           Player.whoAmI==Main.myPlayer&&DuelField.Member(Player.whoAmI)&&
            RiteBoundary.Forbidden(Player.Center,Main.MouseWorld))return false;
        if(item.mountType>=0&&MountBlocked)return false;
        if(!DuelField.Confined(Player))return true;
        if(Player.whoAmI!=Main.myPlayer)return true;
        if(item.type is ItemID.RodofDiscord or ItemID.RodOfHarmony)
            return DuelField.Fits(Main.MouseWorld-Player.Size*.5f,Player);
        return true;
    }
}

public sealed class DuelBarrier:GlobalProjectile {
    public override bool? GrappleCanLatchOnTo(Projectile q,Player owner,int x,int y)=>
        DuelField.Bounded&&DuelField.Member(owner.whoAmI)&&DuelField.Wall(x,y)?true:null;
    internal static bool Crosses(Vector2 a,Vector2 b,Rectangle rect){
        bool within=rect.Contains(a.ToPoint());
        if(within)return !rect.Contains(b.ToPoint());
        if(rect.Contains(b.ToPoint()))return true;
        if(Math.Max(a.X,b.X)<rect.Left||Math.Min(a.X,b.X)>=rect.Right||
           Math.Max(a.Y,b.Y)<rect.Top||Math.Min(a.Y,b.Y)>=rect.Bottom)return false;
        return Collision.CheckAABBvLineCollision(rect.TopLeft(),rect.Size(),a,b);
    }
    public override void PostAI(Projectile q){
        if(!DuelField.Bounded||!q.active||q.aiStyle==ProjAIStyleID.Hook||q.minion||q.sentry||q.bobber||
            q.trap||q.damage<=0||Main.projPet[q.type]||ProjectileID.Sets.LightPet[q.type])return;
        if(q.ModProjectile is GodStrike)return; // Handles clipped shapes, including stationary rays.
        bool trial=q.ModProjectile is TrialBlade;
        bool contestant=q.friendly&&DuelField.Member(q.owner);
        if(!trial&&!contestant&&!q.hostile)return;
        if(contestant&&Main.player[q.owner].heldProj==q.whoAmI)return;
        if(q.ModProjectile is TrialBlade blade&&DuelField.Inside(q.Center)&&
            (!blade.ShouldUpdatePosition()||TrialShot.Kind(q)==TrialShot.Spell))return;
        Vector2 pos=q.Center;
        if(!((contestant||trial)&&!DuelField.Inside(pos))&&!Crosses(pos,pos+q.velocity,DuelField.Bounds))return;
        // The two lock-on blades finish at the inside face of a closed wall.
        if(q.ModProjectile is TrialBlade seed&&seed.LandOnWall())return;
        // No Kill() explosion, terrain modification or child projectiles.
        q.active=false;
        if(Main.netMode==NetmodeID.Server||Main.netMode==NetmodeID.MultiplayerClient&&q.owner==Main.myPlayer)
            NetMessage.SendData(MessageID.KillProjectile,-1,-1,null,q.identity,q.owner);
    }
}

public sealed class DuelWorld:ModSystem {
    public override void ClearWorld(){DuelField.Reset();DuelHud.Reset();}
    public override void Unload(){DuelField.Reset();DuelHud.Reset();}
    private Rectangle previousBounds;
    // Last pass covers teleports from projectiles and accessory hooks.
    public override void PostUpdateEverything()=>RiteBoundary.Check();
    public override void PostUpdatePlayers(){
        previousBounds=DuelField.Bounded?DuelField.Bounds:Rectangle.Empty;
        DuelField.Tick();
        if(DuelField.Bounded)foreach(var p in Main.ActivePlayers)DuelField.Hold(p);
        // Correct grapples and late teleports after movement, even with outer walls off.
        RiteBoundary.Check();
    }
    // Track only loose items that were on the inside. Never pull a nearby
    // player's dropped item into the arena or fling it out as the walls close.
    private readonly bool[] tracked=new bool[Main.maxItems];
    private readonly int[] types=new int[Main.maxItems];
    private readonly Vector2[] oldCentre=new Vector2[Main.maxItems];
    public override void PreUpdateItems(){
        if(!DuelField.Bounded||!SoulWorld.Host)return;
        Array.Clear(tracked);
        for(int i=0;i<Main.maxItems;i++){
            var item=Main.item[i];
            if(!item.active||item.IsAir||(!DuelField.Inside(item.Center)&&!previousBounds.Contains(item.Center.ToPoint())))continue;
            tracked[i]=true;types[i]=item.type;oldCentre[i]=item.Center;
        }
    }
    public override void PostUpdateItems(){
        if(!DuelField.Bounded||!SoulWorld.Host)return;
        for(int i=0;i<Main.maxItems;i++){
            if(!tracked[i])continue;
            var item=Main.item[i];
            if(!item.active||item.IsAir||types[i]!=item.type)continue;
            Vector2 next=DuelField.Clamp(item.Center,DuelField.Bounds,item.width*.5f,item.height*.5f);
            if(next==item.Center)continue;
            if(item.Center.X!=next.X)item.velocity.X=0;
            if(item.Center.Y!=next.Y)item.velocity.Y=0;
            item.Center=next;
            if(Main.netMode==NetmodeID.Server&&(oldCentre[i]!=next||Main.GameUpdateCount%60==0))
                NetMessage.SendData(MessageID.SyncItem,-1,-1,null,i);
        }
    }
}

