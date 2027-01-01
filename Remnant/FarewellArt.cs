using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

public sealed partial class ZenithFarewell {
    private const string Root="Remnant/Sanctum/Farewell/";
    private readonly record struct Region(byte Page,Rectangle Area);
    private readonly record struct DrawPart(ushort Tile,short X,short Y,ushort Width,ushort Height,byte Opacity,byte Layer,byte Track,byte Variant);
    private static Region[] regions;
    private static DrawPart[][] frames;
    private static TexturePages.Timeline sheets;
    internal static void Prepare(byte[] stream,Func<int,Texture2D> image){
        using var r=new BinaryReader(new MemoryStream(stream,false));
        if(r.ReadUInt32()!=0x33425A50||r.ReadUInt16()!=Win||r.ReadUInt16()!=Loss||r.ReadUInt16()!=Short||r.ReadUInt16()!=2)
            throw new InvalidDataException("Zenith farewell timeline");
        var atlas=new TexturePages.Timeline(r.ReadUInt16(),(Win+Loss+Short)/2,image);var table=new Region[r.ReadUInt16()];
        if(r.ReadUInt16()!=14)throw new InvalidDataException("Zenith farewell cadence");
        for(int i=0;i<table.Length;i++){
            int index=r.ReadByte();
            var region=new Rectangle(r.ReadUInt16(),r.ReadUInt16(),r.ReadUInt16(),r.ReadUInt16());
            atlas.Check(index,region);
            table[i]=new Region((byte)index,region);
        }
        var all=new DrawPart[(Win+Loss+Short)/2][];
        for(int j=0;j<all.Length;j++){
            var parts=all[j]=new DrawPart[r.ReadUInt16()];
            for(int i=0;i<parts.Length;i++){
                parts[i]=new DrawPart(r.ReadUInt16(),r.ReadInt16(),r.ReadInt16(),r.ReadUInt16(),r.ReadUInt16(),r.ReadByte(),r.ReadByte(),r.ReadByte(),r.ReadByte());
                if(parts[i].Tile>=table.Length||parts[i].Layer>11||(parts[i].Variant&7)>4||(parts[i].Variant>>3)>5)throw new InvalidDataException("Zenith farewell sprite");
                atlas.Mark(j,table[parts[i].Tile].Page);
            }
        }
        if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Zenith farewell trailing bytes");
        sheets=atlas;regions=table;frames=all;
    }
    private static RenderTarget2D canvas,face;
    private static SpriteBatch painter;
    private static bool fresh,hasFace,ready;
    private static Rectangle viewport;
    public override void Load(){
        if(!Main.dedServ)Main.OnPreDraw+=BeforeWorld;
    }
    internal static void Release(){
        painter?.Dispose();painter=null;
        canvas?.Dispose();face?.Dispose();canvas=face=null;
        hasFace=ready=false;fresh=true;
    }
    public override void Unload(){
        if(!Main.dedServ)Main.OnPreDraw-=BeforeWorld;
        sheets=null;regions=null;frames=null;ClearWorld();
        if(painter!=null)Main.QueueMainThreadAction(Release);
    }
    private static float Ease(int a,int b,int t){
        float s=MathHelper.Clamp((t-a)/(float)(b-a),0,1);return s*s*(3-2*s);
    }
    public override void ModifyScreenPosition(){
        if(!Visible())return;
        if(Audience){
            var center=(SceneFoot-new Vector2(0,175)+goal)*.5f;
            // Keep the receiving hand in view as well as the departing figure.
            float half=Main.screenWidth*.5f/Math.Max(1,Main.GameViewMatrix.Zoom.X);
            float reach=Math.Max(0,half-70);
            center.X=Math.Clamp(DuelMember.FrameX(center.X,SceneFoot.X,256),goal.X-reach,goal.X+reach);
            var view=center-new Vector2(Main.screenWidth,Main.screenHeight)*.5f;
            float amount=Ease(0,18,age);
            if(cue.Cut==FarewellCut.Victory)amount*=1-Ease(553,650,age);
            else amount*=1-Ease(Length(cue.Cut)-40,Length(cue.Cut)-2,age);
            Main.screenPosition=Vector2.Lerp(Main.screenPosition,view,amount).Floor();return;
        }
        if(ModContent.GetInstance<VortexDisplay>().DisableEffects||
            Vector2.DistanceSquared(cue.Foot,Main.LocalPlayer.Center)>740*740)return;
        var focus=Vector2.Lerp(cue.Foot,goal,.33f);
        var to=focus-new Vector2(Main.screenWidth*.5f,Main.screenHeight*.5f+156);
        int end=Length(cue.Cut);
        var weight=Ease(0,54,age)*(1-Ease(end-86,end-2,age));
        Main.screenPosition=Vector2.Lerp(Main.screenPosition,to,weight).Floor();
    }
    private static Rectangle Screen(GraphicsDevice graphics){
        Matrix inv=Matrix.Invert(Main.GameViewMatrix.TransformationMatrix);
        var from=Vector2.Transform(Vector2.Zero,inv);
        var to=Vector2.Transform(new Vector2(Main.screenWidth,Main.screenHeight),inv);
        var lt=Vector2.Min(from,to);var span=Vector2.Max(from,to)-lt;
        return new Rectangle((int)MathF.Floor(lt.X)-1,(int)MathF.Floor(lt.Y)-1,
            (int)MathF.Ceiling(span.X*.5f)*2+4,(int)MathF.Ceiling(span.Y*.5f)*2+4);
    }
    private void BeforeWorld(GameTime clock){
        ready=false;
        if(!Visible()||WaitForSample){if(!running&&painter!=null)Release();return;}
        var g=Main.instance.GraphicsDevice;
        if(sheets==null)Prepare(Mod.GetFileBytes(Root+"Fall.bin"),
            TexturePages.Ending);
        viewport=Screen(g);
        Vector2 start=Main.screenPosition+new Vector2(viewport.Left,viewport.Top);
        Compose(g,cue.Cut,age,side,viewport.Width/2,viewport.Height/2,ModContent.GetInstance<VortexDisplay>().DisableEffects,
            cue.Blood,cue.Day,(SceneFoot-start)*.5f,(goal-start)*.5f,cue.Wings,ModContent.GetInstance<VortexDisplay>().HelmetVisor);
    }
    private static void BeginBatch()=>painter.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,
        SamplerState.PointClamp,DepthStencilState.None,RasterizerState.CullNone);
    // Replay copied texture regions only. No dye shaders, world particles,
    // second player render, death change or queued access to a live inventory.
    private static void Portrait(GraphicsDevice g){
        fresh=false;hasFace=false;
        if(portrait==null)return;
        face??=NewTarget(g,40,54);
        g.SetRenderTarget(face);g.Clear(Color.Transparent);
        BeginBatch();
        foreach(var part in portrait){
            var texture=TexturePages.Resolve(part.texture);
            if(texture==null||texture.IsDisposed||texture.GraphicsDevice!=g)continue;
            var pos=new Vector2(20,27)+part.position;
            var tint=Color.Lerp(part.color,Color.White*(part.color.A/255f),.58f);
            painter.Draw(texture,pos,part.sourceRect,tint,part.rotation,part.origin,part.scale,part.effect,0);
            hasFace=true;
        }
        painter.End();
    }
    private static void Dissolve(Rectangle target,float alpha,int tick,bool quick,int direction,bool inner=false){
        float fade=quick?Ease(4,78,tick):Ease(239,295,tick);
        int mirror=facing==direction?-1:1;
        var tint=Color.Lerp(Color.White,new Color(149,249,255),.1f+fade*.82f);
        // Break the contour up by logical pixel, rising from boots to hair.
        for(int x=0;x<face.Width;x++){
            if(inner&&(x<13||x>=27))continue;
            int height=fade==0?face.Height:Math.Clamp((int)MathF.Round(face.Height*(1-fade)+((x*37^x*x*3)%7-3)),0,face.Height);
            int top=inner?Math.Abs(x-20)>5?19:10:0;
            if(height<=top)continue;
            int dx=target.Center.X-20+(mirror==1?x:39-x);
            painter.Draw(face,new Rectangle(dx,target.Y+top,1,height-top),new Rectangle(x,top,1,height-top),(inner?new Color(145,241,255):tint)*alpha);
            if(fade>0&&height<face.Height)
                painter.Draw(face,new Rectangle(dx,target.Y+height-1,1,1),new Rectangle(x,height-1,1,1),Color.White*alpha);
        }
    }
    internal static bool Match(byte form,bool blood,bool day)=>form switch {
        0=>true,1=>!blood,2=>blood,3=>day,4=>!day,_=>false
    };
    private static int Round(float n)=>(int)MathF.Floor(n+.5f);
    internal static void Compose(GraphicsDevice g,FarewellCut cut,int tick,int direction,int w,int h,
        bool quiet,bool blood,bool day,Vector2 focus,Vector2 target,bool wings=false,VisorStyle visor=VisorStyle.SpireGold){
        ready=false;
        if(tick<0||tick>=Length(cut)||frames==null)return;
        w=Math.Clamp(w,1,4096);h=Math.Clamp(h,1,4096);
        if(painter!=null&&(painter.GraphicsDevice!=g||canvas.IsDisposed||face?.IsDisposed==true))Release();
        painter??=new SpriteBatch(g);
        if(canvas==null||canvas.Width!=w||canvas.Height!=h){
            canvas?.Dispose();canvas=NewTarget(g,w,h);
        }
        int frame=(tick+(cut==FarewellCut.Victory?0:cut==FarewellCut.Armour?Win:Win+Loss))/2;
        int ox=Round(focus.X),oy=Round(focus.Y);
        int dx=Round(target.X)-ox-112*direction,dy=Round(target.Y)-oy+12;
        float ex=MathF.Max(1,(Math.Max(ox,w-ox)+35)/268f);
        float ey=MathF.Max(1,(Math.Max(oy-80,h-oy+80)+35)/214f);
        sheets.Bind(frame);
        var old=g.GetRenderTargets();var port=g.Viewport;var scissor=g.ScissorRectangle;
        var blend=g.BlendState;var depth=g.DepthStencilState;var raster=g.RasterizerState;var sampling=g.SamplerStates[0];
        try{
            if(fresh)Portrait(g);
            g.SetRenderTarget(canvas);g.Clear(Color.Transparent);
            BeginBatch();
            foreach(var q in frames[frame]){
                int style=q.Variant>>3;
                if(style!=0&&style!=(int)visor+1||q.Layer==11&&(!wings||cut!=FarewellCut.Armour))continue;
                if(!Match((byte)(q.Variant&7),blood,day)||quiet&&q.Layer is 1 or 2 or 5 or 7)continue;
                Region reg=regions[q.Tile];
                bool sky=q.Layer is 0 or 1 or 7;
                bool mirror=direction<0&&!sky;
                float alpha=q.Opacity/255f;
                int x=ox+(mirror?-q.X-q.Width:q.X)+Round(dx*q.Track/255f);
                int y=oy+q.Y+Round(dy*q.Track/255f);
                var rect=new Rectangle(x,y,q.Width,q.Height);
                if(sky){
                    float sx=w/512f,sy=h/288f;
                    rect=new Rectangle(Round((q.X+256)*sx),Round((q.Y+234)*sy),
                        Math.Max(1,Round(q.Width*sx)),Math.Max(1,Round(q.Height*sy)));
                    if(q.Layer==0){
                        // Round shared band boundaries once. Summing rounded strip
                        // heights produces hairline seams on odd-sized viewports.
                        int y1=Round((q.Y+234+q.Height)*sy);
                        if(y1<=rect.Y)continue;
                        rect.Height=y1-rect.Y;
                        alpha*=quiet?.29f:.86f;
                    }
                }
                if(q.Layer==9&&(w>512||h>288)){
                    // Extend trajectories, never the blades themselves.
                    Vector2 drift=rect.Center.ToVector2()-new Vector2(ox,oy-80);
                    float k=MathHelper.Clamp((drift.Length()-67)/180f,0,1);
                    rect.X+=Round(drift.X*k*(ex-1));rect.Y+=Round(drift.Y*k*(ey-1));
                }
                if(q.Layer==10&&hasFace){
                    // At the final peel keep only the inner silhouette. Replaying
                    // the whole frozen outfit here would bring back the horns.
                    if(cut==FarewellCut.Armour&&tick>=218){
                        Dissolve(rect,alpha,tick&~1,false,direction,true);
                        continue;
                    }
                    Dissolve(rect,alpha,tick&~1,cut==FarewellCut.Direct,direction);continue;
                }
                painter.Draw(sheets[reg.Page],rect,reg.Area,Color.White*alpha,0,Vector2.Zero,
                    mirror?SpriteEffects.FlipHorizontally:SpriteEffects.None,0);
            }
            if(!demo&&!quiet&&FurySheet.Ending(-1,cue.Encounter,tick,out var embers))
                embers.LastPose(painter,new Vector2(ox,oy),direction,tick,(int)cut);
            painter.End();ready=true;
        }finally{
            g.SetRenderTargets(old);g.Viewport=port;g.ScissorRectangle=scissor;
            g.BlendState=blend;g.DepthStencilState=depth;g.RasterizerState=raster;g.SamplerStates[0]=sampling;
        }
    }
    private static RenderTarget2D NewTarget(GraphicsDevice device,int w,int h)=>new(device,w,h,false,
        SurfaceFormat.Color,DepthFormat.None,0,RenderTargetUsage.PreserveContents);
    internal static void Present(SpriteBatch b,Rectangle view,float weight){
        if(ready&&weight>0)b.Draw(canvas,new Rectangle(view.X,view.Y,canvas.Width*2,canvas.Height*2),Color.White*weight);
    }
    public override void PostDrawTiles(){
        if(!Visible()||!ready)return;
        var b=Main.spriteBatch;
        float weight=Audience?1:1-MathHelper.Clamp((Main.LocalPlayer.Distance(cue.Foot)-1000)/600,0,1);
        b.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,DepthStencilState.None,
            RasterizerState.CullNone,null,Main.GameViewMatrix.TransformationMatrix);
        try{Present(b,viewport,weight);}finally{b.End();}
    }
}
