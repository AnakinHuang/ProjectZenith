using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;
using static ProjectZenith.Common.Chapters;
using static System.MathF;

namespace ProjectZenith.Common;

internal enum TrialMoment : byte { Meeting, Arrival, Opening, Victory, Saddle, Defeat }

// A result can outlive the arena. Only the original scene moves the camera,
// draws the departing actor or holds the players. All title time is local.
public sealed class TrialHerald:ModSystem {
    internal const int FirstOpening=78, FirstExit=169;
    internal const int OpenTail=84, ResultTail=120;
    private static TrialMoment moment;
    private static int remaining,stage,face,side,hiddenTicks;
    private static Vector2 start;
    private static bool attached,preview;
    private static bool Result=>moment is TrialMoment.Victory or TrialMoment.Defeat;
    internal static int Lead(TrialMoment m,int rank)=>m==TrialMoment.Opening&&rank<8?48:72;
    internal static int Duration(TrialMoment m,int rank=1)=>m switch {
        TrialMoment.Saddle=>144, TrialMoment.Opening=>Lead(m,rank)+OpenTail,
        TrialMoment.Victory or TrialMoment.Defeat=>Lead(m,rank)+ResultTail,
        TrialMoment.Meeting=>180, _=>360
    };
    // Derive the quip from the already synchronized opening. It cannot
    // advance the simulation, replace victory, or replay on a roster sync.
    internal static int SaddleAge=>ZenithArrival.Battle&&DuelField.Mounts&&DuelField.LocalEntrant&&DuelField.Member(Main.myPlayer)&&
        SoulWorld.Awakening>0?ZenithArrival.Duration-SoulWorld.Awakening-42:-1;
    private static bool Saddle=>SaddleAge>=0&&SaddleAge<Duration(TrialMoment.Saddle);
    internal static bool Opening=>Saddle||remaining>0&&moment==TrialMoment.Opening;
    internal static int Age=>Duration(moment,stage)-remaining;
    // The I–VII absorption uses the original 118 ticks, independent of the card.
    private static int SceneAge=>FirstExit+ResultTail-remaining;
    internal static bool Departing=>remaining>0&&stage is >=1 and <=7&&moment==TrialMoment.Victory&&SceneAge is >=0 and <118;
    internal static bool HasTitle=>remaining>0&&Age>=0;
    internal static bool IsResult=>remaining>0&&Result;
    internal static void Cue(TrialMoment kind,int rank,int sceneLeft,bool rehearsal=false){
        if(rank is <1 or >8||sceneLeft<0||kind is not (TrialMoment.Opening or TrialMoment.Victory or TrialMoment.Defeat))return;
        Clear();
        moment=kind;stage=rank;preview=rehearsal;
        remaining=sceneLeft+(Result?ResultTail:OpenTail);
        SoulWorld.WelcomeTicks=0;
    }
    internal static void StopPreview(){if(preview)Clear();}
    internal static bool Readable=>!Main.gameMenu&&!Main.mapFullscreen&&!Main.hideUI&&!Main.playerInventory&&
        !Main.drawingPlayerChat&&Main.LocalPlayer.talkNPC<0&&!RemnantDesk.IsOpen;
    internal static bool CanWelcome=>!Main.dedServ&&remaining<=0&&!DuelField.Running&&Readable;
    private static void Clear(){remaining=stage=face=hiddenTicks=0;attached=preview=false;start=default;side=1;}
    public override void ClearWorld()=>Clear();
    public override void OnWorldUnload()=>Clear();
    public override void Unload()=>Clear();

