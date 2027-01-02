using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using static ProjectZenith.Common.Chapters;

namespace ProjectZenith.Common;

// One server clock for the in-world prologue. No NPC type swap, loot roll,
// world time change or virtual boss kill. The private rehearsal has its own clock.
public sealed partial class ZenithArrival : ModSystem {
    internal const int Duration=672, Burst=496, Ready=600;
    internal static int Age=>Duration-Remaining;
    private static int Remaining=>demo>0?demo:SoulWorld.Awakening;
    internal static bool Warming=>Remaining>0&&Visible();
    private static int demo,leader=-1,keeper=-1,side=1;
    private static Vector2 origin;
    private static string owner;
    private static bool sent,received,named;
    private static uint serial;
    internal static void Reset(){
        demo=0;leader=keeper=-1;side=1;origin=default;owner=null;
        serial=0;sent=received=named=false;
    }
    internal static void Start(Player p,int index){
        demo=0;SoulWorld.Awakening=Duration;
        Place(p,index);
    }
    internal static void StartBattle(Player p,Vector2 foot){
        Start(p,-1);origin=foot;side=p.Center.X>=foot.X?1:-1;
    }
    internal static bool Battle=>DuelField.Fighting&&DuelField.Stage==8;
    private static void Place(Player p,int index){
        leader=p.whoAmI;owner=p.name;keeper=index;
        serial++;sent=received=named=false;
        // Remote desk access can address a town NPC far outside the view.
        // Show an echo there without moving the original town resident.
        var anchor=index>=0?Main.npc[index].Bottom:p.Bottom+new Vector2(144*p.direction,0);
        if(Math.Abs(anchor.X-p.Bottom.X)>348||Math.Abs(anchor.Y-p.Bottom.Y)>176){
            keeper=-1;anchor=p.Bottom+new Vector2(144*p.direction,0);
        }
        origin=anchor;
        side=p.Center.X>=origin.X?1:-1;
    }
    internal static string Rehearse(Player p,bool stop){
        if(Main.netMode!=NetmodeID.SinglePlayer)return T("开场预演仅在单人模式提供。","Rehearsal is single-player only.");
        if(stop){TrialHerald.StopPreview();demo=0;return T("已退出预演。","Rehearsal stopped.");}
        if(SoulWorld.Awakening>0||TrialFight.Busy()||DuelField.Running||p.dead||p.ghost)
            return T("请在战斗和觉醒演出结束后重试。","Wait until the current encounter or awakening ends.");
        Place(p,-1);demo=Duration;
        return T("天顶神 · 开场预演。输入 /pz opening stop 退出。","Zenith God opening. Use /pz opening stop to exit.");
    }
    // WorldData and the journal snapshot use this identical transient tail.
    internal static void Write(BinaryWriter w){
        w.Write(serial);w.Write((short)keeper);w.Write((byte)leader);w.Write((sbyte)side);
        w.Write(origin.X);w.Write(origin.Y);
    }
    internal static void Read(BinaryReader r){
        uint next=r.ReadUInt32();
        if(next!=serial){received=sent=named=false;}
        serial=next;keeper=r.ReadInt16();leader=r.ReadByte();side=r.ReadSByte()<0?-1:1;
        origin=new(r.ReadSingle(),r.ReadSingle());demo=0;
        if(!float.IsFinite(origin.X)||!float.IsFinite(origin.Y)||keeper< -1||keeper>=Main.maxNPCs
            ||leader>=Main.maxPlayers||SoulWorld.Awakening>Duration)SoulWorld.Awakening=0;
    }
    private static bool Visible(){
        if((Remaining<=0&&!Battle)||Main.dedServ||Main.gameMenu||Main.mapFullscreen)return false;
        var p=Main.LocalPlayer;
        if(Battle)return p.active&&DuelField.LocalEntrant;
        return p.active&&!p.dead&&!p.ghost&&Vector2.DistanceSquared(p.Center,origin)<1250f*1250f;
    }
    internal static bool Hides(NPC n)=>n.whoAmI==keeper&&Visible();
    internal static bool Wave(int age,Vector2 delta)=>age>=Burst&&age<=532&&
        delta.LengthSquared()<=MathF.Pow(MathF.Min(680,54+16.3f*(age-490)),2);
    internal static Vector2 Recoil(Vector2 offset,int dir,float gravity){
        float d=MathF.Min(1,offset.Length()/680f);
        float sign=Math.Abs(offset.X)>5?Math.Sign(offset.X):dir;
        return new Vector2(sign*(9f-3f*d),-gravity*(3.6f-1.4f*d));
    }
    // The town prologue keeps its short wave. The actual arena burst reaches
    // every living entrant, even at the far wall. Limit each axis on receipt.
    internal static Vector2 BattleRecoil(Vector2 delta,int fallback,float gravity){
        float falloff=Math.Min(1,delta.Length()/960f);
        int sign=Math.Abs(delta.X)>5?Math.Sign(delta.X):fallback<0?-1:1;
        return new Vector2(sign*(15-4*falloff),-gravity*(5.5f-2*falloff));
    }
    internal static bool ValidBurst(Vector2 v,bool arena)=>
        float.IsFinite(v.X)&&float.IsFinite(v.Y)&&
        (arena?Math.Abs(v.X)<=15&&Math.Abs(v.Y)<=5.5f:v.LengthSquared()<=110);
    private static void Push(Player p,Vector2 v){
        // Both routes bypass knockback immunity without dealing damage.
        if(!p.active||p.dead||p.ghost)return;
        if(Battle){
            // Queue the impulse once. The player movement pass resolves tiles
            // and arena edges every tick, including the first one.
            if(DuelField.Member(p.whoAmI))p.GetModPlayer<DuelMember>().Pulse(v);
            return;
        }
        var safe=Collision.TileCollision(p.position,v,p.width,p.height,false,false,(int)p.gravDir);
        if(Math.Sign(safe.X)==Math.Sign(v.X)&&Math.Abs(p.velocity.X)>Math.Abs(safe.X)&&Math.Sign(p.velocity.X)==Math.Sign(v.X))
            safe.X=p.velocity.X;
        p.velocity=safe;
    }
    internal static void ReceiveBurst(BinaryReader r){
        uint id=r.ReadUInt32();Vector2 v=new(r.ReadSingle(),r.ReadSingle());
        if(id!=serial||received||DuelField.Closing||SoulWorld.Awakening<=0||
            (Battle?!DuelField.Member(Main.myPlayer):leader!=Main.myPlayer)||!ValidBurst(v,Battle))return;
        received=true;Push(Main.LocalPlayer,v);
    }
    // A snapshot can skip Ready. Avoid replay on a second field sync.
    internal static void ShowName(){
        if(named||Age<Ready||Age>=Duration)return;
        if(Battle?(!DuelField.LocalEntrant||!DuelField.Member(Main.myPlayer)):
            (DuelField.Running||leader!=Main.myPlayer))return;
        named=true;
        TrialHerald.Cue(TrialMoment.Opening,8,Remaining,demo>0);
    }
    internal static void Step(){
        if(demo>0){
            if(SoulWorld.Awakening>0||DuelField.Running||TrialFight.Busy()||Main.LocalPlayer.dead||Main.LocalPlayer.ghost){demo=0;return;}
            demo--;
        }else if(SoulWorld.Awakening>0)SoulWorld.Awakening--;
        else return;
        if(!Main.dedServ&&!Main.gameMenu)ShowName();
        if(!SoulWorld.Host||sent||Age<Burst||leader<0||leader>=Main.maxPlayers)return;
        if(Battle){
            sent=true;
            foreach(var pl in Main.ActivePlayers){
                if(pl.dead||pl.ghost||!DuelField.Member(pl.whoAmI))continue;
                Vector2 pulse=BattleRecoil(pl.Center-(origin-new Vector2(0,FootOffset)),side,pl.gravDir);
                Push(pl,pulse);
                if(Main.netMode==NetmodeID.Server){
                    var packet=SoulWire.Packet(SoulAction.ArrivalBurst);
                    packet.Write(serial);packet.Write(pulse.X);packet.Write(pulse.Y);packet.Send(pl.whoAmI);
                }
            }
            return;
        }
        // A prologue has a single initiator. Bystanders in town are spectators.
        Player p=Main.player[leader];
        if(!p.active||p.name!=owner||p.dead||p.ghost){sent=true;return;}
        var delta=p.Center-(origin-new Vector2(0,224));
        if(!Wave(Age,delta))return;
        sent=true;
        var v=Recoil(delta,side,p.gravDir);
        Push(p,v);
        if(Main.netMode==NetmodeID.Server){
            var w=SoulWire.Packet(SoulAction.ArrivalBurst);
            w.Write(serial);w.Write(v.X);w.Write(v.Y);w.Send(leader);
        }
    }
}

