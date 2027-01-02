using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

public sealed partial class ZenithArrival {
    private const string Root="Remnant/Sanctum/Arrival/";
    private readonly record struct Region(byte Page,Rectangle Area);
    private readonly record struct DrawPart(ushort Tile,short X,short Y,ushort Width,ushort Height,byte Opacity,byte Layer);
    private static Region[] regions;
    private static DrawPart[][] frames;
    private static TexturePages.Timeline sheets;
    internal static void Prepare(byte[] stream,Func<int,Texture2D> image){
        using var r=new BinaryReader(new MemoryStream(stream,false));
        if(r.ReadUInt32()!=0x32425A50||r.ReadUInt16()!=Duration/2||r.ReadUInt16()!=Burst||r.ReadUInt16()!=Ready)
            throw new InvalidDataException("Zenith arrival timeline");
        var atlas=new TexturePages.Timeline(r.ReadUInt16(),Duration/2,image);var table=new Region[r.ReadUInt16()];
        if(r.ReadUInt16()!=2)throw new InvalidDataException("Zenith arrival cadence");
        for(int i=0;i<table.Length;i++){
            int index=r.ReadByte();
            var region=new Rectangle(r.ReadUInt16(),r.ReadUInt16(),r.ReadUInt16(),r.ReadUInt16());
            atlas.Check(index,region);
            table[i]=new Region((byte)index,region);
        }
        var all=new DrawPart[Duration/2][];
        for(int j=0;j<all.Length;j++){
            var parts=all[j]=new DrawPart[r.ReadUInt16()];
            for(int i=0;i<parts.Length;i++){
                parts[i]=new DrawPart(r.ReadUInt16(),r.ReadInt16(),r.ReadInt16(),r.ReadUInt16(),r.ReadUInt16(),r.ReadByte(),r.ReadByte());
                if(parts[i].Tile>=table.Length)throw new InvalidDataException("Zenith arrival sprite");
                atlas.Mark(j,table[parts[i].Tile].Page);
            }
        }
        if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException("Zenith arrival trailing bytes");
        sheets=atlas;regions=table;frames=all;
    }
    // The entrance stores a world anchor at the feet. Its burst crest runs
    // through age 565 inclusive, two game ticks per source frame.
    internal const int FootOffset=218,BurstEnd=566;
    private static void EnsureTimeline(){
        if(sheets==null)Prepare(ModContent.GetInstance<ZenithArrival>().Mod.GetFileBytes(Root+"Rise.bin"),TexturePages.Opening);
    }
    // Borrow only the two effect layers. The live boss, halo, backdrop,
    // showdown clock and camera remain owned by their normal combat passes.
    internal static void Shock(SpriteBatch b,Vector2 center,int side,int time,bool front,EffectDetail detail){
        if(time<ZenithGod.RecoilLead||time>=ZenithGod.FuryStart)return;
        int age=Burst+time-ZenithGod.RecoveryTicks;
        float fade=Ease(ZenithGod.RecoilLead-1,ZenithGod.RecoilLead+12,time)*(1-Ease(BurstEnd-16,BurstEnd,age));
        EnsureTimeline();
        int index=age/2;
        if(!front)sheets.Bind(index);
        int layer=front?5:2;
        foreach(var q in frames[index]){
            if(q.Layer!=layer)continue;
            var reg=regions[q.Tile];
            // Keep the thin timing ring even with particles disabled.
            if(detail==EffectDetail.Off){
                if(!(front?q.Tile==1885:q.Tile==1468))continue;
            }else if(detail==EffectDetail.Reduced&&reg.Area.Width==1)continue;
            float alpha=q.Opacity/255f*fade;
            if(alpha<1f/255)continue;
            bool mirror=side<0;
            var at=center+new Vector2(2*(mirror?-q.X-q.Width:q.X),FootOffset+2*q.Y);
            var scale=new Vector2(2f*q.Width/reg.Area.Width,2f*q.Height/reg.Area.Height);
            b.Draw(sheets[reg.Page],at,reg.Area,Color.White*alpha,0,Vector2.Zero,scale,
                mirror?SpriteEffects.FlipHorizontally:SpriteEffects.None,0);
        }
    }
    private static RenderTarget2D sky,stage;
    private static SpriteBatch painter;
    private static int cached=-1,looking;
    private static bool minimal;
    private static Vector2 streamAnchor;
    private const int X=536,Y=440;
    public override void Load(){
        if(!Main.dedServ)Main.OnPreDraw+=BeforeWorld;
    }
    internal static void Release(){
        painter?.Dispose();painter=null;
        sky?.Dispose();stage?.Dispose();sky=stage=null;cached=-1;
    }
    public override void Unload(){
        if(!Main.dedServ)Main.OnPreDraw-=BeforeWorld;
        sheets=null;regions=null;frames=null;Reset();
        if(painter!=null)Main.QueueMainThreadAction(Release);
    }
    private static float Ease(int a,int b,int t){
        float s=MathHelper.Clamp((t-a)/(float)(b-a),0,1);return s*s*(3-2*s);
    }
    public override void ModifyScreenPosition(){
        if(!Visible())return;
        if(Battle){
            if(Age>=Duration||!DuelField.LocalEntrant)return;
            var center=origin-new Vector2(0,190);
            // Saturate instead of snapping back to centre when the pulse
            // takes the player beyond the old camera dead zone.
            var offset=(Main.LocalPlayer.Center-center)*.25f;
            float distance=offset.Length();
            var focus=center+(distance>130?offset*(130/distance):offset);
            focus.X=DuelMember.FrameX(focus.X,center.X,290);
            float w=Ease(0,24,Age)*(1-Ease(624,671,Age));
            Main.screenPosition=Vector2.Lerp(Main.screenPosition,focus-new Vector2(Main.screenWidth,Main.screenHeight)*.5f,w).Floor();return;
        }
        if(Main.myPlayer!=leader||Main.LocalPlayer.Distance(origin)>515||
            ModContent.GetInstance<VortexDisplay>().DisableEffects)return;
        // Lift the frame with the growing figure, then give the camera
        // back to the player. No zoom or persistent camera override.
        var to=origin-new Vector2(Main.screenWidth*.5f,Main.screenHeight*.5f+190);
        float weight=Ease(20,312,Age)*(1-Ease(578,670,Age));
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
        if(!Visible()){
            if(Remaining<=0&&painter!=null)Release();
            return;
        }
        var g=Main.instance.GraphicsDevice;
        if(sheets==null||painter==null)TexturePages.PrimeOpening();
        EnsureTimeline();
        var view=Screen(g);
        var at=(origin-Main.screenPosition-new Vector2(view.Left,view.Top))*.5f;
        int moment=Battle?Math.Min(Ready,Age):Age;
        if(Battle&&Remaining<=0&&ZenithGod.Active is ZenithGod a)moment=Ready-2*Math.Abs((a.Clock/4+12)%24-12);
        Compose(g,moment,side,view.Width/2,view.Height/2,ModContent.GetInstance<VortexDisplay>().DisableEffects,
            new Vector2(MathF.Round(at.X),MathF.Round(at.Y)));
    }
    // Resolve even the widening shock fronts into whole logical pixels
    // before the 2x expansion. Never swap targets inside the world's batch.
    internal static void Compose(GraphicsDevice g,int age,int direction,int w,int h,bool quiet,Vector2? focus=null){
        if(age<0||age>=Duration||frames==null)return;
        w=Math.Clamp(w,1,4096);h=Math.Clamp(h,1,4096);
        if(painter!=null&&(painter.GraphicsDevice!=g||sky.IsDisposed||stage.IsDisposed))Release();
        if(painter==null){
            painter=new SpriteBatch(g);
            stage=NewTarget(g,2*X,2*Y);
        }
        if(sky==null||sky.Width!=w||sky.Height!=h){
            sky?.Dispose();sky=NewTarget(g,w,h);cached=-1;
        }
        var anchor=focus??new Vector2(256,234);
        bool flowing=age>=218&&age<434&&!quiet;
        if(cached==age/2&&looking==direction&&minimal==quiet&&(!flowing||anchor==streamAnchor))return;
        sheets.Bind(age/2);
        var old=g.GetRenderTargets();var viewport=g.Viewport;var scissor=g.ScissorRectangle;
        var blend=g.BlendState;var depth=g.DepthStencilState;var raster=g.RasterizerState;var sampling=g.SamplerStates[0];
        try{
            for(int pass=0;pass<2;pass++){
                var texture=pass==0?sky:stage;
                g.SetRenderTarget(texture);g.Clear(Color.Transparent);
                painter.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,DepthStencilState.None,RasterizerState.CullNone);
                foreach(var q in frames[age/2]){
                    if((q.Layer<2||q.Layer is 7 or 8)!=(pass==0))continue;
                    if(quiet&&q.Layer is 1 or 2 or 5 or 7 or 8)continue;
                    Region reg=regions[q.Tile];
                    // Compass colours do not swap when the keeper faces the other way.
                    if(q.Layer==8){DrawStream(q,reg,anchor,w,h);continue;}
                    bool mirror=direction<0&&q.Layer>=2&&q.Layer<6;
                    var rect=new Rectangle(X+(mirror?-q.X-q.Width:q.X),Y+q.Y,q.Width,q.Height);
                    float alpha=q.Opacity/255f;
                    if(pass==0){
                        float sx=w/512f,sy=h/288f;
                        rect.X=(int)MathF.Round((q.X+256)*sx);rect.Y=(int)MathF.Round((q.Y+234)*sy);
                        rect.Width=Math.Max(1,(int)MathF.Round(q.Width*sx));
                        rect.Height=Math.Max(1,(int)MathF.Round(q.Height*sy));
                        if(q.Layer==0)alpha*=quiet?.29f:.86f;
                    }
                    painter.Draw(sheets[reg.Page],rect,reg.Area,Color.White*alpha,0,Vector2.Zero,
                        mirror?SpriteEffects.FlipHorizontally:SpriteEffects.None,0);
                }
                painter.End();
            }
            cached=age/2;looking=direction;minimal=quiet;streamAnchor=anchor;
        }finally{
            g.SetRenderTargets(old);g.Viewport=viewport;g.ScissorRectangle=scissor;
            g.BlendState=blend;g.DepthStencilState=depth;g.RasterizerState=raster;g.SamplerStates[0]=sampling;
        }
    }
    // A ribbon starts in screen space and lands in armour space. Resolve
    // one shared edge per column to avoid gaps when the viewport is wide.
    // Keep the inner samples at body scale on large displays.
    private static void DrawStream(DrawPart q,Region reg,Vector2 anchor,int w,int h){
        var sheet=sheets[reg.Page];
        var tint=Color.White*(q.Opacity/255f);
        float sx=w/512f,sy=h/288f;
        if(sx==1&&sy==1&&anchor==new Vector2(256,234)){
            painter.Draw(sheet,new Rectangle(256+q.X,234+q.Y,q.Width,q.Height),reg.Area,tint);
            return;
        }
        int Edge(int x){
            float reach=MathF.Max(.34f,sx+Math.Sign(x)*(w*.5f-anchor.X)/174f);
            float stretch=reach<1?reach:MathHelper.Lerp(1,reach,MathF.Min(1,Math.Abs(x)/156f));
            return (int)MathF.Round(anchor.X+x*stretch);
        }
        int left=Edge(q.X);
        for(int i=0;i<q.Width;i++){
            int x=q.X+i,right=Edge(x+1);
            if(right>left&&right>0&&left<w){
                float blend=Ease(12,156,Math.Abs(x));
                float top=MathHelper.Lerp(anchor.Y+q.Y,(234+q.Y)*sy,blend);
                int height=Math.Max(1,(int)MathF.Round(q.Height*MathHelper.Lerp(1,sy,blend)));
                var rect=new Rectangle(left,(int)MathF.Round(top),right-left,height);
                var source=new Rectangle(reg.Area.X+i,reg.Area.Y,1,reg.Area.Height);
                painter.Draw(sheet,rect,source,tint);
            }
            left=right;
        }
    }
    private static RenderTarget2D NewTarget(GraphicsDevice device,int w,int h)=>new(device,w,h,false,
        SurfaceFormat.Color,DepthFormat.None,0,RenderTargetUsage.PreserveContents);
    internal static void Present(SpriteBatch batch,Vector2 center,Rectangle view,float strength){
        if(cached<0||strength<=0)return;
        var c=Color.White*strength;
        batch.Draw(sky,new Rectangle(view.Left,view.Top,sky.Width*2,sky.Height*2),c);
        int x=view.Left+2*(int)MathF.Round((center.X-view.Left)/2);
        int y=view.Top+2*(int)MathF.Round((center.Y-view.Top)/2);
        batch.Draw(stage,new Rectangle(x-2*X,y-2*Y,4*X,4*Y),c);
    }
    public override void PostDrawTiles(){
        if(!Visible()||cached<0)return;
        var b=Main.spriteBatch;
        float weight=Battle?1:1-MathHelper.Clamp((Main.LocalPlayer.Distance(origin)-725)/525,0,1);
        b.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,DepthStencilState.None,
            RasterizerState.CullNone,null,Main.GameViewMatrix.TransformationMatrix);
        try{
            var v=Screen(b.GraphicsDevice);
            if(Battle&&Remaining<=0){
                b.Draw(sky,new Rectangle(v.Left,v.Top,sky.Width*2,sky.Height*2),Color.White);
                GodCanvas.Present(b);
            }
            else Present(b,origin-Main.screenPosition,v,weight);
        }
        finally{b.End();}
    }
}

