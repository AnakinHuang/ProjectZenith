using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.UI;
namespace ProjectZenith.Common;

// Runs below the HUD. No scene filter, zoom, camera or input state is changed.
public sealed class AscentTheatre : ModSystem
{
    private readonly Ceremony scene=new();
    private AscentCanvas canvas;
    private Texture2D surface;
    private int last=-1;
    private int lastStyle,lastSource;
    private bool lastHidden;
    private float lastWings;
    public override void Unload(){
        var retired=surface;
        surface=null;canvas=null;last=-1;
        if(retired!=null)Main.QueueMainThreadAction(()=>retired.Dispose());
    }
    public override void UpdateUI(GameTime time){
        if(!Main.gameMenu&&!Main.dedServ&&Main.playerInventory&&Main.LocalPlayer.active)
            Main.LocalPlayer.GetModPlayer<Ascension>().ObserveInventory();
    }
    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers){
        if(Main.gameMenu||Main.hideUI||Main.dedServ||!Main.LocalPlayer.active)return;
        var a=Main.LocalPlayer.GetModPlayer<Ascension>();
        if(a.Active && a.Fullscreen)
            layers.Insert(0,new LegacyGameInterfaceLayer("ProjectZenith: Ascent",Show,InterfaceScaleType.None));
    }
    private bool Show(){
        var player=Main.LocalPlayer;
        var a=player.GetModPlayer<Ascension>();
        var opt=ModContent.GetInstance<VortexDisplay>();
        var op=OpacityLink.Back;
        if(!a.Active || !a.Fullscreen || Main.gameMenu || Main.mapFullscreen || Main.playerInventory || player.dead ||
           opt.DisableEffects||opt.StageAnimation==AscensionPlayback.Off)return true;
        var z=player.GetModPlayer<ZenithPlayer>();
        int rank=a.Tier;
        if(!z.Full || rank<1)return true;
        float t=a.Time;
        var device=Main.instance.GraphicsDevice;
        canvas??=AscentCanvas.Open(()=>Mod.GetFileBytes("Art/AscentStage.bin"));
        if(surface==null||surface.IsDisposed||surface.GraphicsDevice!=device){
            surface?.Dispose();
            surface=new Texture2D(device,AscentCanvas.Width,AscentCanvas.Height);
            last=-1;
        }
        bool hidden=opt.HideApparition||z.Hidden;
        if(a.Frame!=last||a.Style!=lastStyle||a.SourceStyle!=lastSource||lastHidden!=hidden||lastWings!=op.Wings){
            scene.Compose(rank,a.Style,a.SourceStyle,t,hidden,op.Wings);
            canvas.Paint(scene);
            surface.SetData(canvas.Pixels);
            last=a.Frame;lastStyle=a.Style;lastSource=a.SourceStyle;lastHidden=hidden;lastWings=op.Wings;
        }
        int screenW=Main.screenWidth,screenH=Main.screenHeight;
        float fit=Math.Min(screenW/(float)AscentCanvas.Width,screenH/(float)AscentCanvas.Height);
        int w=(int)MathF.Round(fit*AscentCanvas.Width),h=(int)MathF.Round(fit*AscentCanvas.Height);
        Rectangle area=new((screenW-w)/2,(screenH-h)/2,w,h);
        Vector2 origin=new(area.X,area.Y);
        float scale=fit*AscentCanvas.Unit;
        float fade=Step(t);
        var sb=Main.spriteBatch;
        sb.End();
        try{
            sb.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,
                DepthStencilState.None,RasterizerState.CullNone);
            sb.Draw(TextureAssets.MagicPixel.Value,new Rectangle(0,0,screenW,screenH),new Color(4,8,18)*(.89f*fade));
            sb.Draw(surface,area,Color.White*fade);
        }finally{
            sb.End();
            sb.Begin();
        }
        if(fade>.03f){
            string label=Language.GetTextValue("Mods.ProjectZenith.Cinema.Scene"+a.Style);
            float size=Math.Clamp(scale*.42f,.52f,2.1f);
            size=Math.Min(size,138*scale/Math.Max(1,FontAssets.MouseText.Value.MeasureString(label).X));
            Utils.DrawBorderString(sb,label,origin+new Vector2(256,236)*scale,new Color(255,235,190)*fade,size,.5f,.5f);
        }
        return true;
    }
    private static float Step(float t)=>Ceremony.Step(0,.092f,t)*(1-Ceremony.Step(.86f,1,t));
}
