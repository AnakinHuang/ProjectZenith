using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;
using static ProjectZenith.Common.Chapters;

namespace ProjectZenith.Common;

public sealed partial class DuelHud:ModSystem {
    private static int ready,keeper=-1;
    internal static int PendingStage=>ready;
    private static bool pressed,click;
    private static Vector2 corner;
    private static float zoom;
    private static readonly Color gold=new(255,214,133),pale=new(207,225,253);
    private static readonly Color[] hues=[Color.White,new(255,167,88),new(246,92,125),
        new(190,142,255),new(255,217,121),new(249,162,112),new(96,251,175),new(121,232,252),new(255,218,146)];
    private static Color Hue(int stage)=>stage==2&&!WorldGen.crimson?new(193,133,253):hues[Math.Clamp(stage,0,8)];
    internal static void Reset(){ready=0;keeper=-1;pressed=true;click=false;}
    internal static void Prepare(int id,int stage){
        if(DuelField.Running)return;
        keeper=id;ready=stage;pressed=true;
    }
    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers){
        if(DuelField.Closing||Main.gameMenu||Main.hideUI||(!DuelField.Running&&(ready==0||RemnantDesk.IsOpen)))return;
        if(Enclosed())
            layers.Insert(0,new LegacyGameInterfaceLayer("ProjectZenith: Star curtain",Curtain,InterfaceScaleType.Game));
        int idx=layers.FindIndex(x=>x.Name=="Vanilla: Mouse Text");
        layers.Insert(idx<0?layers.Count:idx,new LegacyGameInterfaceLayer("ProjectZenith: Duel",Draw,InterfaceScaleType.UI));
    }
    internal static Texture2D Image(string key)=>ModContent.Request<Texture2D>(
        AscentKeeper.AtlasPath+key,AssetRequestMode.ImmediateLoad).Value;
    private static Vector2 At(float x,float y)=>new(MathF.Round(corner.X+x*zoom),MathF.Round(corner.Y+y*zoom));
    private static Rectangle R(int x,int y,int w,int h){
        Vector2 l=At(x,y),r=At(x+w,y+h);
        return new((int)l.X,(int)l.Y,Math.Max(1,(int)(r.X-l.X)),Math.Max(1,(int)(r.Y-l.Y)));
    }
    private static void Block(int x,int y,int w,int h,Color c){
        if(w>0)Main.spriteBatch.Draw(TextureAssets.MagicPixel.Value,R(x,y,w,h),c);
    }
    private static void Label(string text,int x,int y,int max,Color color,float size=.9f,float align=0){
        float scale=Math.Min(size,max/Math.Max(1,FontAssets.MouseText.Value.MeasureString(text).X));
        var pt=At(x+align*max,y+(JourneyText.CN?7.5f:5f)*scale);
        Utils.DrawBorderString(Main.spriteBatch,text,pt,color,zoom*scale,align,.5f);
    }
    private static bool Button(int x,int w,string text,int kind){
        const int y=113,h=39,e=7;
        bool hover=R(x,y,w,h).Contains(Main.mouseX,Main.mouseY);
        var img=Image("Frame");
        int row=(hover?1:kind)*36;
        for(int j=0;j<3;j++)for(int i=0;i<3;i++){
            int dx=i==0?0:i==1?e:w-e,dy=j==0?0:j==1?e:h-e;
            var src=new Rectangle(i==0?0:i==1?e:48-e,row+(j==0?0:j==1?e:36-e),i==1?48-2*e:e,j==1?36-2*e:e);
            Main.spriteBatch.Draw(img,R(x+dx,y+dy,i==1?w-2*e:e,j==1?h-2*e:e),src,Color.White);
        }
        Label(text,x+8,132,w-16,hover||kind==4?Color.White:kind==2?gold:pale,.95f,.5f);
        if(!hover||!click)return false;
        click=Main.mouseLeftRelease=false;
        Terraria.Audio.SoundEngine.PlaySound(SoundID.MenuTick);
        return true;
    }
    internal static (float scale,Vector2 top) Fit(float width,float height,bool fight){
        int w=fight?368:620,h=fight?62:180;
        float z=Math.Clamp(Math.Min((width-12)/w,(height-12)/(h+88)),.01f,1);
        float y=width<(fight?1240:1460)||height<700?86:10;
        return (z,new(MathF.Round((width-w*z)*.5f),MathF.Round(y*z)));
    }
    // Esc is Terraria's inventory key. Cover the prompt temporarily and
    // require a fresh click on return, including when a seal is on the cursor.
    private static bool Visible(Player p){
        if(p.dead||!p.active||p.ghost){Reset();return false;}
        if(ready>0&&(TrialFight.Active||DuelField.Running||
            (keeper!=TrialSeal.Portable&&!TrialSeal.Source(p,keeper,ready))))Reset();
        if(Main.mapFullscreen||Main.playerInventory||p.talkNPC>=0||Main.drawingPlayerChat){
            click=false;pressed=true;return false;
        }
        return true;
    }
    private static bool Draw(){
        var p=Main.LocalPlayer;
        if(!Visible(p))return true;
        bool joined=DuelField.Member(p.whoAmI),fight=DuelField.Fighting,queue=DuelField.Running;
        if(!queue&&ready==0||queue&&!joined&&(fight||!DuelField.Nearby(p)))return true;
        bool walls=queue?DuelField.Walls:DuelField.Planned;
        if(fight&&(!walls||TrialHerald.Opening))return true;
        int stage=queue?DuelField.Stage:ready;
        (zoom,corner)=Fit(Main.screenWidth,Main.screenHeight,fight);
        if(fight){
            int r=DuelField.Radius,h=DuelField.Height(r);
            float dist=MathF.Min(r-MathF.Abs(p.Center.X/16-DuelField.Centre.X),h-MathF.Abs(p.Center.Y/16-DuelField.Centre.Y));
            Status(stage,r,DuelField.Goal,(int)dist);
            return true;
        }
        click=Main.mouseLeft&&!pressed;pressed=Main.mouseLeft;
        if(R(6,9,608,166).Contains(Main.mouseX,Main.mouseY))p.mouseInterface=true;
        Invite(stage,walls,queue,joined,p.whoAmI==DuelField.Leader,DuelField.Sky,DuelField.Count,
            DuelField.Timer,Main.netMode==NetmodeID.SinglePlayer?60:180);
        return true;
    }
    private static void Status(int stage,int r,int goal,int dist){
        var c=Hue(stage);
        Main.spriteBatch.Draw(Image("Watch"),R(0,0,368,62),Color.White);
        Label(stage==7&&TrialAvatar.Mode()>0?TrialScale.Name(DuelField.Refinement):Roman[stage],21,31,52,c,.91f,.5f);
        Label($"{r*2} × {DuelField.Height(r)*2}",84,31,108,pale,.83f,.5f);
        bool moving=goal<r;
        int n=Math.Max(0,dist);
        var text=moving?T($"收拢中  {n} 格",$"Closing · {n} tiles"):T($"距界壁 {n} 格",$"{n} tiles to wall");
        Label(text,205,31,138,n<=6?Color.LightSalmon:moving?gold:c,.83f,.5f);
    }
    private static void Invite(int stage,bool walls,bool queue,bool joined,bool leader,bool sky,int count,int ticks,int duration){
        Color c=Hue(stage);
        Main.spriteBatch.Draw(Image("Invitation"),R(0,0,620,180),Color.White);
        if(stage==8){
            // The finale has its own map portrait. Keep its native aspect.
            var head=ModContent.Request<Texture2D>("ProjectZenith/Remnant/Sanctum/Divine",AssetRequestMode.ImmediateLoad).Value;
            Main.spriteBatch.Draw(head,R(43,39,56,53),Color.White);
        }else Main.spriteBatch.Draw(Image("Head"+TrialAvatar.Visage(stage)),R(43,37,56,56),Color.White);
        string caption=stage==8?T("VIII  天顶神","VIII  Zenith God"):Title(stage);
        if(stage==7&&TrialAvatar.Mode()>0)caption+=" · "+TrialScale.Name(queue?DuelField.Refinement:TrialAvatar.Bracket(Main.LocalPlayer,7));
        if(stage==8&&FinalRules.Current() is {Route:not FinalRoute.Standard} final)caption+=" · "+final.Label;
        Label(caption,139,49,263,gold,1.1f);
        bool mounts=walls&&(queue?DuelField.Mounts:DuelField.PermitMounts);
        string mode=!walls?T("无界壁 · 可骑乘","Open · Mounts"):
            (stage==8?"192 × 120":T("收缩","Closing"))+(mounts?T(" · 可骑乘"," · Mounts"):T(" · 禁骑"," · No mounts"));
        Label(mode,408,49,169,c,.89f,1);
        if(!queue){
            if(keeper==TrialSeal.Portable&&!TrialSeal.Has(Main.LocalPlayer,stage)){
                Label(T("请把试炼印放回背包，再选开阵地点。","Return the seal to your inventory to choose a site."),139,80,440,pale,.88f);
                if(Button(440,145,T("取消","Cancel"),0))Reset();
                return;
            }
            Label(keeper==TrialSeal.Portable?T("开战才消耗 1 枚试炼印。撤阵或开战失败时保留。","One seal per fight. No charge on cancel or failure."):
                T("选一处远离城镇的空地，或传送至上空。","Choose open ground away from town or warp to the sky."),139,80,440,pale,.88f);
            if(Button(35,181,T("原地开阵","Fight here"),4))SoulWire.Request(keeper,SoulAction.Challenge,stage,0);
            if(Button(226,204,T("传送至上空","Warp to sky"),2))SoulWire.Request(keeper,SoulAction.Challenge,stage,1);
            if(Button(440,145,T("取消","Cancel"),0))Reset();
            return;
        }
        int sec=(ticks+59)/60;
        string place=sky?T("上空","Sky"):T("原地","Here");
        if(ticks==DuelField.Waiting){
            Label(T($"{place}   ·   {count} 人参战   ·   等待发起人开阵",$"{place}   /   {count} ready   /   Waiting for leader"),139,80,438,pale,.88f);
            if(leader){
                if(Button(35,186,T("立即开阵","Start"),4))SoulWire.Request(-1,SoulAction.Enlist,stage,2);
                Label(T("准备时间不限","No time limit"),228,132,190,Color.Aquamarine,.82f,.5f);
            }else Label(joined?T("已加入，等待发起人确认。","Joined. Waiting for leader."):T("附近的试炼正在招募。","A nearby trial is open."),38,132,378,pale,.85f);
            if(Button(432,153,!joined?T("加入试炼","Join"):leader?T("撤阵","Cancel"):T("退出","Leave"),joined?0:4))
                SoulWire.Request(-1,SoulAction.Enlist,stage,joined?0:1);
            return;
        }
        Label(T($"{place}   ·   {count} 人参战   ·   {sec} 秒后开阵",$"{place}   /   {count} ready   /   {sec}s to start"),139,80,438,pale,.88f);
        Label(!joined?T("附近有人发起试炼，可在倒数结束前加入。","A nearby trial is starting. Join before it begins."):
            sky?T("开阵时传送，胜利后返回原位。","Warp at the start, return after victory."):
            walls?(mounts?T("可用坐骑和钩爪。界壁仍会拦住你。","Mounts and hooks allowed. Walls still hold."):
                T("本场禁骑。钩爪可以攀住界壁。","No mounts. Hooks can latch onto the walls.")):
            T("无界壁。斩波和终式能追到视野之外。","Open field. Waves and sweeps reach off-screen."),38,127,376,Color.Aquamarine,.83f);
        Block(40,145,366,3,new Color(41,53,85));
        Block(40,145,(int)(366*Math.Clamp(ticks/(float)duration,0,1)),3,sec<=3?gold:c);
        string button=!joined?T("加入试炼","Join trial"):leader?T("撤阵","Cancel trial"):T("退出","Leave");
        if(Button(432,153,button,joined?0:4))SoulWire.Request(-1,SoulAction.Enlist,stage,joined?0:1);
    }
}

