using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

// There is just one socket calculation. Coordinates are relative to the torso,
// in world axes, with gravity applied before the arm solver.
public readonly record struct MirrorGrip(Vector2 Trigger, Vector2 Support, Vector2 Socket,
    Vector2 Tip, Vector2 Axis, Vector2 Down, float Span);

public static class VortexArt
{
    public static MirrorGrip Fit(MirrorPose view,int gravity)
    {
        var aim = view.Aim.SafeNormalize(Vector2.UnitX);
        int side = view.Facing*gravity;
        var down = new Vector2(-aim.Y,aim.X)*side;
        bool bow = view.Style == Arsenal.Bow;
        float recoil = view.Recoil * (bow ? 1.6f : view.Style == Arsenal.Rocket ? 4.5f : 2.7f);
        float span = view.Style switch { Arsenal.Bow=>40, Arsenal.Rocket=>49, Arsenal.Flame=>42, _=>40 };
        Vector2 baseAt = new Vector2(4*view.Facing,-10*gravity);
        // Shift the pivot in front of the visor when shooting up or down.
        baseAt.X += view.Facing * 11f * Math.Abs(aim.Y);
        Vector2 stock = baseAt + aim*(4-recoil);
        Vector2 support = baseAt + aim*(20-recoil);
        Vector2 socket = bow ? support : stock-down*3.6f;
        Vector2 trigger = bow ? support-aim*(5+14*view.Draw) : stock;
        if (!bow) support-=down*1.3f;
        return new(trigger,support,socket,socket+aim*(bow ? 10f : span*.74f),aim,down,span);
    }

    public static Vector2 Converge(Vector2 origin, Vector2? target, Vector2 fallback)
    {
        if (!target.HasValue) return fallback;
        var delta = target.Value - origin;
        if (!float.IsFinite(delta.LengthSquared()) || delta.LengthSquared()<16) return fallback;
        Vector2 axis = Vector2.Normalize(delta);
        return Vector2.Dot(axis, fallback) > .5f ? axis : fallback;
    }

    internal static Vector2 Muzzle(Player player,MirrorPose pose)
    {
        var follow=player.GetModPlayer<ZenithPlayer>().Motion.Follow;
        if (follow==Vector2.Zero) follow=new Vector2(-(5+player.width/2)*player.direction,-25);
        follow.Y=(follow.Y+1.25f*MathF.Sin(Main.GlobalTimeWrappedHourly*3))*player.gravDir;
        return player.Center+follow+Fit(pose,(int)player.gravDir).Tip;
    }
}

public struct TacticalFade
{
    public const int Ticks=12;
    private int level;
    public readonly float Opacity=>MirrorLedger.Ease(level/(float)Ticks);
    public void Step(bool ranged)=>level=Math.Clamp(level+(ranged?1:-1),0,Ticks);
}

// Coordinates are relative to the player. Store a value, never a shared
// scratch rig, between the behind-player and front-of-player draw passes.
public readonly record struct VisorTrace(Vector2 Eye, Vector2 Axis, float Power, float Flash,
    bool Shooting,int Facing,int Gravity,float Angle,float Time)
{
    public bool Visible=>Power>.002f;
    public static VisorTrace Aim(Piece head,int facing,int gravity,MirrorPose pose,float carry,
        Vector2? point,float time,float equip)
    {
        var local=new Vector2(8.5f*facing,.5f*gravity)*head.Scale;
        var start=head.At+local.RotatedBy(head.Angle);
        Vector2 forward=new(facing,0);
        var dir=pose.Visible?pose.Aim:point.HasValue?point.Value-start:forward;
        if(!float.IsFinite(dir.LengthSquared())||dir.LengthSquared()<.001f||
            (!pose.Visible&&dir.X*facing< -6)) dir=forward;
        float power=pose.Phase*equip*MathHelper.Lerp(pose.Visible?pose.Raise:0,1,carry);
        return new(start,Vector2.Normalize(dir),power,pose.Visible?pose.Flash:0,pose.Visible,
            facing,gravity,head.Angle,time);
    }
}