    internal static void Meeting(){
        if(Main.dedServ||DuelField.Running||remaining>0)return;
        moment=TrialMoment.Meeting;remaining=Duration(moment);stage=0;
    }
    internal static void Send(TrialAvatar a,bool won){
        if(!SoulWorld.Host)return;
        var n=a.NPC;
        int d=n.spriteDirection<0?-1:1;
        foreach(var p in Main.ActivePlayers){
            // A fallen teammate is still an audience member when the others win.
            if(won&&DuelField.Fighting){
                if(!DuelField.Member(p.whoAmI)&&!DuelField.Awaiting(p.whoAmI))continue;
            }else if(p.dead||p.ghost||!DuelField.Allows(p.whoAmI))continue;
            if(!DuelField.Fighting&&p.Distance(n.Center)>2200)continue;
            bool follow=DuelField.Fighting&&DuelField.Sky;
            var pt=follow?n.Center-p.Center:n.Center;
            if(Main.netMode==NetmodeID.Server){
                var msg=SoulWire.Packet(SoulAction.Herald);
                msg.Write(won);msg.Write((byte)a.Stage);msg.Write((byte)a.Face);
                msg.Write((sbyte)d);msg.Write(follow);msg.Write(pt.X);msg.Write(pt.Y);
                msg.Send(p.whoAmI);
            }else if(p.whoAmI==Main.myPlayer)Show(won,a.Stage,a.Face,d,follow,pt);
        }
    }
    internal static void Read(BinaryReader r)=>Show(r.ReadBoolean(),r.ReadByte(),r.ReadByte(),r.ReadSByte(),
        r.ReadBoolean(),new Vector2(r.ReadSingle(),r.ReadSingle()));
    internal static void Show(bool won,int rank,int look,int direction,bool follow,Vector2 at){
        if(rank is <1 or >7||look is <0 or >8||!float.IsFinite(at.X)||!float.IsFinite(at.Y))return;
        TrialRetreat.Stop();
        Cue(won?TrialMoment.Victory:TrialMoment.Opening,rank,won?FirstExit:FirstOpening-1);
        face=look;side=direction<0?-1:1;attached=follow;start=at;
    }
    public override void PostUpdateEverything(){
        if(Main.dedServ||Main.gameMenu||remaining<=0)return;
        var p=Main.LocalPlayer;
        Advance(p.active,p.dead||p.ghost,Readable,p.Center);
    }
    internal static void Advance(bool active,bool fallen,bool readable,Vector2 center){
        if(remaining<=0)return;
        if(!active||(!Result&&fallen)||(preview&&DuelField.Running)||
           (Result&&DuelField.Running&&(DuelField.Timer>0||DuelField.Stage!=stage))){
            Clear();return;
        }
        if(moment==TrialMoment.Meeting&&!readable)return;
        if(moment==TrialMoment.Victory&&attached&&!DuelField.Running){
            start+=center;attached=false;
        }
        // Only the tail can wait for the inventory, full map or chat. Never
        // pause a cinematic or deliver a stale result minutes after a fight.
        if(Result&&remaining<=ResultTail&&!readable){
            if(++hiddenTicks>=480)Clear();
            return;
        }
        if(--remaining==0)Clear();
    }
    public override void ModifyScreenPosition(){
        if(Main.dedServ||Main.gameMenu||Main.mapFullscreen||!DuelField.Closing||!DuelField.LocalEntrant||
           !Departing||DuelField.Stage==8)return;
        var p=Main.LocalPlayer;
        float drift=attached?start.X:start.X-p.Center.X;
        float x=DuelMember.FrameX(p.Center.X+drift*.45f,p.Center.X,162);
        float t=MathHelper.SmoothStep(0,1,Math.Clamp(Math.Min(SceneAge,118-SceneAge)/21f,0,1));
        Main.screenPosition.X=MathF.Round(MathHelper.Lerp(Main.screenPosition.X,x-Main.screenWidth*.5f,t));
    }
    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers){
        if(Main.gameMenu||Main.dedServ||Main.mapFullscreen)return;
        if(Departing){
            int world=layers.FindIndex(l=>l.Name=="Vanilla: Interface Logic 1");
            layers.Insert(world<0?0:world,new LegacyGameInterfaceLayer(
                "ProjectZenith: Last light",Farewell,InterfaceScaleType.Game));
        }
        if(Main.hideUI||!Saddle&&!HasTitle&&SoulWorld.WelcomeTicks<=0)return;
        int ui=layers.FindIndex(l=>l.Name=="Vanilla: Mouse Text");
        layers.Insert(ui<0?layers.Count:ui,new LegacyGameInterfaceLayer(
            "ProjectZenith: Trial name",Draw,InterfaceScaleType.UI));
    }
    private static bool Farewell(){
        var p=Main.LocalPlayer;
        if(!p.active||p.dead||p.ghost)return true;
        Vector2 player=p.Center-Main.screenPosition;
        var source=attached?player+start:start-Main.screenPosition;
        // A remote kill can be outside a teammate's camera. Leave the
        // departure at the real impact position for every on-screen kill.
        var delta=source-player;
        float z=Max(1,Main.GameViewMatrix.Zoom.X);
        Vector2 safe=new(Max(92,Main.screenWidth*.43f/z),Max(76,Main.screenHeight*.39f/z));
        float excess=Max(1,Max(Abs(delta.X)/safe.X,Abs(delta.Y)/safe.Y));
        RiteArt.Farewell(Main.spriteBatch,player+delta/excess,player,stage,face,side,SceneAge);
        return true;
    }
    private static bool Draw(){
        var p=Main.LocalPlayer;
        // A wipe is precisely when the viewer may be dead. Keep the result
        // above the respawn text, but never show the opening on a death screen.
        if(!p.active||(!IsResult&&(p.dead||p.ghost))||(!Opening&&!Readable))return true;
        if(Saddle){
            DrawCard(Main.spriteBatch,Main.screenWidth,Main.screenHeight,TrialMoment.Saddle,8,SaddleAge);
            return true;
        }
        var m=remaining>0?moment:TrialMoment.Arrival;
        if(m is TrialMoment.Meeting or TrialMoment.Arrival && DuelField.Running)return true;
        int age=remaining>0?Age:Duration(m)-SoulWorld.WelcomeTicks;
        DrawCard(Main.spriteBatch,Main.screenWidth,Main.screenHeight,m,stage,age);
        return true;
    }
    private static readonly string[] Names={"","最初的剑","同一场雨","月影之外","盾上的裂痕","日月同辉","并肩之誓","旅途尽头的你"};
    private static readonly string[] English={"","The First Blade","The Same Rain","Beyond the Moon","A Scar on the Shield",
        "Sun and Moon","Side by Side","You at Journey’s End"};
    internal static (string MainLine,string Sub) Words(TrialMoment m,int rank){
        if(m==TrialMoment.Saddle)return (T("天顶神","Zenith God"),
            T("「坐骑？你小子，作弊是吧！」","“A mount? Oh, so we’re cheating now?”"));
        if(m==TrialMoment.Arrival)return (RemnantStory.Arrival,T("「门口那盏灯，是为我留的吗？」","“Did you leave that light on for me?”"));
        if(m==TrialMoment.Meeting)return (T("天顶残魂","Zenith Remnant"),T("初遇  ·  还记得替你挡剑的神影吗？","First meeting · Remember who took the blow?"));
        if(rank==8){
            const string mark="VIII  ·  ";
            return m switch {
                TrialMoment.Victory=>(T("试炼通过","Trial Cleared"),mark+T("天顶神  ·  天人合一","Zenith God  ·  Unity")),
                TrialMoment.Defeat=>(T("试炼未竟","Trial Unfinished"),mark+T("天顶神  ·  来日再战","Zenith God  ·  Until We Meet Again")),
                _=>(T("天顶神","Zenith God"),mark+T("完全显现","Fully Manifest"))
            };
        }
        if(m==TrialMoment.Defeat)return (T("试炼未竟","Trial Unfinished"),Title(rank)+T("  ·  歇一歇，再来。","  ·  Rest. Then try again."));
        if(m==TrialMoment.Victory)return (T("试炼通过","Trial Cleared"),Title(rank)+(Main.expertMode?T("  ·  打开宝藏袋","  ·  Open your treasure bag"):T("  ·  向残魂领取奖励","  ·  Claim your reward from the Remnant")));
        string subtitle=Title(rank)+"  ·  "+(JourneyText.CN?Names:English)[rank];
        if(rank==7&&DuelField.Stage==7&&ModLoader.HasMod("CalamityMod"))
            subtitle+="  ·  "+TrialScale.Name(DuelField.Refinement);
        return (T("天顶残魂","Zenith Remnant"),subtitle);
    }
    internal static (float x,float y,float z) Fit(int w,int h){
        float z=Math.Clamp(Min((w-20)/590f,h/680f),.12f,1.32f);
        return (Round(w*.5f),Round(Min(h*.29f,Max(h*.205f,81+54*z))),z);
    }
    private static void Line(SpriteBatch b,string text,Vector2 at,float z,float max,float size,Color tint){
        float k=Min(size,max/Max(1,FontAssets.MouseText.Value.MeasureString(text).X));
        at.Y+=z*k*(JourneyText.CN?7.5f:5f);
        Utils.DrawBorderString(b,text,new Vector2(Round(at.X),Round(at.Y)),tint,z*k,.5f,.5f);
    }
    internal static void DrawCard(SpriteBatch b,int w,int h,TrialMoment m,int rank,int age){
        int end=Duration(m,rank),elapsed=age;
        if(elapsed<=0||age>=end)return;
        float alpha=Ceremony.Step(0,9,elapsed)*Ceremony.Step(0,12,end-age);
        float open=Ceremony.Step(0,19,elapsed)*Ceremony.Step(0,15,end-age);
        var (x,y,z)=Fit(w,h);
        Vector2 center=new(x,Round(y-9*z*(1-open)));
        Vector2 Offset(float a,float b)=>center+new Vector2(Round(a*z),Round(b*z));
        float width=250*open;
        int half=Math.Max(1,(int)Round(264*open));
        Color hot=m==TrialMoment.Victory?new Color(255,210,116):m==TrialMoment.Defeat?new Color(189,166,241):rank>0?RiteArt.Hue(rank):new Color(107,236,232);
        // Reveal the native pixel grid under sliding sword clasps. No
        // scissor change, UI matrix change, or mouse capture.
        b.Draw(DuelHud.Image("Proscenium"),center,new Rectangle(264-half,0,half*2,116),
            Color.White*alpha,0,new Vector2(half,58),z,SpriteEffects.None,0);
        for(int j=-1;j<=1;j+=2){
            Vector2 cap=Offset(j*width,0);
            b.Draw(DuelHud.Image("Clasp"),cap,null,Color.White*alpha,0,new Vector2(34,58),z,
                j>0?SpriteEffects.FlipHorizontally:SpriteEffects.None,0);
            RiteArt.Shimmer(b,cap,z,hot,alpha*(.58f+.25f*Cos(elapsed*.09f)));
            if(open>.90f){
                float t=(elapsed%76)/76f;
                RiteArt.Shimmer(b,Offset(j*(14+t*208),-38),z*.64f,Color.LightGoldenrodYellow,
                    Sin(PI*t)*alpha*.94f);
            }
        }
        float ink=Ceremony.Step(9,24,elapsed)*Ceremony.Step(6,21,end-age);
        if(ink<=.001f)return;
        var lines=Words(m,rank);
        var title=Color.Lerp(new Color(255,220,149),new Color(255,252,223),.42f+.3f*Cos(elapsed*.08f));
        Line(b,lines.MainLine,Offset(0,-9+(1-ink)*4),z,286,1.46f,title*ink);
        Line(b,lines.Sub,Offset(0,18),z,334,.90f,Color.Lerp(hot,Color.White,.54f)*ink);
        RiteArt.Shimmer(b,Offset(0,-40),z,Color.LightCyan,alpha*(.8f+.16f*Sin(age*.12f)));
    }
}
