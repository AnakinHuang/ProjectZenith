using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.DataStructures;

namespace ProjectZenith.Common;

// Discrete palettes instead of tinting a whole sprite. Delay the wave from
// the halo to the back plates, breastplate, visor, then the casting hand.
public struct NebulaLight
{
    public int Level { get; private set; }
    public int Age { get; private set; }
    private float ring, spirit, armor, visor, palm;
    public int Ring => (int)MathF.Round(ring);
    public int Spirit => (int)MathF.Round(spirit);
    public int Armor => (int)MathF.Round(armor);
    public int Visor => (int)MathF.Round(visor);
    public float Hand => palm / 9f;
    public float Power => ring / 9f;
    public float Seal => ZenithMotion.Ease((ring - 6f) / 3f);
    public void Tick(int level, bool hidden)
    {
        if (level != Level) { Level = Math.Clamp(level,0,3); Age = 0; }
        if (Age < 60) Age++;
        int stage = Level * 3;
        // One step per three ticks. At full speed each wave reaches the
        // fingertips just before the next wave leaves the rear ring.
        static void Move(ref float value, int target, int age, int lag) {
            if (age > lag) value += Math.Clamp(target - value,-1f/3f,1f/3f);
        }
        Move(ref ring,stage,Age,0);
        Move(ref spirit,stage,Age,4);
        Move(ref armor,stage,Age,hidden ? 4 : 12);
        Move(ref visor,stage,Age,hidden ? 7 : 15);
        Move(ref palm,stage,Age,hidden ? 11 : 20);
    }

    public static Color Dye(Color from, Color to, float ratio) =>
        ratio <= 0 ? from : Color.Lerp(from,to,Math.Clamp(ratio,0f,1f));
}

public sealed partial class CelestialArt
{
    private static Asset<Texture2D> spectrum, regalia, seal;

    // One low-intensity underlay, clipped to visible, small bolt types.
    // This adds no dust, light source, trail, buff or projectile instance.
    internal static void BoltGlow(Projectile p, Color lighting)
    {
        if (Main.dedServ || Main.gameMenu || seal == null || p.Opacity <= 0 ||
            p.width > 56 || p.height > 56 || lighting.A == 0) return;
        var wave = Main.player[p.owner].GetModPlayer<ZenithPlayer>().Motion.Wave;
        float strength = (.075f + .055f * wave.Hand) * p.Opacity * (lighting.A/255f);
        var shade = NebulaLight.Dye(new Color(83,221,255,54),new Color(218,107,255,54),wave.Hand);
        float span = Math.Clamp(Math.Max(p.width,p.height)*p.scale + 10, 14f, 56f);
        Main.EntitySpriteDraw(seal.Value,p.Center-Main.screenPosition+Vector2.UnitY*p.gfxOffY,
            new Rectangle(33,0,33,33),shade*strength,0,new Vector2(16.5f),span/33f,SpriteEffects.None,0);
    }

    // Crops correspond to the native pivots in Master/Nebula.cjs.
    public static Rectangle SpiritCrop(int i,int phase,Rectangle source)
    {
        int offset = phase - 1;
        int x = offset%3 * 368, y = offset/3 * 440;
        if(i==27)return new Rectangle(x+262,y+84,16,16);
        if (i >= CelestialRig.Halo && i < CelestialRig.SweepFrame)
            return new Rectangle(x+source.X,y+344+source.Y,source.Width,source.Height);
        x += i < 8 ? i*46 : i < 16 ? (i-8)*38 : i < 19 ? (i-16)*76 : i == 28 ? 228 : i==30 ? 244 : (i-19)%4*92;
        y += i < 8 ? 0 : i < 16 ? 46 : i < 19 || i==28 || i==30 ? 84 : 160+(i-19)/4*92;
        return new Rectangle(x,y,source.Width,source.Height);
    }

