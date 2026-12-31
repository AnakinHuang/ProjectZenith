using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;
namespace ProjectZenith.Common;

// Sample the pose, rotated holdout, bolts and prism caps on the same world lattice.
// Each input frame is isolated before expansion (no neighbouring frame or palette bleed).
public sealed class RiteCanvas:ModSystem {
    private static readonly Dictionary<(Texture2D,Rectangle),Texture2D> art=new();
    private static RenderTarget2D target;
    private static SpriteBatch pen;
    private static Vector2 start;
    private static TrialAvatar actor;
    private static bool shown;
    internal static bool Shows(TrialAvatar a)=>shown&&actor==a;
    public override void Load(){if(!Main.dedServ)Main.OnPreDraw+=Prepare;}
    public override void Unload(){
        if(!Main.dedServ)Main.OnPreDraw-=Prepare;
        if(pen!=null||art.Count!=0)Main.QueueMainThreadAction(Release);
    }
    private static void Release(){
        foreach(var t in art.Values)t?.Dispose();
        art.Clear();pen?.Dispose();pen=null;target?.Dispose();target=null;actor=null;shown=false;
    }
    private static void Prepare(GameTime _){
        shown=false;actor=null;
        if(Main.gameMenu||!DuelField.Fighting||(uint)DuelField.Boss>=Main.maxNPCs||
            Main.npc[DuelField.Boss].ModNPC is not TrialAvatar a||
            !a.NPC.active){
            if(pen!=null)Release();
            return;
        }
        // Keep the target allocated between dashes without changing I–VI's
        // regular idle layer. Sample a charge and all of its ghosts together.
        if(!Main.mapFullscreen&&(a.Clock<78||a.Dash||a.InRite||a.Recovering||a.Stage==7||Bolts(a)))
            Compose(Main.instance.GraphicsDevice,a);
    }
    private static bool Match(Projectile q,TrialAvatar a)=>q.ModProjectile is TrialBlade&&
        (int)q.ai[0]==a.NPC.whoAmI&&TrialShot.Sampled(q,a);
    private static bool Bolts(TrialAvatar a){
        foreach(var q in Main.ActiveProjectiles)if(Match(q,a))return true;
        return false;
    }
    internal static void Compose(GraphicsDevice g,TrialAvatar a){
        var half=new Vector2(Main.screenWidth,Main.screenHeight)*.5f;
        var view=half/Main.GameViewMatrix.Zoom;
        int w=Math.Clamp((int)MathF.Ceiling(view.X)+192,256,4096);
        int h=Math.Clamp((int)MathF.Ceiling(view.Y)+192,256,4096);
        if(target!=null&&(target.IsDisposed||target.GraphicsDevice!=g||target.Width<w||target.Height<h))Release();
        target??=new RenderTarget2D(g,w,h,false,SurfaceFormat.Color,DepthFormat.None,0,RenderTargetUsage.PreserveContents);
        pen??=new SpriteBatch(g);
        start=GodArt.Snap(Main.screenPosition+half-new Vector2(target.Width,target.Height));
        Vector2 offset=Main.screenPosition-start;
        var matrix=Matrix.CreateTranslation(offset.X,offset.Y,0)*Matrix.CreateScale(.5f,.5f,1);
        var old=g.GetRenderTargets();var vp=g.Viewport;var sc=g.ScissorRectangle;
        var blend=g.BlendState;var depth=g.DepthStencilState;var raster=g.RasterizerState;var sample=g.SamplerStates[0];
        try{
            g.SetRenderTarget(target);g.Clear(Color.Transparent);
            pen.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,DepthStencilState.None,
                RasterizerState.CullNone,null,matrix);
            RiteArt.Draw(pen,a,Main.screenPosition);
            foreach(var q in Main.ActiveProjectiles)if(Match(q,a))RiteArt.Blade(q,a,pen);
            pen.End();actor=a;
        }finally{
            g.SetRenderTargets(old);g.Viewport=vp;g.ScissorRectangle=sc;
            g.BlendState=blend;g.DepthStencilState=depth;g.RasterizerState=raster;g.SamplerStates[0]=sample;
        }
    }
    public override void PostDrawTiles(){
        if(actor==null||!actor.NPC.active||actor.NPC.whoAmI!=DuelField.Boss||Main.mapFullscreen)return;
        var b=Main.spriteBatch;
        b.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,DepthStencilState.None,
            RasterizerState.CullNone,null,Main.GameViewMatrix.TransformationMatrix);
        Present(b);b.End();
    }
    internal static void Present(SpriteBatch b){
        b.Draw(target,GodArt.Snap(start-Main.screenPosition),null,Color.White,0,Vector2.Zero,2,SpriteEffects.None,0);
        shown=true;
    }
    // Expand only oversized pixel art, keeping a resource pack's high resolution frames intact.
    internal static Texture2D Detail(Texture2D asset,Rectangle frame){
        if(frame.Width>128||frame.Height>128||asset.Format!=SurfaceFormat.Color)return null;
        if(art.TryGetValue((asset,frame),out var old))return old;
        int w=frame.Width,h=frame.Height;
        Color[] data=new Color[w*h];
        asset.GetData(0,frame,data,0,data.Length);
        bool paired=w%2==0&&h%2==0;
        for(int i=0;i<data.Length&&paired;i++)
            paired=data[i]==data[(i/w&~1)*w+(i%w&~1)];
        if(paired){
            for(int y=0;y<h/2;y++)for(int x=0;x<w/2;x++)data[y*w/2+x]=data[2*y*w+2*x];
            w/=2;h/=2;
        }
        do{data=Expand(data,w,h);w*=2;h*=2;}while(Math.Max(w,h)<128);
        var result=new Texture2D(asset.GraphicsDevice,w,h);result.SetData(data);
        art[(asset,frame)]=result;return result;
    }
    // Scale2x chooses an existing neighbour only at a corner shared by two edges.
    internal static Color[] Expand(Color[] data,int w,int h){
        var next=new Color[4*w*h];
        for(int y=0;y<h;y++)for(int x=0;x<w;x++){
            int i=y*w+x,o=4*y*w+2*x;
            var c=data[i];var up=y>0?data[i-w]:c;var down=y+1<h?data[i+w]:c;
            var left=x>0?data[i-1]:c;var right=x+1<w?data[i+1]:c;
            bool edge=up!=down&&left!=right;
            next[o]=edge&&left==up?up:c;next[o+1]=edge&&up==right?up:c;
            next[o+2*w]=edge&&left==down?down:c;next[o+2*w+1]=edge&&down==right?down:c;
        }
        return next;
    }
}
