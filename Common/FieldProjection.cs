using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

// Two transparent planes in a single premultiplied texture. No camera, render
// target, world lighting, sprite batch or interface layer needs to be changed.
public sealed class FieldProjection : ModSystem
{
    internal const int Side=136, Rows=112, X=68, Y=72;
    private readonly Ceremony scene=new();
    private AscentCanvas canvas;
    private Texture2D sheet;
    private int frame=-1,style=-1,source=-1;
    public override void Unload(){
        var old=sheet;
        sheet=null;canvas=null;frame=-1;
        if(old!=null)Main.QueueMainThreadAction(()=>old.Dispose());
    }
    private Texture2D Render(Ascension a){
        var device=Main.instance.GraphicsDevice;
        canvas??=AscentCanvas.Open(()=>Mod.GetFileBytes("Art/AscentStage.bin"),2*Side,Rows);
        if(sheet==null || sheet.IsDisposed || sheet.GraphicsDevice!=device){
            sheet?.Dispose();
            sheet=new Texture2D(device,2*Side,Rows);
            frame=-1;
        }
        if(frame!=a.Frame || style!=a.Style || source!=a.SourceStyle){
            scene.ComposeField(a.Style,a.SourceStyle,a.Time);
            canvas.PaintField(scene);
            sheet.SetData(canvas.Pixels);
            frame=a.Frame;style=a.Style;source=a.SourceStyle;
        }
        return sheet;
    }
    internal static bool DisplayRack(Player p,Ascension a){
        if(!a.LocalScene||a.Tier<2||p.invis||p.mount.Active||p.velocity.Y!=0||p.itemAnimation!=0||
           p.channel||p.heldProj>=0||VortexDisplay.CurrentDetail!=EffectDetail.Full)return false;
        var state=p.GetModPlayer<ZenithPlayer>();
        return state.Full&&state.Flash<=0&&state.Blink<=0&&state.Glow<=0&&!state.Volley.Flight.Active&&
            p.GetModPlayer<ZenithRush>().DrawPose.Fusion<=0;
    }
    internal static float RackOpacity(float time)=>1-Ceremony.Step(.06f,.22f,time)*(1-Ceremony.Step(.91f,1,time));
    internal static void Place(ref PlayerDrawSet d,bool front){
        Player p=d.drawPlayer;
        if(Main.dedServ || Main.gameMenu || Main.hideUI || Main.mapFullscreen || Main.playerInventory ||
           Main.drawingPlayerChat || p==null || p.whoAmI!=Main.myPlayer || p.talkNPC>=0 ||
           p.dead || !p.active || d.headOnlyRender || d.shadow!=0)return;
        var a=p.GetModPlayer<Ascension>();
        if(!a.LocalScene || VortexDisplay.CurrentDetail==EffectDetail.Off)return;
        var art=ModContent.GetInstance<FieldProjection>().Render(a);
        // Origin is the actual player pivot, never a copy of the body.
        var anchor=(d.Position+p.Size*.5f-Main.screenPosition).Floor();
        bool flip=p.gravDir<0;
        var origin=new Vector2(X,flip?Rows-Y:Y);
        d.DrawDataCache.Add(new DrawData(art,anchor,new Rectangle(front?Side:0,0,Side,Rows),
            Color.White,0,origin,2f,flip?SpriteEffects.FlipVertically:SpriteEffects.None,0));
        if(front||!DisplayRack(p,a))return;
        int first=d.DrawDataCache.Count;
        var opacity=OpacityLink.Back;
        var center=anchor+Regalia.Lift((int)p.gravDir);
        bool hidden=p.wingsLogic>0&&!ApparitionLayer.HasWings(p);
        RiteArt.Unfurl(d.DrawDataCache,a.Style,p.direction,a.Time,center,Main.GlobalTimeWrappedHourly,
            hidden?0:opacity.Wings,opacity.Effects);
        if(!flip)return;
        for(int i=first;i<d.DrawDataCache.Count;i++){
            var part=d.DrawDataCache[i];
            part.position.Y=2*center.Y-part.position.Y;
            part.rotation=-part.rotation;
            part.effect^=SpriteEffects.FlipVertically;
            part.origin.Y=part.sourceRect.Value.Height-part.origin.Y;
            d.DrawDataCache[i]=part;
        }
    }
}
