using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

public sealed partial class CelestialArt
{
    static Asset<Texture2D> bloodBody,bloodSuit,bloodWing,bloodSight,bloodWell,bloodMist,bloodCorona;
    static void LoadEmpyrean()
    {
        Asset<Texture2D> Get(string name) => ModContent.Request<Texture2D>("ProjectZenith/Art/Empyrean"+name);
        bloodBody=Get("Spirit"); bloodSuit=Get("Armor"); bloodWing=Get("Wings");
        bloodSight=Get("Sight"); bloodWell=Get("Well"); bloodMist=Get("Mist"); bloodCorona=Get("Corona");
    }
    internal static void RogueWear(List<DrawData> cache,float weight)
    {
        int step=(int)MathF.Round(9*weight);
        if (step<=0 || bloodSuit==null) return;
        RecolorArmor(cache,step,step,helmet.Value,plate.Value,bloodSuit.Value);
    }
    // Project in world space. The center stays fixed if its owner moves,
    // hides the spirit, changes gravity, mounts or leaves the viewport.
    public override void PostDrawTiles()
    {
        if (Main.dedServ || Main.gameMenu || bloodWell==null || Rig==null) return;
        float opacity=OpacityLink.Effects;
        bool simple=VortexDisplay.CurrentDetail!=EffectDetail.Full || opacity<=0;
        bool open=false;
        foreach (var p in Main.ActivePlayers) {
            var w=p.GetModPlayer<EmpyreanPlayer>().Well;
            if (!w.Visible || simple && w.Time<=0) continue;
            Vector2 at=w.Center-Main.screenPosition;
            bool OnScreen(Vector2 a, int r) => a.X>=-r && a.Y>=-r && a.X<=Main.screenWidth+r && a.Y<=Main.screenHeight+r;
            if (!(w.Time>0 && OnScreen(at,w.Radius+4)) &&
                !(w.Flash>0 && OnScreen(w.FlashCenter-Main.screenPosition,w.FlashRadius+4))) continue;
            if (!open) {
                Main.spriteBatch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,
                    DepthStencilState.None,RasterizerState.CullNone,null,Main.GameViewMatrix.TransformationMatrix);
                open=true;
            }
            if (simple) Rig.WellBoundary(w.Radius);
            else Rig.Horizon(w,Main.GlobalTimeWrappedHourly);
            Emit(at,opacity:simple ? 1 : opacity);
            if(!simple && w.Time>0 && opacity<.65f) {
                Rig.WellBoundary(w.Radius);
                Emit(at,opacity:1-opacity);
            }
        }
        if (open) Main.spriteBatch.End();
    }
}
public sealed partial class CelestialRig
{
    public const int BloodSight=RiftEcho+1,BloodWell=BloodSight+1,BloodMist=BloodWell+1,BloodCorona=BloodMist+1,BloodFlare=BloodCorona+1,BloodBank=36;
    private void Orbit(Piece ring,float time,RogueView rogue,float aperture)
    {
        int frame=(int)(time*20)%24;
        int level=rogue.Ready?4:Math.Clamp((int)(rogue.Charge*4),0,3);
        int face=(ring.Tile-Halo)%8;
        var scale=ring.Scale*new Vector2(MathHelper.Lerp(.75f,1,face/7f),1);
        float side=(ring.Flip&SpriteEffects.FlipHorizontally)!=0?-1:1;
        var center=ring.At+new Vector2(2*side*(1-face/7f)*ring.Scale.X,0).RotatedBy(ring.Angle);
        float opacity=rogue.Wear*(1-.42f*aperture);
        Parts.Add(new Piece(BloodSight,center,scale,ring.Angle,ring.Flip,ring.Tint*opacity,frame+24*level));
        // The star reports strike eligibility, even with a reduced cost.
        // The two horns instead read the actual meter so they can never
        // announce a full bar early, even during a rapid refill.
        int g=(ring.Flip&SpriteEffects.FlipVertically)!=0?-1:1;
        float pulse=.5f+.5f*MathF.Sin(time*5.2f);
        if (rogue.Ready) {
            // The helmet can obscure the silver star in profile. Relay
            // the same cue on the existing mount below the fourth socket.
            var crown=ring.At+new Vector2(0,-16*g*ring.Scale.Y).RotatedBy(ring.Angle);
            Parts.Add(new Piece(BloodFlare,crown,ring.Scale,ring.Angle,ring.Flip,
                ring.Tint*(rogue.Wear*(.86f+.14f*pulse)),1));
        }
        const float root=.70f;
        if (rogue.Charge > root) {
            float growth=Math.Clamp((rogue.Charge-root)/(1-root),0,1);
            int frameIndex=rogue.Charge>=1f?0:1+Math.Min(11,(int)(growth*12));
            float gleam=frameIndex==0 ? .91f+.09f*pulse : .52f+.42f*growth;
            for (int d=-1;d<=1;d+=2) {
                // Track the projected rim, not its full front-facing radius.
                // Pulse in brightness only, so the roots cannot drift off it.
                var local=new Vector2(d*(13.1f+.79f*face),-6*g)*ring.Scale;
                var flareFlip=(d<0 ? SpriteEffects.FlipHorizontally : 0) |
                    (ring.Flip&SpriteEffects.FlipVertically);
                Parts.Add(new Piece(BloodFlare,center+local.RotatedBy(ring.Angle),ring.Scale,
                    ring.Angle,flareFlip,ring.Tint*(rogue.Wear*gleam),0,FlareFrame:frameIndex));
            }
        }
        if (aperture<.01f) return;
        int close=(int)MathF.Round(6*rogue.Focus*aperture);
        Parts.Add(new Piece(BloodSight,center,scale,ring.Angle,ring.Flip,ring.Tint*aperture,frame+24*(5+close)));
    }

