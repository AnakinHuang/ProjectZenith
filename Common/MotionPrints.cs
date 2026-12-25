using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

// Cache only the preceding silhouettes. World-relative, so camera motion
// cannot make a stationary character leave a trail. Never call DrawPlayer
// recursively or add entries to the middle of the held-projectile pass.
public sealed class MotionPrints
{
    private const int Memory=8;
    private sealed class Stamp {
        internal readonly List<DrawData> Pieces=new(26);
        internal ulong When;
        internal Vector2 World;
    }
    private Stamp[] history;
    private int first;
    private Vector2 last;
    private bool known;
    public void Clear()
    {
        if(!known)return;
        if(history!=null)foreach(var s in history)s?.Pieces.Clear();
        known=false;
    }
    public void Paint(List<DrawData> draws,ulong tick,Vector2 at,Vector2 world,float opacity)
    {
        if(opacity<=0 || !float.IsFinite(world.LengthSquared()) ||
            known && Vector2.DistanceSquared(world,last)>56*56) Clear();
        if(opacity>0&&known&&history!=null){
            for(int age=7;age>=2;age=age==7?5:age==5?2:0){
                if(tick<(ulong)age)continue;
                ulong key=tick-(ulong)age;
                var sample=history[key%Memory];
                if(sample==null||sample.When!=key)continue;
                Vector2 delta=sample.World-world;
                float dist=delta.Length();
                if(dist<3 || dist>128)continue;
                float a=(age==2?.43f:age==5?.27f:.14f)*opacity*
                    ZenithMotion.Ease((dist-2f)/8f)*(1-ZenithMotion.Ease((dist-92)/36));
                if(a<.008f)continue;
                foreach(var piece in sample.Pieces){
                    if(piece.texture==null||piece.texture.IsDisposed)continue;
                    var draw=piece;
                    draw.position=(at+delta+piece.position).Floor();
                    var tint=piece.color;
                    draw.color=new Color((byte)(tint.R*.26f),tint.G,(byte)(tint.B*.83f),tint.A)*a;
                    draws.Add(draw);
                }
            }
        }
        first=draws.Count;
    }
    public void Record(List<DrawData> draws,ulong tick,Vector2 at,Vector2 world,int armorBegin,int armorEnd,bool showSpirit,float effects=1)
    {
        if(!float.IsFinite(world.LengthSquared())){Clear();return;}
        history??=new Stamp[Memory];
        var sample=history[tick%Memory]??=new Stamp();
        if(known && sample.When==tick && sample.Pieces.Count>0)return;
        sample.Pieces.Clear();
        sample.When=tick;
        sample.World=last=world;
        known=true;
        int end=Math.Min(draws.Count,armorEnd);
        for(int i=first;i<end && sample.Pieces.Count<42;i++){
            var d=draws[i];
            if(d.color.A<4 || d.texture==null || d.texture.IsDisposed)continue;
            if(i<armorBegin) {
                if(!showSpirit||!CelestialArt.SpiritSilhouette(d))continue;
            }else {
                if(!CelestialArt.ArmorSilhouette(d))continue;
                // Spirit entries already received the effect multiplier.
                if(effects!=1)d.color*=effects;
            }
            d.position-=at;
            sample.Pieces.Add(d);
        }
    }
}

public sealed partial class CelestialArt
{
    private static Asset<Texture2D> sunArmor,sunSpirit,sunHalfArmor,sunHalfSpirit;
    internal static bool SpiritSilhouette(DrawData d) =>
        d.sourceRect is Rectangle r && (d.texture.Width==1296 ? r.Y%510<398 : r.Y%440<344) && (d.texture==verdant?.Value ||
        (d.texture==stellarBody?.Value || d.texture==bloodBody?.Value) && !(d.texture.Width==1296 ? r.Y%510 is >=98 and <116 && r.X%432 is >=306 and <324 : r.Y%440 is >=84 and <100 && r.X%368 is >=262 and <278));
    internal static bool ArmorSilhouette(DrawData d) =>
        d.texture==panoply?.Value || d.texture==veil?.Value || d.texture==bloodSuit?.Value || d.texture==stellarSuit?.Value || d.texture==helmet?.Value || d.texture==plate?.Value ||
        d.texture==greaves?.Value || d.texture==flightArmor?.Value || VisorSilhouette(d);
    internal static void SolarWear(List<DrawData> entries,float flame)
    {
        int step=RushPose.SunStep(flame);
        if(step<1 || sunArmor==null || sunHalfArmor==null)return;
        var palette=(step&1)==0?sunArmor:sunHalfArmor;
        int n=(step+1)/2;
        RecolorArmor(entries,n,n,helmet.Value,plate.Value,palette.Value);
    }
    internal static void RushWear(ref PlayerDrawSet info,ZenithPlayer state,VortexPlayer phase,ZenithRush rush)
    {
        var cache=info.DrawDataCache;
        var p=info.drawPlayer;
        var pose=rush.Pose;
        float effects=OpacityLink.Back.Effects;
        if(effects<=0){rush.Prints.Clear();return;}
        if(pose.Silhouette<1) {
            // Fade actual wearer layers only. Attached swords, charging
            // gems and in-flight wing blades each keep a separate alpha.
            float fade=MathHelper.Lerp(1f,pose.Silhouette,Math.Min(1,effects));
            int start=info.shadow==0?phase.ArmorBegin:0;
            int end=info.shadow==0?Math.Min(phase.ArmorEnd,cache.Count):cache.Count;
            for(int i=start;i<end;i++) {
                var d=cache[i];
                d.color*=fade;
                cache[i]=d;
            }
        }
        if(info.shadow!=0 || phase.Blend<=0)return;
        if(pose.Fusion>.01f||state.Blink>0||p.mount.Active||state.Flash>0){rush.Prints.Clear();return;}
        rush.Prints.Record(cache,Main.GameUpdateCount,info.Position+p.Size*.5f-Main.screenPosition,
            p.Center,phase.ArmorBegin,phase.ArmorEnd,state.Carrier>.8f,effects);
    }
}