    internal static void WearColors(List<DrawData> entries,NebulaLight wave)
    {
        if (wave.Visor==0 && wave.Armor==0) return;
        ReplaceColors(entries,wave,helmet.Value,plate.Value,regalia.Value);
    }

    // Operate on the player's resolved texture only, after the flight pose.
    // Armor dyes, composite pose, viewing direction, vanity and opacity stay intact.
    public static void ReplaceColors(List<DrawData> entries,NebulaLight wave,
        Texture2D head, Texture2D chest, Texture2D variants)
        => RecolorArmor(entries,wave.Visor,wave.Armor,head,chest,variants);
    internal static void RecolorArmor(List<DrawData> entries,int visor,int body,
        Texture2D head, Texture2D chest, Texture2D variants)
    {
        if (entries == null || head == null || chest == null || variants == null) return;
        for(int i=0;i<entries.Count;i++) {
            var d=entries[i];
            if (d.sourceRect is not Rectangle r || r.Width<=0 || r.Height<=0 || r.X<0 || r.Y<0) continue;
            if (d.texture==head && visor>0 && r.Right<=40 && r.Bottom<=1120) {
                r.X+=720+(visor-1)*40;
            } else if (d.texture==chest && body>0 && r.Right<=360 && r.Bottom<=224) {
                r.X+=(body-1)%2*360;
                r.Y+=(body-1)/2*224;
            } else continue;
            d.texture=variants;
            d.sourceRect=r;
            entries[i]=d;
        }
    }
}

public sealed partial class CelestialRig
{
    public const int Hexagram = SkyZenith + 1;

    // The total is still twelve ticks. Reach the five nodes in seven,
    // then recombine in five. Both arcs have zero velocity at the tips.
    public static float SpreadPhase(float t)
    {
        const float split = 7f/12f;
        return t <= split ? .5f*t/split : .5f+.5f*(t-split)/(1-split);
    }

    private void Spark(Vector2 point,float size,float opacity,float hue)
    {
        Add(30,point,size,0,opacity);
        if (hue > 0) Parts[^1] = Parts[^1] with { Palette = Math.Clamp((int)MathF.Round(hue*9),0,9) };
    }

    private void Inscribe(Vector2 center,int g,int age,float aperture,float pulse,NebulaLight hue)
    {
        if (hue.Level == 0 || aperture <= 0) return;
        float first = ZenithMotion.Ease(hue.Power*3f);
        float second = ZenithMotion.Ease(hue.Power*3f-1f);
        float full = hue.Seal;
        float speed = age*.021f;
        Color groove = NebulaLight.Dye(new Color(128,207,255),new Color(249,147,255),hue.Power);
        for(int i=0; i<6; i++) {
            float angle = i * (MathHelper.Pi/3f);
            Vector2 normal = V((angle+MathHelper.Pi/6f).ToRotationVector2(),1,g);
            Vector2 edge = new Vector2(-normal.Y,normal.X);
            Ray(center+normal*14.35f,edge,5.3f,1.25f,groove*(first*aperture*(.68f+.28f*pulse)));
            if(second > 0) {
                // One slowly rotating broken star gives way to the aligned
                // seal at the third stage. No particle or projectile spawn.
                Vector2 arm=V((angle+speed).ToRotationVector2(),1,g);
                float radius = MathHelper.Lerp(10.8f,15.2f,full);
                var accent = Color.Lerp(groove,new Color(255,214,106),full);
                Ray(center+arm*radius,arm,3.8f-1.6f*full,1.35f,accent*(second*aperture*.93f));
                if (full < 1f) {
                    var end = V((angle+speed+MathHelper.Pi/6f).ToRotationVector2(),1,g)*6.3f;
                    var tip = arm*radius;
                    Ray(center+(end+tip)*.5f,tip-end,(tip-end).Length(),1f,
                        new Color(255,200,255)*(second*(1-full)*aperture*.82f));
                }
            }
        }
        if (full>0)
            Add(Hexagram,center,aperture,0,full*aperture*(.87f+.13f*pulse));
    }
}