    public void WearerMist(int dir,int gravity,float time,float wear,float phase,float lift)
    {
        Parts.Clear();
        Cinders(Vector2.Zero,dir,gravity,time,wear*(1-.32f*phase),false,lift);
    }
    // Curl away from the outline. The visor remains readable underneath
    // the root of the plume. Animate from game time with no spawned dust.
    private void Cinders(Vector2 at,int dir,int gravity,float time,float weight,bool spirit,float lift)
    {
        if (weight<.015f) return;
        var flip=(gravity<0?SpriteEffects.FlipVertically:0)|(dir<0?SpriteEffects.FlipHorizontally:0);
        for(int i=0;i<4;i++) {
            float u=time*(i%2==0?1.15f:.94f)+.29f*i+(spirit?.36f:0);
            float wave=MathF.Sin(u*MathHelper.TwoPi);
            Vector2 root=i switch {
                0 => spirit?new(18,-22-7*lift):new(10,-13-5*lift),
                1 => spirit?new(-19,-6):new(-11,-3),
                2 => spirit?new(-14,9):new(-10,11),
                _ => spirit?new(14,1):new(11,6)
            };
            float sign=i is 1 or 2?-1:1;
            float size=(spirit?1.2f:1.04f)*(i==2?.86f:i==0?.92f:1);
            var pos=at+V(root+new Vector2(sign*(2.9f+wave*.8f),-7.65f*size-.65f*wave),dir,gravity);
            float alpha=weight*(.92f+.07f*wave)*(i==2?.82f:1);
            Parts.Add(new Piece(BloodMist,pos,new Vector2(size,size*1.15f),sign*dir*gravity*(.28f+.10f*wave),
                flip,Color.White*alpha,(int)(u*12)%12));
        }
    }
    private void Crimson(int first,float weight)
    {
        int level=(int)MathF.Round(9*weight);
        if (level<=0) return;
        for(int i=first;i<Parts.Count;i++) {
            var part=Parts[i];
            if (part.Tile is >=0 and <=28 or Zenith || part.Tile>=Halo && part.Tile<SweepFrame)
                Parts[i]=part with {Palette=BloodBank+level};
        }
    }
    private void Corona(Vector2 at,int cell,float radius,float angle,float alpha)
    {
        if (radius<.5f || alpha<=.005f) return;
        Parts.Add(new Piece(BloodCorona,at,new Vector2(radius/126f),angle,
            SpriteEffects.None,Color.White*Math.Min(1,alpha),cell));
    }
    private void Aftershock(Vector2 at,float radius,int flash,float time)
    {
        // A single hit has already resolved. Expand a fractured silver
        // front to the old limit. It cannot follow the next throw.
        float t=(GravityWell.CollapseFrames-flash)/(float)GravityWell.CollapseFrames;
        float u=1-MathF.Pow(1-t,3);
        float fade=1-ZenithMotion.Ease((t-.14f)/.86f);
        float core=1-ZenithMotion.Ease(t/.58f);
        float spread=radius*(.09f+.91f*u);
        Corona(at,1,spread,time*.48f,fade);
        Corona(at,1,.73f*spread,-time*.58f,.65f*fade);
        Corona(at,2,radius*(.37f+.21f*core),time*.7f,core);
        if (core>.01f) {
            var slant=new Vector2(.993f,-.118f);
            for (int i=0;i<4;i++) {
                float width=1.3f+i*(.6f+radius*.009f);
                Ray(at,slant,radius*(1.95f-i*.39f)*(.55f+.45f*core),width,new Color(255,20,53)*(.56f*core));
            }
            Ray(at,slant,radius*1.63f*core,1.15f,Color.White*core);
            Ray(at,slant,radius*.75f*core,2.6f,Color.White*core);
            Ray(at,new Vector2(.118f,.993f),radius*.85f*core,1.9f,new Color(249,238,255)*core);
        }
        for(int i=0;i<14;i++) {
            var dir=(i*(MathHelper.TwoPi/14f)+.23f*MathF.Sin(i*56f)).ToRotationVector2();
            float r=spread*(.68f+.22f*MathF.Sin(i*15f));
            Ray(at+dir*r,dir,radius*(.03f+.15f*(1-u)),i%3==0?2f:1.3f,
                (i%3==0?new Color(255,64,84):new Color(255,234,245))*fade);
        }
    }
    internal void WellBoundary(int radius)
    {
        Parts.Clear();
        Corona(Vector2.Zero,0,radius,0,.8f);
    }

