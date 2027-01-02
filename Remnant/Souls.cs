using System;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.DataStructures;
using Terraria.ModLoader.IO;
using static ProjectZenith.Common.Chapters;
namespace ProjectZenith.Common;

public sealed class UnionGel:ModItem {
    public override string Texture=>"ProjectZenith/Remnant/UnionGel";
    public override void SetDefaults(){
        Item.width=24;Item.height=24;Item.maxStack=Item.CommonMaxStack;Item.rare=ItemRarityID.Red;Item.value=Item.buyPrice(gold:25);
    }
}

public abstract class SoulDrop:ModItem {
    internal int Token=-1;
    public override void SetStaticDefaults(){ItemID.Sets.ItemNoGravity[Type]=true;ItemID.Sets.ItemIconPulse[Type]=true;}
    public override void SetDefaults(){
        Item.width=26;Item.height=28;Item.maxStack=1;Item.rare=ItemRarityID.Cyan;Item.value=0;
    }
    private int reveal;
    internal bool Tracked=>Token>=0 && (this is SoulLight?Token==Sun:this is SoulDark?Token==Moon:Token<All.Count);
    // Issued souls are banked by the host. Item browsers create a different
    // item with no issue token, which must still be possible to pick up.
    public override bool CanPickup(Player player)=>!Tracked || (SoulWorld.Loose&B(Token))==0;
    internal int DebugToken(Player player){
        if(!SoulWorld.DebugItems||Tracked||player==null||!player.active||player.dead)return -1;
        ulong used=SoulWorld.Collected|SoulWorld.Loose|SoulWorld.Offered;
        if(this is Psyche){
            foreach(var e in All)if(e.Required&&(SoulWorld.Killed&e.Bit)!=0&&(used&e.Bit)==0)return e.Id;
            return -1;
        }
        var j=SoulWorld.For(player);SoulWorld.Record(player,j);
        int id=this is SoulLight?Sun:Moon;
        return j.Complete&&(used&B(id))==0?id:-1;
    }
    public override bool CanRightClick()=>DebugToken(Main.LocalPlayer)>=0;
    public override void RightClick(Player player){
        int id=DebugToken(player);
        if(id<0)return;
        SoulWorld.Deposit(B(id));
        SoulWire.Tell(player,T("调试收存  ","Test deposit  ")+Chapters.Name(id));
    }
    public override void ModifyTooltips(System.Collections.Generic.List<TooltipLine> lines){
        if(Tracked)return;
        string hint=this is Psyche?T("无首领印记。单人调试时右键补收一枚已击败、未收录的必交首领神魄。","Unbound. In solo debug, right-click to bank a missing spirit of a defeated boss."):
            T("无掉落印记。单人调试时获得过天顶四件套和天顶剑，右键可收存尚缺的神魂。","Unbound. In solo debug, acquire the final set and the Zenith and right-click to bank a missing soul.");
        lines.Add(new TooltipLine(Mod,"UnboundSpirit",hint));
    }
    public override Color? GetAlpha(Color lightColor)=>Color.White;
    public override void NetSend(BinaryWriter writer)=>writer.Write((sbyte)Token);
    public override void NetReceive(BinaryReader reader)=>Token=reader.ReadSByte();
    public override void SaveData(TagCompound tag)=>tag["Psyche"]=Token;
    public override void LoadData(TagCompound tag)=>Token=tag.ContainsKey("Psyche")?tag.GetInt("Psyche"):-1;
    public override void PostUpdate(){
        if(!Main.dedServ)Lighting.AddLight(Item.Center,.19f,.48f,.50f);
        if(!Tracked)return;
        if(Token>=Sun && reveal<52){
            reveal++;
            Item.velocity=new Vector2(0,-.6f*(1-reveal/52f));
            if(!Main.dedServ && reveal%4==0)
                Dust.NewDustPerfect(Item.Center,Token==Sun?DustID.GemAmber:DustID.GemAmethyst,
                    new Vector2(.8f*(float)Math.Sin(reveal*.4),-.65f),120,default,1.05f).noGravity=true;
            return;
        }
        if(!SoulWorld.Host||(SoulWorld.Loose&B(Token))==0)return;
        var p=Main.player[Player.FindClosest(Item.position,Item.width,Item.height)];
        Item.velocity*=.9f;
        if(p==null||!p.active||p.dead||Vector2.DistanceSquared(Item.Center,p.Center)>560*560)return;
        Item.velocity=Vector2.Lerp(Item.velocity,(p.Center-Item.Center).SafeNormalize(Vector2.Zero)*12,.22f);
        if(Vector2.DistanceSquared(p.Center,Item.Center)>102*102)return;
        int i=Item.whoAmI;
        if((SoulWorld.Loose&B(Token))!=0){
            SoulWorld.Deposit(B(Token));SoulWire.Voice("Collected",p,Chapters.Name(Token));
        }
        Item.active=false;Item.type=0;Item.stack=0;
        if(Main.netMode==NetmodeID.Server)NetMessage.SendData(MessageID.SyncItem,-1,-1,null,i);
    }
    internal static void Spawn(NPC npc,int n,Player target=null){
        if(((SoulWorld.Collected|SoulWorld.Loose)&B(n))!=0)return;
        int type=n==Sun?ModContent.ItemType<SoulLight>():n==Moon?ModContent.ItemType<SoulDark>():ModContent.ItemType<Psyche>();
        var drop=new Item(type);((SoulDrop)drop.ModItem).Token=n;
        int i=Item.NewItem(npc.GetSource_Loot(),(target?.Hitbox??npc.Hitbox),drop,true);
        if(i<0||i>=Main.maxItems||Main.item[i].ModItem is not SoulDrop item){SoulWorld.Deposit(B(n));return;}
        item.Token=n;Main.item[i].Center=target?.Center??npc.Center;SoulWorld.Loose|=B(n);
        if(target!=null&&n>=Sun){
            Main.item[i].Center=target.Center-new Vector2(0,49);
            SoulWire.Voice("Awoke",target,Chapters.Name(n));
        }
        if(n<All.Count)Main.item[i].SetNameOverride(T("天顶神魄 · ","Zenith Psyche · ")+Chapters.Name(n));
        if(Main.netMode==NetmodeID.Server)NetMessage.SendData(MessageID.SyncItem,-1,-1,null,i);
    }
}
public sealed class Psyche:SoulDrop { public override string Texture=>"ProjectZenith/Remnant/Psyche"; }
public sealed class SoulLight:SoulDrop { public override string Texture=>"ProjectZenith/Remnant/SoulLight"; }
public sealed class SoulDark:SoulDrop { public override string Texture=>"ProjectZenith/Remnant/SoulDark"; }

