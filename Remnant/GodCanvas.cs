using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;
namespace ProjectZenith.Common;

// One native 2x2 grid for body, rays, arc tips and foreground. Camera zoom
// never changes the simulation. Render in a separate pass, outside world batches.
public sealed class GodCanvas:ModSystem {
    private static readonly List<GodStrike> foreground=new();
    private static SpriteBatch painter;
    private static BasicEffect ribbon;
    private static RenderTarget2D scene;
    private static Vector2 start;
    private static uint battle;
    internal static bool Presented {get;private set;}
    public override void Load(){if(!Main.dedServ)Main.OnPreDraw+=Prepare;}
    public override void Unload(){
        if(!Main.dedServ)Main.OnPreDraw-=Prepare;
        if(painter!=null)Main.QueueMainThreadAction(Release);
    }
    private static void Release(){
        ribbon?.Dispose();ribbon=null;scene?.Dispose();painter?.Dispose();scene=null;painter=null;battle=0;Presented=false;
    }
    private static void Prepare(GameTime time){
        Presented=false;battle=0;
        var a=ZenithGod.Active;
        if(a==null||Main.gameMenu){if(painter!=null)Release();return;}
        if(!a.Live||!DuelField.LocalEntrant||Main.mapFullscreen||a.Move==GodMove.Arrival)return;
        Compose(Main.instance.GraphicsDevice,a);
    }
    internal static void Compose(GraphicsDevice g,ZenithGod a){
        var half=new Vector2(Main.screenWidth,Main.screenHeight)*.5f;
        int w=1984,h=1408;
        if(!DuelField.Bounded){
            var viewportHalf=half/Vector2.Max(Main.GameViewMatrix.Zoom,new Vector2(.25f));
            w=System.Math.Clamp((((int)viewportHalf.X+255)/64)*64,w,4096);
            h=System.Math.Clamp((((int)viewportHalf.Y+255)/64)*64,h,4096);
        }
        if(scene!=null&&(scene.IsDisposed||scene.GraphicsDevice!=g||scene.Width<w||scene.Height<h))Release();
        scene??=new RenderTarget2D(g,w,h,false,SurfaceFormat.Color,DepthFormat.None,0,RenderTargetUsage.PreserveContents);
        painter??=new SpriteBatch(g);
        start=GodArt.Snap((DuelField.Bounded?a.Hub:Main.screenPosition+half)-new Vector2(scene.Width,scene.Height));
        var old=g.GetRenderTargets();var viewport=g.Viewport;var scissor=g.ScissorRectangle;
        var blend=g.BlendState;var depth=g.DepthStencilState;var raster=g.RasterizerState;var sampling=g.SamplerStates[0];
        try{
            g.SetRenderTarget(scene);g.Clear(Color.Transparent);
            painter.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,DepthStencilState.None,
                RasterizerState.CullNone,null,Matrix.CreateScale(.5f,.5f,1f));
            // Partition in slot order; wells and traces stay behind the actor.
            foreach(var q in Main.ActiveProjectiles){
                if(q.ModProjectile is not GodStrike s||!s.Belongs(a))continue;
                if(s.Style is GodShot.Well or GodShot.Trace)s.Paint(painter,start,a);
                else foreground.Add(s);
            }
            GodArt.Draw(painter,a,start);
            foreach(var s in foreground)s.Paint(painter,start,a);
            painter.End();
            foreach(var edge in foreground){
                if(!edge.HasWave(a)&&!edge.Priming(a))continue;
                ribbon??=new BasicEffect(g){VertexColorEnabled=true,TextureEnabled=false,
                    Projection=Matrix.CreateOrthographicOffCenter(0,scene.Width,scene.Height,0,0,1)};
                g.BlendState=BlendState.AlphaBlend;g.RasterizerState=RasterizerState.CullNone;
                edge.Ribbon(g,ribbon,start,a);
            }
            battle=a.Battle;
        }finally{
            foreground.Clear();
            g.SetRenderTargets(old);g.Viewport=viewport;g.ScissorRectangle=scissor;
            g.BlendState=blend;g.DepthStencilState=depth;g.RasterizerState=raster;g.SamplerStates[0]=sampling;
        }
    }
    internal static void Present(SpriteBatch batch){
        if(scene==null||battle==0||ZenithGod.Active?.Battle!=battle)return;
        batch.Draw(scene,GodArt.Snap(start-Main.screenPosition),null,Color.White,0,Vector2.Zero,2,SpriteEffects.None,0);
        Presented=true;
    }
}