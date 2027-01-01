using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.GameContent;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;
using ReLogic.Content;
using static ProjectZenith.Common.Chapters;
namespace ProjectZenith.Common;

internal enum DeskView { Record, Souls, Materials, Summons, Tiers }
internal enum DeskIntent { None, Offer, Challenge, Purchase, Return, Awaken, Daybreak }

// Keep navigation and receipts independent of draw order. A confirmation
// belongs to one exact set of spirits or to one exact offer, never a row index.
internal sealed class DeskState {
    internal DeskView View;
    internal int Stage,Page,Filter,Selected=-1;
    internal bool Trading=>View is DeskView.Materials or DeskView.Summons or DeskView.Tiers;
    internal DeskIntent Intent;
    private ulong until,mask;
    private RemnantTrade.Row offer;
    internal void Reset(bool first,int stage){
        Stage=Math.Clamp(stage,1,8);
        Select(first?DeskView.Record:DeskView.Materials);
    }
    internal void Select(DeskView view,int filter=0){
        View=view;Filter=filter;Page=0;Selected=-1;Cancel();
    }
    internal void Chapter(int stage){
        Stage=stage;Select(DeskView.Record);
    }
    internal void Flip(int target,int last){
        int next=Math.Clamp(target,0,Math.Max(0,last));
        if(Page==next)return;
        Page=next;Selected=-1;Cancel();
    }
    internal void Pick(int key){
        if(key!=Selected){Selected=key;Cancel();}
    }
    internal void Cancel(){Intent=DeskIntent.None;mask=until=0;offer=default;}
    internal void Check(ulong now){
        if(Intent!=DeskIntent.None&&now>until)Cancel();
    }
    internal bool Is(DeskIntent act,ulong bits=0,RemnantTrade.Row row=default)=>
        Intent==act&&mask==bits&&offer==row;
    internal bool Accept(DeskIntent act,ulong now,ulong bits=0,RemnantTrade.Row row=default){
        Check(now);
        if(Is(act,bits,row)){Cancel();return true;}
        Intent=act;mask=bits;offer=row;
        until=act is DeskIntent.Challenge or DeskIntent.Awaken?ulong.MaxValue:now+240;
        return false;
    }
}

