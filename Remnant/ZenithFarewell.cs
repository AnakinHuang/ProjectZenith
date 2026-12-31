using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.DataStructures;
using static ProjectZenith.Common.Chapters;

namespace ProjectZenith.Common;

// The encounter owns membership, victory and rewards. A withdrawal is not a wipe.
// Transfer only the immutable cue and the elapsed server ticks to each observer.
internal enum FarewellCut : byte { Victory, Armour, Direct }
internal readonly record struct LastStand(uint Encounter,int Slot,Vector2 Center,bool Zenith,bool Wings=false);
internal readonly record struct FarewellCue(uint Encounter,FarewellCut Cut,Vector2 Foot,Vector2 Target,int Slot,bool Blood,bool Day,bool Wings=false);

public sealed partial class ZenithFarewell : ModSystem {
    internal const int Win=660, Loss=480, Short=264;
    internal static int Length(FarewellCut cut)=>cut switch {
        FarewellCut.Victory=>Win,FarewellCut.Armour=>Loss,FarewellCut.Direct=>Short,_=>0
    };
    internal static FarewellCue? Resolve(uint encounter,Vector2 center,int connected,int living,
        bool bossDown,LastStand? last,Player champion,bool blood,bool day){
        if(encounter==0||living<0||connected<=0||living>connected)return null;
        Vector2 foot=center+new Vector2(0,218);
        if(bossDown){
            if(living==0||champion==null||!champion.active||champion.dead||champion.ghost)return null;
            return new(encounter,FarewellCut.Victory,foot,champion.Center,champion.whoAmI,blood,day);
        }
        if(living!=0||last is not LastStand fallen||fallen.Encounter!=encounter)return null;
        return new(encounter,fallen.Zenith?FarewellCut.Armour:FarewellCut.Direct,foot,fallen.Center,fallen.Slot,blood,day,fallen.Zenith&&fallen.Wings);
    }

    // The functional accessory updates this flag even when flight is disabled.
    // WingRank alone defaults to 11 on an unequipped player.
    internal static bool HasZenithWings(Player p) {
        var state=p.GetModPlayer<ZenithPlayer>();
        return state.Wings&&state.WingRank>=7 || p.equippedWings?.ModItem is Items.ZenithWings {Rank:>=7};
    }
    private static FarewellCue cue;
    private static int age,side,waiting;
    private static bool WaitForSample=>demo&&cue.Cut!=FarewellCut.Victory&&portrait==null&&waiting<10;
    private static bool running,demo;
    private static uint handled;
    private static Vector2 goal;
    private static DrawData[] portrait;
    private static int facing;
    private static bool Finite(Vector2 v)=>float.IsFinite(v.X)&&float.IsFinite(v.Y);
    private static void Stop(){
        running=demo=false;portrait=null;age=0;cue=default;goal=default;
    }
    public override void ClearWorld(){Stop();handled=0;}
    public override void OnWorldUnload()=>ClearWorld();
    private static bool Visible()=>running&&!Main.gameMenu&&!Main.dedServ&&!Main.mapFullscreen&&
        (Audience||Vector2.DistanceSquared(Main.LocalPlayer.Center,cue.Foot)<1600f*1600f);
    private static bool Audience=>!demo&&DuelField.LocalEntrant;
    private static Vector2 SceneFoot{
        get{
            if(!Audience)return cue.Foot;
            // Keep the absorbing hand and the recipient in the same shot, including a kill across the field.
            var size=new Vector2(Main.screenWidth,Main.screenHeight)/Main.GameViewMatrix.Zoom;
            var span=Vector2.Max(new Vector2(96,54),size-new Vector2(440,490));
            var delta=cue.Foot-new Vector2(0,175)-goal;
            float scale=Math.Max(1,Math.Max(Math.Abs(delta.X)/span.X,Math.Abs(delta.Y)/span.Y));
            return goal+delta/scale+new Vector2(0,175);
        }
    }
    internal static bool PlayOutcome(FarewellCue scene,int elapsed=0){
        if(Main.dedServ||Main.gameMenu)return false;
        return AcceptScene(scene,elapsed);
    }
    internal static bool AcceptScene(FarewellCue scene,int elapsed=0){
        if(scene.Encounter==0||scene.Encounter<=handled||
           running&&!demo||elapsed<0||elapsed>=Length(scene.Cut)||scene.Slot<0||scene.Slot>=Main.maxPlayers||
           !Finite(scene.Foot)||!Finite(scene.Target))return false;
        handled=scene.Encounter;
        var memory=Main.player[scene.Slot].GetModPlayer<FarewellMemory>();
        Begin(scene,elapsed,false,memory.Encounter==scene.Encounter?memory:null);
        return true;
    }
    private static void Begin(FarewellCue scene,int elapsed,bool rehearsal,FarewellMemory memory){
        cue=scene;age=elapsed;waiting=0;goal=scene.Target;demo=rehearsal;running=true;
        side=goal.X>=cue.Foot.X?1:-1;
        portrait=null;facing=1;fresh=true;
        if(Audience||rehearsal)
            TrialHerald.Cue(scene.Cut==FarewellCut.Victory?TrialMoment.Victory:TrialMoment.Defeat,
                8,Length(scene.Cut)-elapsed,rehearsal);
        if(scene.Cut!=FarewellCut.Victory&&memory!=null)portrait=memory.Freeze(out facing);
    }
    internal static string Rehearse(Player p,string mode){
        if(Main.netMode!=NetmodeID.SinglePlayer)return T("退场预演仅限单人模式。","Rehearsal is single-player only.");
        if(mode=="stop"){
            if(demo){TrialHerald.StopPreview();Stop();}
            return T("已退出退场预演。","Rehearsal stopped.");
        }
        if(running&&!demo||ZenithArrival.Age<ZenithArrival.Duration||DuelField.Running||TrialFight.Busy()||p.dead||p.ghost)
            return T("请等当前演出或战斗结束。","Wait for the current encounter or scene to finish.");
        var cut=mode=="win"?FarewellCut.Victory:Ascension.Outfit(p,out _)>=7?FarewellCut.Armour:FarewellCut.Direct;
        // Keep the living spectator distinct from the memory. No KillMe(), inventory
        // writes, respawn overrides or mutation of the player's real draw list.
        Vector2 spot=p.Center+new Vector2(cut==FarewellCut.Victory?0:108*p.direction,0);
        Vector2 foot=spot+new Vector2(224*p.direction,24);
        Begin(new(0,cut,foot,spot,p.whoAmI,WorldGen.crimson,Main.dayTime,cut==FarewellCut.Armour&&HasZenithWings(p)),0,true,null);
        return cut switch {
            FarewellCut.Victory=>T("最后半寸 · 胜利预演","The last half inch · Victory"),
            FarewellCut.Armour=>T("右边给我留着 · 退甲后化光","Leave me the right · Armour and bearer"),
            _=>T("右边给我留着 · 直接化光","Leave me the right · Bearer alone")
        };
    }
    internal static bool NeedsPortrait(Player p)=>demo&&running&&cue.Slot==p.whoAmI&&age<=4&&
        cue.Cut!=FarewellCut.Victory&&portrait==null;
    internal static void PreviewPortrait(FarewellMemory memory){
        if(NeedsPortrait(memory.Player)){portrait=memory.Freeze(out facing);fresh=true;}
    }
    public override void PostUpdateEverything(){
        if(!running)return;
        if(WaitForSample){waiting++;return;}
        if(Main.gameMenu||ZenithArrival.Age<ZenithArrival.Duration||demo&&
            (DuelField.Running||TrialFight.Busy()||Main.LocalPlayer.dead||Main.LocalPlayer.ghost)
            ||++age>=Length(cue.Cut)){Stop();return;}
        if(cue.Cut==FarewellCut.Victory){
            var p=Main.player[cue.Slot];
            if(p.active&&!p.dead&&!p.ghost)goal=p.Center;
        }
        if(age==Length(cue.Cut)-96&&Visible()){
            Main.NewText(cue.Cut==FarewellCut.Victory
                ?T("最后这半寸，是你自己送出去的。","You carried the blade the last half inch.")
                :T("下次，照旧走左边。右边给我留着。","Take the left next time, as always. Leave me the right."),
                new Color(212,235,229));
        }
    }
}