    public void Horizon(GravityWell w,float time)
    {
        Parts.Clear();
        if (w.Flash>0) Aftershock(w.FlashCenter-w.Center,w.FlashRadius,w.Flash,time);
        if (w.Time<=0) return;
        float radius=w.Radius;
        float size=radius/56f;
        float t0=ZenithMotion.Ease((w.Age+1)/10f);
        float pull=ZenithMotion.Ease((21-w.Time)/20f);
        float pulse=MathF.Sin(Math.Min(1,w.Pulse/12f)*MathHelper.Pi);
        float gain=1+pulse*.018f-(w.Pulse/12f)/(10+w.Growth);
        float close=t0*(1-.93f*pull*pull);
        // The fixed outer orbit stays visible while the inner disk
        // implodes. The damage snapshot uses exactly this outer radius.
        Corona(Vector2.Zero,0,radius,time*.31f,.64f+.36f*Math.Max(pull,pulse));
        if (pull>0) {
            Corona(Vector2.Zero,1,radius*(1-.90f*pull),-time*.56f,.76f*pull);
            for(int i=0;i<12;i++) {
                var dir=(i*MathHelper.Pi/6f+.56f*pull+time*.21f).ToRotationVector2();
                float extent=(.92f-.78f*pull)*(i%2==0?1:.76f);
                float streak=.08f+.16f*MathF.Sin(MathHelper.Pi*pull);
                Ray(dir*radius*extent,dir,streak*radius,1.45f,
                    (i%2==0?Color.White:new Color(255,57,78))*pull);
            }
            Corona(Vector2.Zero,2,radius*.34f,time,pull);
        }
        int row=(w.Charged?4:0)+(w.Growth==10?3:w.Growth>=5?2:w.Growth>=1?1:0);
        int frame=(int)(time*24)%24;
        var scale=new Vector2(.10f+.90f*close,close)*size*gain;
        Parts.Add(new Piece(BloodWell,Vector2.Zero,scale,0,SpriteEffects.None,Color.White*(.60f+t0*.40f),row*24+frame));
        if (w.Sweep>0) {
            // An inward pulse in the silver rim says when the whole field
            // was swept. No full-screen tint or per-projectile dust burst.
            float phase=w.Sweep/16f;
            Corona(Vector2.Zero,1,radius*(.18f+.82f*phase),time*.5f,.63f*phase);
            for(int i=0;i<12;i++) {
                var dir=(i*MathHelper.Pi/6f+time*.6f).ToRotationVector2();
                Ray(dir*size*(22+18*phase),dir,size*(1+6*phase),1.5f,
                    new Color(245,239,255)*(.79f*phase));
            }
        }
        if (pulse>0 || t0<1) {
            float flash=Math.Max(pulse,1-t0);
            Ray(Vector2.Zero,Vector2.UnitX,39*size*flash,1.6f,Color.White*flash);
            Ray(Vector2.Zero,Vector2.UnitY,22*size*flash,1.6f,new Color(255,76,93)*flash);
        }
    }
}
