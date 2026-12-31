using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;

namespace ProjectZenith.Common;

public sealed partial class DuelHud {
    internal static bool ShowVeil(bool bounded,bool member,bool alive,bool map)=>bounded&&member&&alive&&!map;
    private static bool Enclosed()=>ShowVeil(DuelField.Bounded,DuelField.Member(Main.myPlayer),
        Main.LocalPlayer.active&&!Main.LocalPlayer.dead&&!Main.LocalPlayer.ghost,Main.mapFullscreen);

    // Normal play draws after world sprites but before inventory, bars and
    // chat. Preserve the world boundary as well when the HUD is hidden.
    public override void PostDrawTiles(){
        if(Main.dedServ||Main.gameMenu||Main.mapFullscreen||!DuelField.Running||!DuelField.Walls)return;
        bool battle=DuelField.Fighting||DuelField.Closing;
        if(battle?(!DuelField.Closing&&!Main.hideUI||!Enclosed()):(!DuelField.Member(Main.myPlayer)&&!DuelField.Nearby(Main.LocalPlayer)))return;
        var b=Main.spriteBatch;
        b.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,DepthStencilState.None,
            RasterizerState.CullNone,null,Main.GameViewMatrix.TransformationMatrix);
        try{RenderField(b,battle);}finally{b.End();}
    }
    private static bool Curtain(){
        if(Enclosed())RenderField(Main.spriteBatch,true);
        return true;
    }
    private static void RenderField(SpriteBatch b,bool battle){
        var vp=b.GraphicsDevice.Viewport;
        var inverse=Matrix.Invert(Main.GameViewMatrix.TransformationMatrix);
        Vector2 a=Vector2.Transform(Vector2.Zero,inverse),z=Vector2.Transform(new Vector2(vp.Width,vp.Height),inverse);
        Vector2 lt=Vector2.Min(a,z),span=Vector2.Max(a,z)-lt;
        var view=new Rectangle((int)MathF.Floor(lt.X)-2,(int)MathF.Floor(lt.Y)-2,(int)MathF.Ceiling(span.X)+5,(int)MathF.Ceiling(span.Y)+5);
        int dx=-(int)Main.screenPosition.X,dy=-(int)Main.screenPosition.Y;
        var box=DuelField.Bounds;
        box.Offset(dx,dy);
        if(battle)Border(b,box,view,Hue(DuelField.Stage),Main.GameUpdateCount);
        if(!battle||DuelField.Goal<DuelField.Radius){
            var target=DuelField.Box(DuelField.Centre,DuelField.Goal);
            target.Offset(dx,dy);
            Dotted(b,target,view,battle?gold:Hue(DuelField.Stage));
        }
    }
    // The four strips partition the complement even with the entire
    // arena offscreen. The two side strips never double-paint the corners.
    internal static Rectangle Outside(Rectangle box,Rectangle view,int part){
        int top=Math.Clamp(box.Top,view.Top,view.Bottom),bottom=Math.Clamp(box.Bottom,view.Top,view.Bottom);
        int left=Math.Clamp(box.Left,view.Left,view.Right),right=Math.Clamp(box.Right,view.Left,view.Right);
        return part switch {
            0=>new(view.Left,view.Top,view.Width,top-view.Top),
            1=>new(view.Left,bottom,view.Width,view.Bottom-bottom),
            2=>new(view.Left,top,left-view.Left,bottom-top),
            _=>new(right,top,view.Right-right,bottom-top)
        };
    }
    // An integral, tile-periodic offset. No elapsed-frame accumulators,
    // so changing zoom, hiding the UI or contracting the arena cannot reset it.
    internal static int Drift(uint tick,int ticksPerPixel,int period)=>
        (int)(tick/(uint)ticksPerPixel%(uint)period);

    private static void SkyLayer(SpriteBatch b,Texture2D tile,Rectangle box,Rectangle view,
        int dx,int dy,Color tint){
        var anchor=box.Center;
        anchor.X+=dx;anchor.Y+=dy;
        for(int i=0;i<4;i++){
            var area=Outside(box,view,i);
            if(area.Width<=0||area.Height<=0)continue;
            int x0=anchor.X+(int)MathF.Floor((area.X-anchor.X)/(float)tile.Width)*tile.Width;
            int y0=anchor.Y+(int)MathF.Floor((area.Y-anchor.Y)/(float)tile.Height)*tile.Height;
            for(int y=y0;y<area.Bottom;y+=tile.Height)for(int x=x0;x<area.Right;x+=tile.Width){
                var to=Rectangle.Intersect(area,new Rectangle(x,y,tile.Width,tile.Height));
                b.Draw(tile,to,new Rectangle(to.X-x,to.Y-y,to.Width,to.Height),tint);
            }
        }
    }
    // Draw the *exterior* of a rounded rectangle in eight disjoint pieces.
    // Every straight edge samples the axis of the matching quadrant.
    internal static (Rectangle dest,Rectangle src,SpriteEffects flip) GlowPart(Rectangle box,int n,int i){
        const SpriteEffects h=SpriteEffects.FlipHorizontally,v=SpriteEffects.FlipVertically;
        bool left=(i&1)==0,top=i<6;
        int l=box.Left-n,t=box.Top-n;
        return i switch{
            0=>(new(box.X,t,box.Width,n),new(0,0,1,n),v),
            1=>(new(box.X,box.Bottom,box.Width,n),new(0,0,1,n),SpriteEffects.None),
            2=>(new(l,box.Y,n,box.Height),new(0,0,n,1),h),
            3=>(new(box.Right,box.Y,n,box.Height),new(0,0,n,1),SpriteEffects.None),
            _=>(new(left?l:box.Right,top?t:box.Bottom,n,n),new(0,0,n,n),
                (left?h:SpriteEffects.None)|(top?v:SpriteEffects.None))
        };
    }
    private static void Border(SpriteBatch b,Rectangle box,Rectangle view,Color hue,uint tick){
        if(box.Contains(view))return;
        var sky=Image("Veil");
        var chart=Image("Chart");
        var sparks=Image("Sparks");
        var aura=Image("Corona");
        float phase=tick%3600*MathHelper.TwoPi/3600;
        float breath=.5f+.5f*MathF.Sin(phase*10);
        float shimmer=.5f+.5f*MathF.Cos(phase*17);
        SkyLayer(b,sky,box,view,Drift(tick,10,sky.Width),-Drift(tick,20,sky.Height),Color.White);
        SkyLayer(b,chart,box,view,-Drift(tick,40,chart.Width),0,Color.White*(.78f+.20f*breath));
        SkyLayer(b,sparks,box,view,Drift(tick,6,sparks.Width),-Drift(tick,8,sparks.Height),
            new Color(189,229,255)*(.12f+.49f*shimmer));
        SkyLayer(b,sparks,box,view,-177-Drift(tick,12,sparks.Width),129-Drift(tick,6,sparks.Height),
            new Color(239,198,255)*(.10f+.32f*(1-shimmer)));
        // Additive light in the existing premultiplied world batch. Neither
        // its color nor its opacity exposes the background outside the arena.
        Color light=Color.Lerp(Color.White,hue,.14f)*(.61f+.14f*breath);
        light.A=0;
        for(int i=0;i<8;i++){
            var (dest,src,flip)=GlowPart(box,aura.Width,i);
            if(dest.Intersects(view))b.Draw(aura,dest,src,light,0,Vector2.Zero,flip,0);
        }
        var edging=Image("Seal");
        var node=Image("Keystone");
        float pulse=.5f+.5f*MathF.Cos(phase*26);
        Color tint=Color.Lerp(Color.White,hue,.095f+.07f*pulse);
        var limit=view;
        limit.Inflate(86,86);
        // Row zero touches the safe area. The first 16 pixels cover the
        // exact grappling cell. The gem fringe always points outwards.
        void Rail(int x,int y,int dx,int dy,int length,float angle){
            for(int i=0;i<length;i+=edging.Width){
                int w=Math.Min(length-i,edging.Width);
                int u=x+dx*i,v=y+dy*i;
                if(!limit.Contains(u+dx*(w/2),v+dy*(w/2)))continue;
                b.Draw(edging,new Vector2(u,v),new Rectangle(0,0,w,edging.Height),tint,angle,Vector2.Zero,1,SpriteEffects.None,0);
            }
        }
        Rail(box.Right,box.Top,-1,0,box.Width,MathHelper.Pi);
        Rail(box.Left,box.Bottom,1,0,box.Width,0);
        Rail(box.Left,box.Top,0,1,box.Height,MathHelper.PiOver2);
        Rail(box.Right,box.Bottom,0,-1,box.Height,-MathHelper.PiOver2);
        for(int i=0;i<4;i++){
            int x=i%2==0?box.Left-8:box.Right+8,y=i<2?box.Top-8:box.Bottom+8;
            if(limit.Contains(x,y))b.Draw(node,new Vector2(x-26,y-26),tint);
        }
    }
    private static void Dotted(SpriteBatch b,Rectangle target,Rectangle view,Color c){
        void Dash(int x,int y,int w,int h){
            var r=new Rectangle(x,y,w,h);
            if(view.Intersects(r))b.Draw(TextureAssets.MagicPixel.Value,r,c*.82f);
        }
        for(int x=target.Left;x<target.Right;x+=16){
            Dash(x+4,target.Top-9,8,2);Dash(x+4,target.Bottom+7,8,2);
        }
        for(int y=target.Top;y<target.Bottom;y+=16){
            Dash(target.Left-9,y+4,2,8);Dash(target.Right+7,y+4,2,8);
        }
    }
}