public sealed partial class RemnantDesk:ModSystem {
    internal const int W=900,H=576;
    private static readonly DeskState cursor=new();
    private static int keeper=-1,wheel;
    internal static bool IsOpen=>keeper>=0;
    internal static bool InShop=>IsOpen&&cursor.Trading;
    private static int stage=>cursor.Stage;
    internal static bool PreviewFinal=>IsOpen&&stage==8;
    private static bool wasDown,click;
    private static float z;
    private static Vector2 anchor;
    private static SpriteBatch batch=>Main.spriteBatch;
    private static readonly Color sky=new(124,245,232),pale=new(190,213,242),gold=new(255,213,140),
        muted=new(148,164,197),warning=new(255,157,137),violet=new(215,183,255);
    internal static void Close(){
        keeper=-1;cursor.Reset(true,1);click=false;wheel=0;catalog=null;leaves=null;
    }
    internal static void Open(int id,bool first){
        Close();keeper=id;cursor.Reset(first,RemnantStory.Next());wasDown=true;
        Main.LocalPlayer.SetTalkNPC(-1);Main.playerInventory=false;Main.npcChatText="";
    }
    private static bool Blocked()=>Main.gameMenu||Main.hideUI||Main.LocalPlayer.dead||Main.mapFullscreen||Main.playerInventory||
        Main.LocalPlayer.talkNPC>=0||Main.LocalPlayer.sign>=0||Main.keyState.IsKeyDown(Keys.Escape)||
        !SoulWire.Available(Main.LocalPlayer,keeper)||DuelField.Running||TrialFight.Active||SoulWorld.Awakening>0;
    public override void UpdateUI(GameTime time){
        if(!IsOpen)return;
        if(Blocked()){Close();return;}
        Main.LocalPlayer.mouseInterface=true;
        PlayerInput.LockVanillaMouseScroll("ProjectZenith:RemnantDesk");
    }
    private static void ReturnToKeeper(bool vendor){
        int npc=keeper;
        if(!SoulWire.Available(Main.LocalPlayer,npc)||vendor&&!TrialForge.Sold)return;
        var actor=Main.npc[npc];
        Close();Main.LocalPlayer.SetTalkNPC(npc);
        Main.mouseLeftRelease=false;
        if(!vendor){
            Main.npcChatText=RemnantStory.Greeting(Main.LocalPlayer);
            return;
        }
        // Use the registered NPCShop, preserving vanilla discounts, currency,
        // sell slots and other mods' ModifyActiveShop hooks.
        Main.playerInventory=true;Main.stackSplit=9999;Main.npcChatText="";
        Main.SetNPCShopIndex(1);
        Main.instance.shop[Main.npcShop].SetupShop(NPCShopDatabase.GetShopName(actor.type,"Shop"),actor);
    }
    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers){
        if(SoulWorld.FirstLight>0&&!Main.gameMenu){
            int top=layers.FindIndex(x=>x.Name=="Vanilla: Interface Logic 1");
            layers.Insert(top<0?0:top,new LegacyGameInterfaceLayer("ProjectZenith: First guard",FirstGuard,InterfaceScaleType.Game));
        }
        if(keeper<0)return;
        int i=layers.FindIndex(x=>x.Name=="Vanilla: Mouse Text");
        layers.Insert(i<0?layers.Count:i,new LegacyGameInterfaceLayer("ProjectZenith: Remnant",Draw,InterfaceScaleType.UI));
    }
    private static bool FirstGuard(){
        var p=Main.LocalPlayer;
        if(!Main.mapFullscreen&&p.active&&!p.dead)RiteArt.Guard(batch,p.Center-Main.screenPosition,p.direction,1-SoulWorld.FirstLight/68f);
        return true;
    }
    internal static (float Scale,Vector2 Top) Fit(float w,float h){
        float scale=Math.Clamp(Math.Min((w-12)/W,(h-12)/H),.01f,1.2f);
        if(scale>1&&scale<1.15f)scale=1;
        return (scale,new Vector2(MathF.Round((w-W*scale)/2),MathF.Round((h-H*scale)/2)));
    }
    private static Vector2 PointAt(float x,float y)=>new(MathF.Round(anchor.X+x*z),MathF.Round(anchor.Y+y*z));
    private static Rectangle R(int x,int y,int w,int h){
        var tl=PointAt(x,y);var br=PointAt(x+w,y+h);
        return new((int)tl.X,(int)tl.Y,Math.Max(1,(int)(br.X-tl.X)),Math.Max(1,(int)(br.Y-tl.Y)));
    }
    private static bool Over(int x,int y,int w,int h)=>R(x,y,w,h).Contains(Main.mouseX,Main.mouseY);
    private static void Box(int x,int y,int w,int h,Color c){
        if(w>0&&h>0)batch.Draw(TextureAssets.MagicPixel.Value,R(x,y,w,h),new Rectangle(0,0,1,1),c);
    }
    private static Texture2D Image(string key)=>ModContent.Request<Texture2D>(AscentKeeper.AtlasPath+key,AssetRequestMode.ImmediateLoad).Value;
    private static void Text(string s,int x,int mid,int width,Color c,float size=.9f,float align=0){
        if(string.IsNullOrEmpty(s))return;
        float w=FontAssets.MouseText.Value.MeasureString(s).X;
        float scale=Math.Min(size,width/Math.Max(w,1))*z;
        // Mouse_Text reserves descent below the visible glyphs.
        float offset=(JourneyText.CN?7.5f:5f)*scale/z;
        Utils.DrawBorderString(batch,s,PointAt(x+width*align,mid+offset),c,scale,align,.5f);
    }
    private static void Center(string s,int x,int mid,int w,Color c,float size=.9f)=>Text(s,x,mid,w,c,size,.5f);
    private static void Icon(int type,int x,int y,int fit=32,float max=1){
        if(type<=0||type>=TextureAssets.Item.Length)return;
        Main.instance.LoadItem(type);
        var a=TextureAssets.Item[type].Value;
        var src=Main.itemAnimations[type]?.GetFrame(a)??a.Bounds;
        float scale=Math.Min(max,(float)fit/Math.Max(src.Width,src.Height));
        batch.Draw(a,PointAt(x,y),src,Color.White,0,new Vector2(src.Width,src.Height)/2,scale*z,SpriteEffects.None,0);
    }
    private static void Frame(int x,int y,int w,int h,int kind){
        var img=Image("Frame");
        const int e=7;
        for(int j=0;j<3;j++)for(int i=0;i<3;i++){
            int dx=i==0?0:i==1?e:w-e,dy=j==0?0:j==1?e:h-e;
            var src=new Rectangle(i==0?0:i==1?e:48-e,kind*36+(j==0?0:j==1?e:36-e),i==1?48-2*e:e,j==1?36-2*e:e);
            batch.Draw(img,R(x+dx,y+dy,i==1?w-e*2:e,j==1?h-e*2:e),src,Color.White);
        }
    }
    private static bool Press(bool hover){
        if(!hover||!click)return false;
        click=false;
        Terraria.Audio.SoundEngine.PlaySound(SoundID.MenuTick);
        return true;
    }
    private static bool Button(int x,int y,int w,int h,string label,bool on=false,bool disabled=false,bool main=false){
        bool hover=!disabled&&Over(x,y,w,h);
        Frame(x,y,w,h,disabled?3:hover?1:on?2:main?4:0);
        Center(label,x+8,y+h/2,w-16,disabled?muted:hover?Color.White:on?gold:main?Color.White:pale,.94f);
        return Press(hover);
    }
    private static void Request(SoulAction a,int k=0,int v=0){
        cursor.Cancel();SoulWire.Request(keeper,a,k,v);
    }
    private static void Pages(int count,int size){
        int last=Math.Max(0,(count-1)/size);
        cursor.Flip(cursor.Page+wheel,last);
        if(Button(368,164,38,31,"<",false,cursor.Page==0))cursor.Flip(cursor.Page-1,last);
        Center($"{cursor.Page+1} / {last+1}",409,180,76,pale);
        if(Button(490,164,38,31,">",false,cursor.Page==last))cursor.Flip(cursor.Page+1,last);
    }
    private static void Footer(string first,string second,Color tint){
        Text(first,42,497,651,tint,.93f);
        Text(second,42,529,651,pale,.82f);
    }
    private static void Pedestal(){
        float t=Main.GlobalTimeWrappedHourly;
        batch.Draw(Image("Orbit"),PointAt(713,248),null,Color.White*.66f,t*.21f,new Vector2(64),z,SpriteEffects.None,0);
        for(int i=0;i<9;i++){
            float phase=t*.42f+i*.17f;
            int py=305-(int)((phase-MathF.Floor(phase))*108);
            int px=713+(i%2==0?-1:1)*(77+i*8)+(int)(MathF.Sin(t+i)*6);
            float pulse=MathF.Sin((phase-MathF.Floor(phase))*MathF.PI);
            Box(px-2,py,5,1,gold*pulse);Box(px,py-3,1,7,sky*pulse);
        }
    }
    private static void Caption(string title,Color color){
        Box(565,308,295,28,new Color(15,20,45)*.95f);
        Box(612,308,201,1,new Color(105,78,84));
        Center(title,572,322,282,color,.95f);
    }
    private static void Portrait(int rank){
        int face=TrialAvatar.Visage(Math.Min(rank,7));
        AscentKeeper.DrawFigure(batch,face,PointAt(713,239),1.26f*z,Color.White);
    }
    private static void Header(Journal j){
        batch.Draw(Image(cursor.Trading?"Sanctum":"Archive"),R(0,0,W,H),Color.White);
        batch.Draw(Image(cursor.Trading?"Trade":"Book"),R(47,38,32,32),Color.White);
        Text(cursor.Trading?T("残魂商店","Remnant shop"):T("神魄与试炼","Spirit Record"),102,42,238,gold,1.14f);
        string mode=TrialForge.Free?T("免胶锻造","Gel-free"):TrialForge.Sold?T("纯商店","Shop"):T("试炼","Trials");
        Text(mode+"   /   "+(Cal?T("灾厄","Calamity"):T("原版","Vanilla")),102,69,242,sky,.82f);
        if(Cal&&Button(355,35,182,38,T("VII · 淬炼进度","VII  Refinement"),cursor.View==DeskView.Tiers)){
            if(cursor.View==DeskView.Tiers)cursor.Chapter(7);else cursor.Select(DeskView.Tiers);
        }
        if(cursor.Trading){
            string label=Title(AscentKeeper.CurrentStage());
            Text(T("天顶残魂   ·   ","Remnant   /   ")+label,566,54,227,pale,.91f,1);
        }else{
            bool owed=RemnantTrade.Owed(j);
            if(Button(606,35,184,38,owed?T("领取奖励","Claim rewards"):T("暂无待领","No rewards"),owed,!owed))
                Request(SoulAction.Claim);
        }
    }
    private static bool Draw(){
        if(keeper<0)return true;
        if(Blocked()){Close();return true;}
        var p=Main.LocalPlayer;
        // The UI layer has already scaled both the pointer and the viewport.
        (z,anchor)=Fit(Main.screenWidth,Main.screenHeight);
        p.mouseInterface=true;
        click=Main.mouseLeft&&!wasDown;wasDown=Main.mouseLeft;
        wheel=Over(28,154,516,310)?-Math.Sign(PlayerInput.ScrollWheelDeltaForUI):0;
        cursor.Check(Main.GameUpdateCount);
        return DrawSurface(SoulWorld.For(p));
    }
    private static bool DrawSurface(Journal j){
        Header(j);
        if(Button(810,35,45,38,"X")){Close();return true;}
        if(Button(707,493,147,39,T("返回对话","Back to chat"))){ReturnToKeeper(false);return true;}
        Pedestal();
        if(cursor.View==DeskView.Tiers)Tiers(j);
        else if(cursor.Trading)Shop(j);
        else Record(j);
        return true;
    }
}
