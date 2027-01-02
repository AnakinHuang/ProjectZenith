using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;
namespace ProjectZenith.Common;

internal static partial class RiteArt {
    private const int KeeperSeated=52;
    // Stretch the player's ten-tick carrier transfer to 36 ticks. The suit
    // keeps its own 78-tick clock, including the fifth trial's blade catch.
    internal readonly record struct Ingress(Vector2 Offset,float Opacity,float Size,float LightAge);
    internal static Ingress EntrySoul(int stage,int tick,int facing,EffectDetail detail){
        if(tick<=0||tick>=61||detail==EffectDetail.Off)return default;
        float carry=ZenithMotion.Ease((KeeperSeated-tick)/36f);
        float reveal=ZenithMotion.Ease(tick/10f);
        float hover=1.25f*Sin(tick*.05f);
        // Pass below the split moon and sacred jewels, inside VII's orbit.
        float lag=stage==7?49:62;
        float rise=stage==7?19:26;
        float arc=stage is 3 or 4?7:stage==7?2:-6;
        var offset=new Vector2(-facing*lag*carry,(-rise+hover)*carry+arc*Sin(PI*carry));
        float fade=ZenithMotion.Ease((KeeperSeated-tick)/22f);
        float size=AscentKeeper.Scale/TrialSize.Growth*(.26f+.74f*ZenithMotion.Ease((KeeperSeated-tick)/26f));
        float light=detail==EffectDetail.Full?(tick-33)*WingMotion.BodyTicks/28f:0;
        return new(offset,reveal*fade*(detail==EffectDetail.Full?.88f:.62f),size,Max(0,light));
    }
    private static void EnterSuit(SpriteBatch b,int face,Vector2 at,int direction,Ingress soul){
        if(soul.Opacity<=0)return;
        // Use the encounter’s synced variant for the projection, even on a replay.
        uint clock=Main.GameUpdateCount;
        // The idle crest and the blade keep the resident's real 32-pose
        // clock. Match its moving breast jewel to the suit's fixed socket.
        int row=AscentKeeper.Pose(clock).Y/AscentKeeper.Side;
        float jewelY=43+AscentKeeper.HandPoses[row].Y-66;
        var target=Snap(at)+new Vector2(direction*(4-5*soul.Size),-2)+soul.Offset;
        AscentKeeper.RenderFigure(b,face,clock,Snap(StagePoint(target)),jewelY,
            soul.Size*Zoom,Color.White*soul.Opacity,direction,false);
    }

    private static Texture2D EntryPlates=>TexturePages.Image("Remnant/EntryPlates");
    private static void Form(SpriteBatch b,int face,Vector2 p,float alpha,float lift,bool left,float lightAge){
        var dye=Color.White*alpha;
        float gap=Round(lift);
        if(gap==0&&lightAge<=0){Stamp(b,Plate(face),p,0,1,dye,left);return;}
        // Independent silhouettes. The belt overlaps the hips, then the visor
        // seats over the collar. One pivot keeps subpixel camera motion shared.
        var pivot=Snap(p);
        var flip=left?SpriteEffects.FlipHorizontally:SpriteEffects.None;
        for(int part=2;part>=0;part--){
            int top=part==0?12:part==1?46:72;
            var crop=new Rectangle(face*64,part*48,64,48);
            var point=StagePoint(pivot+Vector2.UnitY*(gap*(part-1)));
            var origin=new Vector2(32,64-top);
            b.Draw(EntryPlates,point,crop,dye,0,origin,Zoom,flip,0);
            if(lightAge<=0)continue;
            var flash=CelestialRig.PlateLight(lightAge,part,dye.A);
            if(flash.A>0)b.Draw(EntryPlates,point,crop,flash,0,origin,Zoom,flip,0);
        }
    }
}
