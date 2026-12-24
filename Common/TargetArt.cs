using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

public readonly record struct LockPose(int X, int Y, bool Charged, float Light)
{
    public int Focus { get; init; }
    // The gold mark is drawn pointing down in the atlas. Rotate its
    // wings around the same pivot at each end of the crosshair.
    public static (Vector2 Axis,float Rotation) HaloArm(int i) => i switch {
        0 => (Vector2.UnitX,-MathHelper.PiOver2),
        1 => (Vector2.UnitY,0f),
        2 => (-Vector2.UnitX,MathHelper.PiOver2),
        _ => (-Vector2.UnitY,MathHelper.Pi)
    };
    public static LockPose At(int width,int height,int age,bool charged,float seconds)
    {
        float open=Math.Clamp(1-age/8f,0,1);
        int gap=(int)MathF.Round(10*open*open);
        int x=Math.Clamp(width/2+9,24,64)+gap;
        int y=Math.Clamp(height/2+9,24,58)+gap;
        return new LockPose(x,y,charged,(.87f+.13f*MathF.Sin(seconds*3.6f))*(1-.16f*open))
            { Focus=(int)MathF.Round(6*MirrorLedger.Ease(1-open)) };
    }
}

// Markers are world-space sprites, anchored to the actual target. No extra
// target search, lighting, emitters or gameplay state is created by drawing.
public sealed class TargetArt : ModSystem
{
    private static Asset<Texture2D> sheet, sight;
    private static NPC hovered;
    public override void Load()
    {
        if (Main.dedServ) return;
        if (ModLoader.HasMod("CalamityMod"))
            sight=ModContent.Request<Texture2D>("ProjectZenith/Art/EmpyreanSight");
        sheet=ModContent.Request<Texture2D>("ProjectZenith/Art/ZenithMarks");
    }
    public override void PostSetupContent()
    {
        if (!Main.dedServ && ModLoader.TryGetMod("CalamityMod",out var cal))
            RegisterSeals(cal);
    }
    internal void RegisterSeals(Mod cal)
    {
        try {
            Register("PressureTeal",Teal);
            Register("PressureGold",Gold);
            void Register(string icon,Predicate<NPC> show)
            {
                if (cal.Call("RegisterDebuff","ProjectZenith/Art/"+icon,show) is Exception error)
                    throw error;
            }
        } catch (Exception error) {
            Mod.Logger.Warn("Calamity debuff display unavailable, keeping separate seals. "+error.Message);
        }
    }
    private static bool Teal(NPC n)=>n.GetGlobalNPC<PressureState>().OfferToRow(n,false);
    private static bool Gold(NPC n)=>n.GetGlobalNPC<PressureState>().OfferToRow(n,true);
    public override void Unload() { sheet=sight=null; hovered=null; }
    private static void Glyph(SpriteBatch batch,int frame,Vector2 pos,float alpha,SpriteEffects flip=SpriteEffects.None,float size=1,float rotation=0)
    {
        if (sheet==null || alpha<=0) return;
        batch.Draw(sheet.Value,new Vector2(MathF.Round(pos.X),MathF.Round(pos.Y)),
            new Rectangle(frame*24,0,24,24),Color.White*alpha,rotation,new Vector2(12),size,flip,0);
    }
    private static void Gleam(SpriteBatch batch,Vector2 point,float t,Color color,float alpha)
    {
        if (VortexDisplay.CurrentDetail!=EffectDetail.Full) return;
        float k=Math.Max(0,MathF.Cos(t));
        float power=alpha*k*k*k;
        if (power<.04f) return;
        var pixel=Terraria.GameContent.TextureAssets.MagicPixel.Value;
        int x=(int)MathF.Round(point.X),y=(int)MathF.Round(point.Y);
        int r=2+(int)(3*power);
        batch.Draw(pixel,new Rectangle(x-r+1,y,2*r-1,1),color*power);
        batch.Draw(pixel,new Rectangle(x,y-r,1,2*r+1),color*power);
        batch.Draw(pixel,new Rectangle(x-1,y-1,3,3),Color.White*(power*.8f));
    }
    // Return the occupied radius only when the four gold badges are drawn.
    internal static float DrawLock(SpriteBatch batch,Vector2 center,LockPose p)
    {
        int frame=p.Charged ? 1 : 0;
        // Keep the blades legible when a zoom mod scales the world down.
        float size=Math.Clamp(1f/Main.GameViewMatrix.Zoom.X,1f,1.6f);
        bool animated=VortexDisplay.CurrentDetail==EffectDetail.Full;
        float t=animated ? Main.GlobalTimeWrappedHourly : 0f;
        if (!animated) p=p with {Light=1f,Focus=6};
        Color spark=p.Charged ? new Color(255,224,146) : new Color(255,163,185);
        if (sight!=null && ModContent.GetInstance<VortexDisplay>().HaloReticle) {
            // Same seven apertures as Orbit. Keep a square aspect on tall
            // targets and omit the solid meter behind the crosshair.
            int cell=(int)(t*20)%24;
            float scale=Math.Clamp(Math.Max(p.X,p.Y)/14f,2f,4.5f)*size;
            var source=new Rectangle(cell*33,(5+p.Focus)*33,33,33);
            batch.Draw(sight.Value,center,source,Color.White*(.81f*p.Light),0,new Vector2(16.5f),scale,SpriteEffects.None,0);
            float radius=p.Charged ? 15*scale : 0;
            for(int i=0;i<4;i++){
                var (axis,rotation)=LockPose.HaloArm(i);
                Gleam(batch,center+axis*(14*scale),t*3.6f-i*MathHelper.PiOver2,spark,p.Light);
                if (p.Charged)
                    Glyph(batch,3,center+axis*radius,p.Light,size:size*.85f,rotation:rotation);
            }
            return radius;
        }
        for (int i=0;i<4;i++) {
            int dx=(i&1)==0 ? -1 : 1,dy=i<2 ? -1 : 1;
            var at=center+new Vector2(dx*p.X,dy*p.Y)*size;
            Glyph(batch,frame,at,p.Light,(SpriteEffects)i,size);
            Gleam(batch,at+new Vector2(dx,dy)*(4.5f*size),t*3.6f-(i<2?i:5-i)*MathHelper.PiOver2,spark,p.Light);
        }
        Glyph(batch,frame+2,center+new Vector2(0,p.Y*size),p.Light,size:size);
        return 0;
    }
    public static Vector2 SealOffset(int width,int height,float gravity,float badgeRadius=0)
    {
        // Avoid both the buff row and the health bar. Small targets have
        // room beside them. On a large boss, keep it inside the silhouette.
        bool inside=width>=56 && height>=48;
        var offset=inside ? new Vector2(Math.Min(42,width/2-15),gravity*Math.Min(21,height/2-18))
            : new Vector2(Math.Min(46,width/2+16),gravity*Math.Clamp(height/2-18,0,10));
        if (badgeRadius>0) {
            // Slide a nearby independent seal clear of the right badge.
            // No displacement for uncharged targets or the blade style.
            float room=Math.Clamp((26-MathF.Abs(badgeRadius-offset.X))/6,0,1);
            offset.Y=gravity*Math.Max(MathF.Abs(offset.Y),25*room);
        }
        return offset;
    }
    internal static void DrawSeal(SpriteBatch batch,NPC n,Vector2 screen,PressureState mark,bool row,float badgeRadius)
    {
        if (!Main.playerInventory && Main.keyState.PressingShift() &&
            n.Hitbox.Contains(Main.MouseWorld.ToPoint())) hovered=n;
        if (row) return;
        float side=Main.LocalPlayer.gravDir;
        Vector2 pos=n.Center+SealOffset(n.width,n.height,side,badgeRadius);
        float light=Math.Min(1,PressureState.Remaining(n)/24f);
        float phase=VortexDisplay.CurrentDetail==EffectDetail.Full ? Main.GlobalTimeWrappedHourly*3.35f : 0f;
        Glyph(batch,mark.Unbound ? 5 : 4,pos-screen,light*(.90f+.10f*MathF.Cos(phase)),
            side<0 ? SpriteEffects.FlipVertically : SpriteEffects.None,1.18f);
        Gleam(batch,pos-screen+new Vector2(0,-side*6),phase,
            mark.Unbound ? new Color(255,222,144) : new Color(152,255,247),light);
        if (!Main.playerInventory && Vector2.DistanceSquared(Main.MouseWorld,pos)<=15*15) hovered=n;
    }
    public override void PostDrawInterface(SpriteBatch batch)
    {
        NPC n=hovered;
        hovered=null;
        if (n==null || !n.active || Main.gameMenu || Main.playerInventory || Main.LocalPlayer.mouseInterface ||
            !PressureState.Affected(n,out var mark)) return;
        string name=GearText.Text(mark.Unbound ? "PressureUnbound" : "Buffs.ZenithPressure.DisplayName");
        string stats=GearText.Text("PressureHint",(PressureState.Remaining(n)/60f).ToString("0.0"),mark.CurrentDps,
            mark.Weaken,Math.Min(Math.Max(n.defense,0),mark.Erosion));
        Main.instance.MouseText(name+"\n"+stats);
    }
}