public sealed partial class CelestialRig
{
    public VisorTrace Visor { get; private set; }
    public const int MirrorWeapon=Hexagram+1, Hologram=MirrorWeapon+1;

    public void SightOverlay(VisorTrace beam)
    {
        Parts.Clear();
        if(!beam.Visible)return;
        var flip=(beam.Facing<0?SpriteEffects.FlipHorizontally:SpriteEffects.None) |
            (beam.Gravity<0?SpriteEffects.FlipVertically:SpriteEffects.None);
        // The glass rotates with the face. Only the projected reticle pitches
        // with the aim, so a vertical shot cannot swing the lens off its mount.
        var bias=beam.Axis.RotatedBy(-beam.Angle).Y*beam.Gravity;
        int band=bias<-.35f?0:bias>.35f?2:1;
        int frame=beam.Flash>.65f?9:beam.Flash>0?8:(int)(beam.Time*10f)%8;
        var center=beam.Eye+new Vector2(5f*beam.Facing,0).RotatedBy(beam.Angle);
        float strength=beam.Power*((beam.Shooting?.85f:.74f)+.15f*beam.Flash);
        Parts.Add(new Piece(Hologram,center,Vector2.One,beam.Angle,flip,Color.White*strength,band*10+frame));
    }

    private void VortexRing(Vector2 center,float yaw,float scale,int g,float time,float power)
    {
        var ink=new Color(34,248,185);
        var mint=new Color(172,255,232);
        float squash=1-.30f*MathF.Abs(yaw);
        for(int j=0;j<3;j++){
            float a=j*MathHelper.TwoPi/3+time*2.12f;
            Vector2 Corn(float phi,float radius)=>center+new Vector2(MathF.Cos(phi)*radius*squash,MathF.Sin(phi)*radius*g)*scale;
            var last=Corn(a,14);
            for(int step=1;step<=8;step++){
                float t=(step-1)/7f;
                var point=Corn(a+.235f*step,14f-.94f*step);
                var dim=Color.Lerp(mint,ink,.25f+.75f*t)*((.88f-.4f*t)*power);
                Ray((point+last)*.5f,point-last,Vector2.Distance(point,last)+.48f,
                    scale*(2.52f-1.32f*t),dim);
                last=point;
            }
        }
    }

    private void Firearm(Vector2 body,MirrorPose pose,MirrorGrip frame,int g,float amount)
    {
        var dir=frame.Axis;
        var cross=frame.Down;
        var tint=Color.Lerp(new Color(142,245,241),new Color(91,255,186),pose.Phase);
        var polar=Color.Lerp(new Color(218,253,252),new Color(174,255,215),pose.Phase);
        float light=amount*pose.Raise;
        var flip=pose.Facing*g<0 ? SpriteEffects.FlipVertically : SpriteEffects.None;
        if(pose.Style==Arsenal.Bow) {
            var hand=body+frame.Trigger;
            for (int i=-1;i<=1;i+=2) {
                Vector2 nock=body+frame.Socket+cross*i*15f-dir*3f;
                Ray((hand+nock)*.5f,nock-hand,Vector2.Distance(hand,nock),1,tint*(light*.84f));
            }
            float draw=pose.Draw;
            if(draw>.02f) {
                Ray(hand+dir*14,dir,28f,1.5f,polar*(light*draw));
                for(int i=-1;i<=1;i+=2)
                    Ray(hand+dir*25+cross*i*1.5f,dir-cross*.6f*i,6,1.25f,tint*light*draw);
            }
        }
        Parts.Add(new Piece(MirrorWeapon,body+frame.Socket,new Vector2(frame.Span,(int)pose.Style),
            dir.ToRotation(),flip,polar*(light*.90f),pose.Gun));
        if(pose.Flash>0) {
            var at=body+frame.Tip;
            for(int sign=-1;sign<=1;sign+=2) {
                float d=2+pose.Flash*4;
                Ray(at+cross*sign*d,cross,d,1.1f,tint*(light*pose.Flash));
                Ray(at+dir*sign*d,dir,d,1.35f,tint*(light*pose.Flash));
            }
            Ray(at,dir,4f,2f,polar*(light*pose.Flash));
        }
    }
}