public sealed class DefeatBook:GlobalNPC {
    private static readonly ulong[] last=new ulong[64];
    internal static void Reset()=>Array.Clear(last);
    internal static bool Finished(NPC n,Entry e){
        if(!e.Types.Contains(n.type))return false;
        if(e.Types.Length>1)foreach(NPC other in Main.ActiveNPCs)
            if(other.whoAmI!=n.whoAmI && other.life>0 && Array.IndexOf(e.Types,other.type)>=0)return false;
        return true;
    }
    public override void OnKill(NPC npc){
        RushFinale.RememberAuricParty(npc);
        if(!SoulWorld.Host || !ByType.TryGetValue(npc.type,out var e) || !Finished(npc,e))return;
        if(last[e.Id]!=0 && Main.GameUpdateCount>=last[e.Id] && Main.GameUpdateCount-last[e.Id]<2)return;
        last[e.Id]=Main.GameUpdateCount;
        Player near=null,eligible=null;
        float min=float.MaxValue;
        foreach(var p in Main.ActivePlayers){
            if(p.dead)continue;
            float d=p.Distance(npc.Center);
            if(d<min){near=p;min=d;}
            if(!npc.playerInteraction[p.whoAmI] && npc.lastInteraction!=p.whoAmI && Main.netMode!=NetmodeID.SinglePlayer)continue;
            var j=SoulWorld.For(p);SoulWorld.Record(p,j);
            if(j.Complete)eligible=p;
        }
        // Distant/underground multipart deaths deliver beside the player.
        int special=EmpressDay.Resolve(npc);
        if(npc.type==NPCID.HallowBoss&&npc.TryGetGlobalNPC<EmpressDay>(out var day)&&day.Radiant&&!SoulWorld.RadiantVictory){
            SoulWorld.RadiantVictory=true;
            SoulWire.Voice("Daybreak");
        }
        bool needRadiant=special==Sun&&eligible!=null&&EmpressDay.LightOpen;
        if(needRadiant)special=-1;
        if(SoulWorld.Roll(e.Id,eligible!=null&&special>=0?0:Main.rand.Next(100)))SoulDrop.Spawn(npc,e.Id,min>460?near:null);
        else if((SoulWorld.Miss&e.Bit)!=0)SoulWire.Voice("Missing",null,e.Name);
        if(special>=0){
            if(eligible!=null){
                if(((SoulWorld.Collected|SoulWorld.Loose)&B(special))!=0)
                    SoulWire.Voice("Already",eligible,Chapters.Name(special));
                else SoulDrop.Spawn(npc,special,eligible);
            }else if(near!=null)SoulWire.Voice("NotReady",near);
        }else if(needRadiant){
            SoulWire.Voice("Lace",eligible);
        }else if(npc.type==NPCID.HallowBoss&&near!=null&&!Main.dayTime&&EmpressDay.DarkOpen){
            SoulWire.Voice("NightHint",near);
        }else if(npc.type==NPCID.HallowBoss&&near!=null&&(SoulWorld.Collected&B(Sun))==0){
            SoulWire.Voice("Sun",near);
        }
        SoulWire.Broadcast();
    }
}
