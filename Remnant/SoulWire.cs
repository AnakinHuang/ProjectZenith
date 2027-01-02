using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.Localization;
using Terraria.Chat;
using static ProjectZenith.Common.Chapters;

namespace ProjectZenith.Common;

internal enum SoulAction:byte { Talk, Offer, Challenge, Claim, Purchase, Ascend, Snapshot, Refresh, Arrival, Dispel, FieldState, Enlist, Herald, Retreat, ArrivalBurst, Outcome, GodHit, FoundArmour, Payment, RecoilClear }

internal static class SoulWire {
    private static readonly ulong[] Sent=new ulong[256];
    private static long nextReceipt,lastReceipt;
    internal static void Reset(){Array.Clear(Sent);nextReceipt=lastReceipt=0;}
    // One ordered receipt for a whole purchase, including change. A vanilla
    // owner can move/sort stacks while the server is accepting the purchase.
    internal readonly record struct PaidSlot(int Slot,int Type,int Count);
    internal static void Payment(Player p,int slot,int wasType,int wasCount){
        if(Main.netMode==NetmodeID.Server)Payments(p,[new(slot,wasType,wasCount)]);
    }
    internal static void Payments(Player p,List<PaidSlot> changes){
        if(Main.netMode!=NetmodeID.Server||changes.Count==0)return;
        foreach(var c in changes)
            NetMessage.SendData(MessageID.SyncEquipment,-1,-1,null,p.whoAmI,c.Slot,p.inventory[c.Slot].prefix);
        var w=Packet(SoulAction.Payment);
        WriteReceipt(w,++nextReceipt,p,changes);w.Send(p.whoAmI);
    }
    private static bool Coin(int t)=>t>=ItemID.CopperCoin&&t<=ItemID.PlatinumCoin;
    private static int Total(Player p,int type){
        int n=0;
        for(int i=0;i<58;i++)if(p.inventory[i].type==type&&!p.inventory[i].IsAir)n+=p.inventory[i].stack;
        return n;
    }
    internal static void WriteReceipt(BinaryWriter w,long id,Player p,List<PaidSlot> changes){
        w.Write(id);w.Write((byte)changes.Count);
        foreach(var c in changes){
            var it=p.inventory[c.Slot];
            w.Write((byte)c.Slot);w.Write(c.Type);w.Write(c.Count);
            w.Write(it.IsAir?0:it.type);w.Write(it.IsAir?0:it.stack);
            w.Write(c.Type==0?0:Total(p,c.Type));
        }
    }
    internal static void ReceivePayment(BinaryReader r,Player p){
        long id=r.ReadInt64();int n=r.ReadByte();
        if(id<=lastReceipt||n<1||n>58)return;
        lastReceipt=id;
        var debits=new Dictionary<int,(int left,int cost)>();
        var coins=new List<(int slot,int was,int count,int kind,int next)>();
        for(int i=0;i<n;i++){
            int slot=r.ReadByte(),was=r.ReadInt32(),count=r.ReadInt32(),kind=r.ReadInt32(),next=r.ReadInt32(),left=r.ReadInt32();
            if(slot>=58||(uint)was>=ItemLoader.ItemCount||(uint)kind>=ItemLoader.ItemCount||count<0||next<0||left<0)return;
            if(was==0||Coin(was)){
                if(kind!=0&&!Coin(kind))return;
                coins.Add((slot,was,count,kind,next));continue;
            }
            if((kind!=0&&kind!=was)||next>=count)return;
            debits.TryGetValue(was,out var d);debits[was]=(left,d.cost+count-next);
        }
        // Already reflected on an SSC client? Never deduct it a second time.
        // Split and merged gel stacks are reconciled by type, not by position.
        foreach(var (type,d) in debits){
            int total=Total(p,type);
            bool cursor=p.whoAmI==Main.myPlayer&&Main.mouseItem is {IsAir:false} mouse&&mouse.type==type;
            if(cursor)total+=Main.mouseItem.stack;
            if(total!=d.left+d.cost)continue;
            int remaining=d.cost;
            for(int i=0;i<(cursor?59:58)&&remaining>0;i++){
                var it=i==58?Main.mouseItem:p.inventory[i];
                if(it.type!=type||it.IsAir)continue;
                int take=Math.Min(remaining,it.stack);it.stack-=take;remaining-=take;
                if(it.stack==0)it.TurnToAir();
            }
        }
        if(coins.Count==0||Main.ServerSideCharacter)return;
        // Pay() includes every nonempty coin slot. Match the complete pre-image
        // before changing any of it. Never put change over a newly moved item.
        int current=0,prior=0;
        for(int i=0;i<54;i++)if(Coin(p.inventory[i].type)&&!p.inventory[i].IsAir)current++;
        foreach(var c in coins)if(c.was!=0)prior++;
        if(current!=prior)return;
        var used=new bool[54];int[] positions=new int[coins.Count];
        for(int i=0;i<coins.Count;i++){
            var c=coins[i];
            bool Match(int k){
                if(k>=54||used[k])return false;
                var it=p.inventory[k];
                return c.was==0?it.IsAir:it.type==c.was&&it.stack==c.count;
            }
            int dest=c.slot;
            if(!Match(dest)){
                dest=0;while(dest<54&&!Match(dest))dest++;
                if(dest>=54)return;
            }
            used[dest]=true;positions[i]=dest;
        }
        for(int i=0;i<coins.Count;i++){
            var c=coins[i];
            p.inventory[positions[i]]=c.kind==0?new Item():new Item(c.kind,c.next);
        }
    }
    // Resolve dialogue on each receiver. A dedicated server can host readers
    // using different languages. Only server-controlled keys are sent.
    internal static void Voice(string key,Player to=null,object arg=null){
        var color=to==null?new Color(134,238,223):new Color(255,221,146);
        string path=RemnantStory.Root+key;
        if(Main.netMode==NetmodeID.Server){
            var text=arg==null?NetworkText.FromKey(path):NetworkText.FromKey(path,arg);
            if(to==null)ChatHelper.BroadcastChatMessage(text,color);
            // A tracked bot or a client leaving the fight can have a player
            // seat without a chat socket. Never interrupt a wall correction.
            else if((uint)to.whoAmI<Main.maxPlayers&&Netplay.Clients[to.whoAmI] is {IsActive:true,Socket:not null})
                ChatHelper.SendChatMessageToClient(text,color,to.whoAmI);
        }else if(to==null||to.whoAmI==Main.myPlayer){
            Main.NewText(arg==null?Language.GetTextValue(path):Language.GetTextValue(path,arg),color);
        }
    }
    internal static object TierText(int rank)=>Main.netMode==NetmodeID.Server?
        NetworkText.FromKey(RemnantStory.Root+"Level"+rank):TrialScale.Name(rank);
    internal static void Tell(Player p,string message){
        var c=new Color(255,221,146);
        if(Main.netMode==NetmodeID.Server)ChatHelper.SendChatMessageToClient(NetworkText.FromLiteral(message),c,p.whoAmI);
        else if(p.whoAmI==Main.myPlayer)Main.NewText(message,c);
    }
    internal static ModPacket Packet(SoulAction action){
        var w=ModContent.GetInstance<ZenithMod>().GetPacket();
        w.Write((byte)19);w.Write((byte)action);return w;
    }
    internal static void Welcome(Player p,Journal j){
        if(j.Arrived||!p.active||p.dead)return;
        j.Arrived=true;
        if(Main.netMode==NetmodeID.Server)Packet(SoulAction.Arrival).Send(p.whoAmI);
        else if(p.whoAmI==Main.myPlayer)ShowWelcome();
    }
    private static void ShowWelcome(){
        SoulWorld.WelcomeTicks=360;
        Voice("MovedIn");
    }
    internal static void Sync(Player p){
        if(Main.netMode!=NetmodeID.Server||!p.active)return;
        var w=Packet(SoulAction.Snapshot);SoulWorld.Write(w);SoulWorld.For(p).Write(w);w.Send(p.whoAmI);
    }
    internal static void Broadcast(){
        if(Main.netMode==NetmodeID.Server)foreach(Player p in Main.ActivePlayers)Sync(p);
    }
    internal static void Dispel(System.Collections.Generic.List<Projectile> shots,ZenithGod recoil=null){
        var w=Packet(recoil==null?SoulAction.Dispel:SoulAction.RecoilClear);
        if(recoil!=null)w.Write(recoil.Battle);
        w.Write((ushort)shots.Count);
        foreach(var p in shots){w.Write((byte)p.owner);w.Write(p.identity);w.Write(p.type);}
        w.Send();
    }
    private static void RemoveShots(BinaryReader r,bool hostile=false){
        int n=r.ReadUInt16();if(n> Main.maxProjectiles)return;
        var keys=new System.Collections.Generic.HashSet<(int owner,int identity,int type)>();
        for(int i=0;i<n;i++)keys.Add((r.ReadByte(),r.ReadInt32(),r.ReadInt32()));
        foreach(var q in Main.ActiveProjectiles)
            if(keys.Contains((q.owner,q.identity,q.type))&&
               (hostile?ZenithGod.HostileVolley(q):TrialAvatar.Transient(q)))q.active=false;
    }
    internal static void Read(BinaryReader r,int sender){
        var a=(SoulAction)r.ReadByte();
        if(Main.netMode==NetmodeID.MultiplayerClient){
            if(sender<Main.maxPlayers)return;
            if(a==SoulAction.Payment){ReceivePayment(r,Main.LocalPlayer);return;}
            if(a==SoulAction.Outcome){ZenithGod.ReceiveOutcome(r);return;}
            if(a==SoulAction.FieldState){DuelField.Read(r);return;}
            if(a==SoulAction.Dispel){RemoveShots(r);return;}
            if(a==SoulAction.RecoilClear){
                uint battle=r.ReadUInt32();
                if(ZenithGod.Active is {Live:true} boss&&boss.Battle==battle)RemoveShots(r,true);
                return;
            }
            if(a==SoulAction.Arrival){ShowWelcome();return;}
            if(a==SoulAction.Herald){TrialHerald.Read(r);return;}
            if(a==SoulAction.ArrivalBurst){ZenithArrival.ReceiveBurst(r);return;}
            if(a==SoulAction.Retreat){TrialRetreat.Read(r);return;}
            if(a!=SoulAction.Snapshot)return;
            bool hadMet=SoulWorld.Met;
            SoulWorld.Read(r);SoulWorld.For(Main.LocalPlayer).Read(r);
            if(!hadMet&&SoulWorld.Met){SoulWorld.FirstLight=68;TrialHerald.Meeting();}
            return;
        }
        if(a==SoulAction.FoundArmour&&Main.netMode==NetmodeID.Server&&(uint)sender<Main.maxPlayers){
            TrialScale.Learn(Main.player[sender],r.ReadUInt16());return;
        }
        if(a==SoulAction.GodHit&&Main.netMode==NetmodeID.Server&&(uint)sender<Main.maxPlayers){
            ZenithGod.Confirm(Main.player[sender],r.ReadUInt32(),r.ReadInt32(),new Vector2(r.ReadSingle(),r.ReadSingle()));return;
        }
        if(Main.netMode!=NetmodeID.Server || (uint)sender>=Main.maxPlayers || a==SoulAction.Snapshot || (a>SoulAction.Refresh&&a!=SoulAction.Enlist))return;
        int index=r.ReadInt16(),key=r.ReadInt32(),value=r.ReadInt32();
        var player=Main.player[sender];
        if(!player.active || player.dead || (Sent[sender]!=0 && Main.GameUpdateCount>=Sent[sender] && Main.GameUpdateCount-Sent[sender]<4))return;
        Sent[sender]=Main.GameUpdateCount;
        Act(player,index,a,key,value);
    }
    internal static void Request(int i,SoulAction a,int key=0,int value=0){
        if(Main.netMode==NetmodeID.SinglePlayer){Act(Main.LocalPlayer,i,a,key,value);return;}
        var w=Packet(a);w.Write((short)i);w.Write(key);w.Write(value);w.Send();
    }
    internal static bool Available(Player p,int i)=>p.active&&!p.dead&&(uint)i<Main.maxNPCs&&Main.npc[i] is {active:true} npc &&
        npc.type==ModContent.NPCType<AscentKeeper>() && npc.ModNPC is AscentKeeper;
    internal static void Act(Player p,int index,SoulAction a,int key,int value){
        if(!SoulWorld.Host||!p.active||p.dead)return;
        if(a==SoulAction.Enlist){
            if(key!=DuelField.Stage)return;
            if(value==2)DuelField.ReadyUp(p,key);else if(value==0||value==1)DuelField.Respond(p,value==1);
            return;
        }
        if(index==TrialSeal.Portable){
            if(a!=SoulAction.Challenge||p.ghost||!TrialSeal.Has(p,key))return;
            if(key==TrialSeal.Sunrise){
                if(value==0)EmpressDay.Summon(p);
                return;
            }
        }else if(!Available(p,index))return;
        if(a!=SoulAction.Refresh&&a!=SoulAction.Talk&&(TrialFight.Active||SoulWorld.Awakening>0))return;
        var j=SoulWorld.For(p);SoulWorld.Record(p,j);
        switch(a){
            case SoulAction.Talk:
                if(SoulWorld.Met)j.Debut=true;
                break;
            case SoulAction.Offer:
                if(key<1||key>9)return;
                ulong mask=0;
                foreach(var e in All)if(e.Exists && Math.Min(e.Page,8)==key)mask|=e.Bit;
                if(key==9){
                    if(j.Complete)mask|=B(Sun)|B(Moon);
                }
                var added=mask&SoulWorld.Collected&~SoulWorld.Offered;
                if(added!=0){
                    SoulWorld.Offered|=added;
                    Voice("Offered",p,System.Numerics.BitOperations.PopCount(added));
                    Broadcast();return;
                }
                Voice("Talk",p);break;
            case SoulAction.Challenge:
                if(key==TrialSeal.Sunrise){
                    if(index!=TrialSeal.Portable&&value==0)EmpressDay.Summon(p,true);
                    return;
                }
                if(!DuelField.Eligible(key,p)||SoulWorld.Awakening>0){Voice("Check",p);break;}
                if(value is 0 or 1)DuelField.Arrange(p,index,key,value==1);
                break;
            case SoulAction.Claim:
                if(!RemnantTrade.Claim(p,j))Voice("Empty",p);
                else Voice("Paid",p);break;
            case SoulAction.Purchase:
                if(!RemnantTrade.Buy(p,j,key,value))Voice("Money",p);
                else Voice("Sale",p);
                break;
            case SoulAction.Ascend:
                if(!SoulWorld.End(j)){Tell(p,RemnantStory.FinalHint(j));break;}
                if(DuelField.Running||TrialFight.Busy()||SoulWorld.Awakening>0)return;
                ZenithArrival.Start(p,index);
                Voice("Challenge8");
                // Rehearsal never grants items or a victory.
                Broadcast();return;
        }
        Sync(p);
    }
}

