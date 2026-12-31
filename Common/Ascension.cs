using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.GameContent;
using Terraria.DataStructures;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ProjectZenith.Common;

// The visual clock belongs to the wearer only. Equipment callbacks, passive
// effects, hit tests and network packets continue to see the true rank.
public sealed class Ascension : ModPlayer
{
    private int seen,previous,last,actual,slot;
    private int observed;
    private bool swapped,manual,suspended;
    internal int Tier=>last;
    private bool fresh=true,previousRed,previousWingRed,pending;
    internal bool FromCrimson {get;private set;}
    internal bool FromCrimsonWing {get;private set;}
    internal int Frame {get;private set;}
    internal int Previous {get;private set;}
    internal int Style {get;private set;}
    internal int SourceStyle {get;private set;}
    // Select the presentation only when the pending equip is actually shown.
    // The wardrobe clock, first-view save bits and branch choice stay shared.
    internal bool Fullscreen {get;private set;}=true;
    internal bool LocalScene => Active && !Fullscreen;
    internal int Length => Fullscreen ? Duration(last) : FieldDuration(last);
    internal static int FieldDuration(int tier) => tier switch {
        1=>144,2=>168,3=>162,4=>186,5=>204,6=>222,_=>270
    };
    internal float Time => Frame/(float)Length;
    internal bool Active => !suspended && Frame>0 && Frame<=Length && Player.whoAmI==Main.myPlayer;
    internal static int Duration(int tier) => tier switch {
        1=>276,2=>312,3=>288,4=>342,5=>372,6=>402,_=>510
    };
    internal static int Art(int tier,bool blood,bool day) => tier switch {
        <=1=>0,2=>blood?2:1,3=>3,4=>4,5=>day?5:6,6=>7,_=>8
    };
    internal int Badge => 1<<(Style==2?8:actual>7?actual+1:last);
    // A projected EVS set can remain active after a physical outfit change.
    // The visual event follows the real three slots when they are occupied.
    internal static int Outfit(Player player,out bool red){
        red=false;
        if(player.armor[0].ModItem is not Items.ZenithHelm h ||
           player.armor[1].ModItem is not Items.ZenithPlate b ||
           player.armor[2].ModItem is not Items.ZenithGreaves g)return 0;
        red=h.Crimson;
        return Math.Min(h.Rank,Math.Min(b.Rank,g.Rank));
    }
    // In autopause an entire change can occur between two simulation ticks.
    internal void ObserveInventory(){
        int rank=Outfit(Player,out bool blood);
        int key=rank==0?0:rank+(blood?16:0)+32*Player.CurrentLoadoutIndex;
        if(observed!=0&&key!=observed)swapped=true;
        observed=key;
    }
    internal bool Replay(){
        if(Player.dead||!Player.GetModPlayer<ZenithPlayer>().Full)return false;
        manual=true;return true;
    }
    public override void SaveData(TagCompound tag){ if(seen!=0)tag["FirstAscent"]=seen; }
    public override void LoadData(TagCompound tag) => seen=tag.GetInt("FirstAscent");
    public override void OnEnterWorld(){ fresh=true; last=actual=slot=Frame=previous=observed=0; suspended=swapped=manual=pending=previousRed=previousWingRed=false; }
    public override void UpdateDead(){Frame=0;pending=manual=swapped=suspended=false;}
    public override void OnHurt(Player.HurtInfo info){if(info.Damage>0 && Frame>0)UpdateDead();}
    internal void Advance(int tier,bool red,bool wingRed,bool day,AscensionPlayback mode,bool enabled,bool wait,bool fullscreen=true,int loadout=0){
        int identity=tier;tier=Math.Min(tier,7);
        bool request=manual;manual=false;
        bool changed=swapped||slot!=loadout;swapped=false;slot=loadout;suspended=false;
        bool draw=mode!=AscensionPlayback.Off && enabled;
        if(!draw||tier==0||Frame>=Length)Frame=0;
        if(!draw||tier==0)pending=false;
        if(request||identity!=actual||changed||tier==2&&previousRed!=red){
            Frame=0;pending=false;
            if(tier>0){
                Style=Art(tier,red,day);
                Previous=tier==7&&actual>=7?7:Math.Max(0,tier-1);
                FromCrimson=previous==2 && previousRed;
                FromCrimsonWing=previous==2 && previousWingRed;
                SourceStyle=Art(Previous,FromCrimson,day);
                // 7..11 share art but each refinement is a distinct upgrade.
                bool equip=request||!fresh&&(actual==0||identity>=actual);
                last=tier;actual=identity;
                pending=draw && equip && (request||mode==AscensionPlayback.Every || (seen&Badge)==0);
                previous=tier;previousRed=red;
            }else last=actual=0;
        }
        if(tier>0)previousWingRed=wingRed;
        fresh=false;
        if(!draw)return;
        if(pending&&!wait){
            Fullscreen=fullscreen;
            Frame=1;pending=false;
        }else if(Frame>0){
            if(wait){suspended=true;return;}
            Frame++;
        }
        // Interrupted introductions are eligible again until the reveal.
        if(Frame==(Length*62+99)/100)seen|=Badge;
    }
    public override void PostUpdate(){
        if(Main.dedServ || Main.gameMenu || Player.whoAmI!=Main.myPlayer)return;
        var state=Player.GetModPlayer<ZenithPlayer>();
        var cfg=ModContent.GetInstance<VortexDisplay>();
        int worn=Outfit(Player,out bool crimson);
        int tier=state.Full?(worn==0?state.Rank:worn):0;
        ObserveInventory();
        bool draw=!Player.dead&&!cfg.DisableEffects;
        Advance(tier,worn==0?state.BloodHead:crimson,state.BloodWing,Main.dayTime,cfg.StageAnimation,draw,
            Main.playerInventory || Main.mapFullscreen || Player.talkNPC>=0 || Main.hideUI || Main.drawingPlayerChat,cfg.FullscreenAscension,Player.CurrentLoadoutIndex);
        if(!Active || cfg.AbilityVolume<=0)return;
        if(Frame==1 || Frame==Length*40/100 || Frame==Length*62/100 || Frame==Length*76/100){
            var cue=Frame==1?SoundID.ShimmerWeak1:Frame==Length*40/100?SoundID.DD2_MonkStaffSwing:
                Frame==Length*62/100?SoundID.DD2_WitherBeastCrystalImpact:SoundID.Tink;
            SoundEngine.PlaySound(cue with {Volume=cfg.AbilityVolume*.006f,PitchVariance=0,
                Pitch=Frame==1?-.37f:Frame==Length*62/100?-.28f:.12f,MaxInstances=1,
                Identifier="ProjectZenith.Ascension",PlayOnlyIfFocused=true},Player.Center);
        }
    }
    // The crest, apparition and ring share the reveal. A separately
    // equipped wing stays independent. An active attack keeps its real
    // blades, and gameplay continues to read the actual equipment rank.
    internal static int DisplayRank(bool wing) {
        var s=Ascent.State;
        int rank=wing?Ascent.Wing:Ascent.Rank;
        if(s==null || !s.Full || rank<2 || s.Player.whoAmI!=Main.myPlayer)return rank;
        var a=s.Player.GetModPlayer<Ascension>();
        if(!a.Active || wing && (!s.Wings || s.Volley.Flight.Active ||
            Math.Min(rank,7)!=Math.Min(s.Rank,7)))return rank;
        return a.Before(0,Math.Min(rank,7));
    }
    internal static bool Crimson(bool wing) {
        var s=Ascent.State;
        if(s==null)return false;
        if((wing?s.WingRank:s.Rank)==2)return wing?s.BloodWing:s.BloodHead;
        var a=s.Player.GetModPlayer<Ascension>();
        return wing?a.FromCrimsonWing:a.FromCrimson;
    }
    internal int Before(int part,int target) => Active && Previous>0 && Frame*100<Length*(part==2?50:part==1?56:62)
        && target==last ? Previous : target;
}
// Independent of the combat apparition layer, including during stealth.
public sealed class CoronationBack : PlayerDrawLayer
{
    public override Position GetDefaultPosition()=>PlayerDrawLayers.BeforeFirstVanillaLayer;
    public override bool GetDefaultVisibility(PlayerDrawSet d)=>d.shadow==0&&!d.headOnlyRender&&!d.drawPlayer.dead&&
        d.drawPlayer.whoAmI==Main.myPlayer&&d.drawPlayer.GetModPlayer<Ascension>().LocalScene;
    protected override void Draw(ref PlayerDrawSet d)=>FieldProjection.Place(ref d,false);
}
public sealed class CoronationLight : PlayerDrawLayer
{
    public override Position GetDefaultPosition()=>PlayerDrawLayers.AfterLastVanillaLayer;
    public override bool GetDefaultVisibility(PlayerDrawSet d) =>
        d.shadow==0 && !d.headOnlyRender && !d.drawPlayer.dead &&
        d.drawPlayer.GetModPlayer<Ascension>().Active;
    protected override void Draw(ref PlayerDrawSet d){
        Player p=d.drawPlayer;
        var a=p.GetModPlayer<Ascension>();
        if(a.LocalScene){
            FieldProjection.Place(ref d,true);
            return;
        }
        int rank=a.Tier;
        float t=(a.Time-.405f)*280;
        if(t<=0||t>=88)return;
        float light=ZenithMotion.Ease(t/12f)*(1-ZenithMotion.Ease((t-58)/30f));
        if(light<=.001f || rank<=0)return;
        var center=(d.Position+p.Size*.5f-Main.screenPosition).Floor();
        var batch=d.DrawDataCache;
        Color hue=rank switch {
            1=>new Color(246,164,95),2=>p.GetModPlayer<ZenithPlayer>().BloodHead?new Color(255,87,106):new Color(166,123,245),
            3=>new Color(176,114,247),4=>new Color(255,207,124),
            5=>new Color(253,192,82),6=>new Color(92,254,180),_=>new Color(134,237,248)
        };
        void Pixel(Vector2 local,float x,float y,float angle,Color color){
            local.Y*=p.gravDir;
            batch.Add(new DrawData(TextureAssets.MagicPixel.Value,(center+local).Floor(),new Rectangle(0,0,1,1),
                color*light,angle*p.gravDir,new Vector2(.5f),new Vector2(x,y),SpriteEffects.None,0));
        }
        float lift=ZenithMotion.Ease((t-8)/48f);
        float seam=27-56*lift;
        for(int i=0;i<12;i++){
            float q=((t+i*7)%48)/48f;
            float x=(i%2==0?-1:1)*(13+(i*13)%16)*(1-.35f*q);
            float y=30-64*q;
            Pixel(new Vector2(x,y),2,2+(i%3),0,hue*(.76f*MathF.Sin(q*MathF.PI)));
        }
        if(t<56){
            float span=18*MathF.Sin(MathF.PI*lift);
            Pixel(new Vector2(0,seam),2*span,2,0,hue*.56f);
            Pixel(new Vector2(-span,seam),3,4,0,Color.White*.8f);
            Pixel(new Vector2(span,seam),3,4,0,Color.White*.8f);
        }
        float grow=ZenithMotion.Ease((t-12)/40f);
        // The single approved formation is already under the HUD.
        // Avoid drawing an unrelated second ring on the wearer.
        if(rank==5)return;
        int arcs=Math.Clamp(rank,1,3);
        for(int i=0;i<arcs;i++)for(int k=0;k<12;k++){
            float u=k/12f;
            float theta=MathHelper.TwoPi*(i+u*(.12f+.88f*grow))/arcs+.35f*(1-grow);
            Vector2 v=theta.ToRotationVector2();
            float radius=31+(1-grow)*12;
            float fade=.4f;
            Pixel(new Vector2(0,-7)+v*radius,Math.Max(1f,MathHelper.TwoPi*radius/(arcs*12)*grow),k==11?3:1,
                theta+MathHelper.PiOver2,(k==11?Color.White:hue)*(fade*(.36f+.48f*grow)));
        }
    }
}