// Arm only the final encounter's participants, on host and observers. PreKill
// observes the equipped loadout before death drops. Only Kill confirms a fall.
public sealed class FarewellMemory : ModPlayer {
    internal uint Encounter { get; private set; }
    internal LastStand? Confirmed { get; private set; }
    private LastStand? pending;
    private List<DrawData> layers;
    private int direction;
    internal void Watch(uint encounter){
        Encounter=encounter;Confirmed=pending=null;layers=null;
    }
    public override void OnEnterWorld()=>Watch(0);
    public override void OnRespawn(){Confirmed=pending=null;layers=null;}
    public override bool PreKill(double damage,int hitDirection,bool pvp,ref bool playSound,ref bool genDust,ref PlayerDeathReason damageSource){
        if(Encounter!=0)pending=new(Encounter,Player.whoAmI,Player.Center,Ascension.Outfit(Player,out _)>=7,ZenithFarewell.HasZenithWings(Player));
        return true;
    }
    public override void Kill(double damage,int hitDirection,bool pvp,PlayerDeathReason damageSource){
        if(Encounter!=0){Confirmed=pending;pending=null;}
    }
    internal DrawData[] Freeze(out int look){
        look=direction;return layers is { Count:>0 }?layers.ToArray():null;
    }
    internal void Remember(ref PlayerDrawSet frame){
        bool preview=ZenithFarewell.NeedsPortrait(Player);
        if(!preview&&(Encounter==0||Confirmed.HasValue))return;
        var center=frame.Position+Player.Size*.5f-Main.screenPosition;
        layers??=new List<DrawData>(24);layers.Clear();
        direction=Player.direction;
        foreach(var part in frame.DrawDataCache){
            var d=part;
            if(d.texture==null||d.texture.IsDisposed||d.color.A==0)continue;
            var r=d.sourceRect??d.texture.Bounds;
            Vector2 offset=d.position-center;
            if(r.Width>96||r.Height>96||Math.Abs(offset.X)>38||Math.Abs(offset.Y)>40||
                d.texture is Microsoft.Xna.Framework.Graphics.RenderTarget2D||d.texture.Width<=1||d.texture.Height<=1)continue;
            d.position=offset;layers.Add(d);
        }
        if(preview){ZenithFarewell.PreviewPortrait(this);if(Encounter==0)layers=null;}
    }
}

public sealed class FarewellPortraitLayer : PlayerDrawLayer {
    public override Position GetDefaultPosition()=>PlayerDrawLayers.AfterLastVanillaLayer;
    protected override void Draw(ref PlayerDrawSet drawInfo){
        var p=drawInfo.drawPlayer;
        if(drawInfo.shadow==0&&p.active&&!p.dead&&!p.ghost&&!Main.gameMenu)
            p.GetModPlayer<FarewellMemory>().Remember(ref drawInfo);
    }
}