public sealed partial class CelestialArt
{
    private static Asset<Texture2D> verdant,veil,optic;
    internal static void LoadVortex()
    {
        optic=ModContent.Request<Texture2D>("ProjectZenith/Art/Optic");
        verdant=ModContent.Request<Texture2D>("ProjectZenith/Art/VortexSpirit");
        veil=ModContent.Request<Texture2D>("ProjectZenith/Art/VortexArmor");
    }

    // A held weapon is an item frame only. Never invoke the original item's
    // UseItem/Shoot/Draw hooks or create another holdout for its visual.
    internal static void DrawGun(Piece part,Vector2 offset,List<DrawData> entries,float scale)
    {
        int id=part.Shine;
        if(entries==null || (uint)id >= TextureAssets.Item.Length || id<=0) return;
        if(!Main.dedServ) Main.instance.LoadItem(id);
        var asset=TextureAssets.Item[id];
        if(asset==null || !asset.IsLoaded) return;
        var tex=asset.Value;
        if(tex==null || tex.IsDisposed) return;
        var r=Main.itemAnimations[id]?.GetFrame(tex) ?? new Rectangle(0,0,tex.Width,tex.Height);
        if(r.Width<=0 || r.Height<=0 || r.Right>tex.Width || r.Bottom>tex.Height)return;
        bool bow=(Arsenal)(int)part.Scale.Y==Arsenal.Bow;
        var pivot=new Vector2(r.Width*(bow?.52f:.26f),r.Height*(bow?.5f:.6f));
        if((part.Flip&SpriteEffects.FlipVertically)!=0) pivot.Y=r.Height-pivot.Y;
        var zoom=part.Scale.X/Math.Max(r.Width,r.Height)*scale;
        var pos=(offset+part.At*scale).Floor();
        var border=new Color(30,234,181,150)*(.36f*part.Tint.A/255f);
        for (int i=-1;i<=1;i+=2) {
            entries.Add(new DrawData(tex,pos+Vector2.UnitY*i,r,border,part.Angle,pivot,zoom,part.Flip,0));
            entries.Add(new DrawData(tex,pos+Vector2.UnitX*i,r,border,part.Angle,pivot,zoom,part.Flip,0));
        }
        entries.Add(new DrawData(tex,pos,r,part.Tint,part.Angle,pivot,zoom,part.Flip,0));
    }

    internal static void VortexWear(List<DrawData> entries,Player player,float phase,int start,int end)
    {
        if(phase<=0 || entries==null || Main.dedServ)return;
        int level=Math.Clamp((int)MathF.Round(phase*9),0,9);
        var config=ModContent.GetInstance<VortexDisplay>();
        float alpha=MathHelper.Lerp(1, config?.PlayerInk(player) ?? .5f, phase);
        // Never multiply opacity already handled by vanilla invisibility or EVS.
        if (player.invis || player.stealth<.99f && (player.shroomiteStealth||player.setVortex)) alpha=1;
        for(int i=Math.Max(0,start);i<Math.Min(end,entries.Count);i++) {
            var d=entries[i];
            if(level>0 && d.sourceRect is Rectangle r && r.X>=0 && r.Y>=0) {
                if (d.texture==helmet.Value && r.Right<=40 && r.Bottom<=1120) {
                    r.X+=720+(level-1)*40;
                    d.sourceRect=r; d.texture=veil.Value;
                } else if (d.texture==plate.Value && r.Right<=360 && r.Bottom<=224) {
                    r.X+=(level-1)%2*360; r.Y+=(level-1)/2*224;
                    d.sourceRect=r; d.texture=veil.Value;
                }
            }
            d.color*=alpha;
            entries[i]=d;
        }
    }
}
