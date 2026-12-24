using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace ProjectZenith.Common;

public sealed partial class CelestialRig
{
    public const int ArmorFlare = BloodFlare + 1;
    private enum Plume { Stardust, Nebula, Solar, Vortex, Empyrean }
    private readonly record struct ArmorLight(Plume Style, float Power);

    // A charge sustains fire for the vanguard's lifetime. Residual
    // orange armor tint alone cannot start or prolong a burst.
    private static ArmorLight ChargeFire(in RushPose dash) => new(Plume.Solar,.92f*dash.Blaze);

    private static ArmorLight PlateAura(in WingMotion m, float block, in RushPose dash, float rogue, float phase, float mirrorFlash, ArmorForm passive, out ArmorLight fire)
    {
        // One fire pass even when a block catches a running charge. Leave
        // room for the underlying class while the solar light fades in/out.
        fire=new(Plume.Solar,Math.Max(block,ChargeFire(dash).Power));
        float weight = (1-Math.Max(block,Math.Max(dash.Flame,dash.Blaze))) * (1-rogue);
        if (m.Stardust.Power > 0)
            return new(Plume.Stardust, weight * m.Stardust.Power * (.92f + .08f * m.Stardust.Flash));
        if (m.Wave.Level == 3)
            return new(Plume.Nebula, weight * (.72f + .28f * m.Wave.Seal));
        // Use the existing phase fade and the actual mirrored discharge.
        // The optic has its own weapon filter and stays independent.
        if (phase > 0)
            return new(Plume.Vortex, weight * phase * (.83f + .24f * mirrorFlash));
        // The idle form lights seams only. No cast, charge, sight or smoke.
        return passive switch {
            ArmorForm.Solar => new(Plume.Solar,.64f),
            ArmorForm.Vortex => new(Plume.Vortex,.64f),
            ArmorForm.Nebula => new(Plume.Nebula,.64f),
            ArmorForm.Stardust => new(Plume.Stardust,.64f),
            ArmorForm.Empyrean => new(Plume.Empyrean,.64f),
            _ => default
        };
    }

    // One small quad per socket. Direction and gravity change the plume's
    // handedness, never its root. Frames are sampled, not simulated by Draw.
    private void PlumeAt(ArmorLight light, Vector2 at, int side, int gravity,
        int variant, int frame)
    {
        var flip = (side < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None) |
                   (gravity < 0 ? SpriteEffects.FlipVertically : SpriteEffects.None);
        // Tint the short energy glints for Empyrean without its combat smoke.
        bool crimson=light.Style==Plume.Empyrean;
        int index = (3 * (int)(crimson ? Plume.Solar : light.Style) + variant) * 24 + frame % 24;
        // Shoulders carry the strongest light. Keep the eyes, gloves and
        // sword grip readable when all three silhouettes overlap.
        float alpha = light.Power;
        if (light.Style != Plume.Stardust) {
            if (variant == 0) alpha *= .84f;
            if (variant == 2) alpha *= .76f;
        }
        if (light.Style == Plume.Vortex && alpha < 1f/255f) return;
        // Match the existing Nebula visor / shoulder / greave footprints.
        // Solar's shoulder frame has 60 opaque-equivalent pixels versus
        // 47-49 in the two other banks. Keep the seam as the scale origin.
        Vector2 size=light.Style==Plume.Solar ? variant switch {
            0=>new Vector2(.95f,.98f),
            1=>new Vector2(.84f,.96f),
            _=>new Vector2(.91f,.98f)
        } : Vector2.One;
        Parts.Add(new Piece(ArmorFlare, at, size, 0, flip,
            (crimson ? new Color(255,76,108) : Color.White) * Math.Clamp(alpha, 0f, 1f), index));
    }

    // Reuse the transforms of the actual plates, including the raised
    // helmet, reversed stance, far shoulder, guard lunge and recoil.
    private void SpiritLights(int first, int side, int gravity, float time,
        ArmorLight light, float opacity)
    {
        if (WorldView && Terraria.ModLoader.ModContent.GetInstance<VortexDisplay>()?.ArmorLightOpacity==0) return;
        bool vortex = light.Style == Plume.Vortex;
        float weight = light.Power * (vortex ? 1f : opacity);
        if (weight < 1f/255f) return;
        light = light with { Power = weight };
        int frame = (int)(time * 20f) + 5;
        int end = Parts.Count;
        bool far = true;
        for (int i = first; i < end; ++i) {
            Piece p = Parts[i];
            if (p.Tile is < 0 or >= 12) continue;
            // A stowed shooter materializes one plate at a time. Read its
            // final alpha so the light cannot float above a missing plate.
            var local = vortex ? light with { Power = weight * MathF.Sqrt(p.Tint.A / 255f) } : light;
            Vector2 Seam(float x, float y) =>
                p.At + V(new Vector2(x,y) * p.Scale,side,gravity).RotatedBy(p.Angle);
            if (p.Tile < 4) {
                PlumeAt(local,vortex ? Seam(-7,4) : Seam(-10,6),-side,gravity,2,frame+12);
                PlumeAt(local,vortex ? Seam(7,4) : Seam(10,5),side,gravity,2,frame+19);
            }
            else if (p.Tile < 8) {
                PlumeAt(local,vortex ? Seam(-8,0) : Seam(12,2),vortex ? -side : side,gravity,0,frame);
            }
            else if (far) {
                PlumeAt(local,Seam(6,0),side,gravity,1,frame+15);
                far = false;
            }
            else {
                PlumeAt(local,Seam(-6,0),-side,gravity,1,frame+7);
                break; // Ignore any duplicate plates used for casting highlights.
            }
        }
    }

    // Foreground only, above the actual player's armor even when the
    // apparition is stowed. This pass has no halo or follow offsets.
    public void WearerLights(in WingMotion m, int dir, int gravity, float time,
        float block, RushPose dash=default, float rogue=0, float phase=0,
        float mirrorFlash=0, float phaseVisibility=.5f, ArmorForm form=ArmorForm.Zenith)
    {
        Parts.Clear();
        var passive=ArmorTheme.Passive(form,m,block,dash,rogue,phase);
        var light = PlateAura(m,block,dash,rogue,phase,mirrorFlash,passive,out var fire);
        WearerSeams(m,dir,gravity,time,dash,phase,phaseVisibility,light);
        if(fire.Power>0)WearerSeams(m,dir,gravity,time,dash,phase,phaseVisibility,fire);
    }

    private void WearerSeams(in WingMotion m,int dir,int gravity,float time,
        RushPose dash,float phase,float phaseVisibility,ArmorLight light)
    {
        bool vortex = light.Style == Plume.Vortex;
        float ink = vortex && phase>0 ? MathF.Sqrt(Math.Clamp(phaseVisibility,0f,1f)) : 1-.32f*phase;
        float weight = light.Power * dash.Silhouette * ink;
        if (weight < 1f/255f) return;
        light = light with { Power = weight };
        int frame = (int)(time*20f);
        float lift = m.Aerial.HeadLift;
        var socket = vortex ? new Vector2(-7,-1) : new Vector2(9,1);
        var visor = new Vector2(0,-14) + socket.RotatedBy(-FlightArmor.Pitch*lift);
        Vector2 At(Vector2 offset,bool head=false) =>
            SolarStride.Socket(V(offset,dir,gravity),dash,gravity,head);
        PlumeAt(light,At(visor,true),vortex ? -dir : dir,gravity,0,frame);
        PlumeAt(light,At(new Vector2(-10,-5)),-dir,gravity,1,frame+8);
        PlumeAt(light,At(new Vector2(9,-2)),dir,gravity,1,frame+14);
        PlumeAt(light,At(new Vector2(-8,9)),-dir,gravity,2,frame+17);
        PlumeAt(light,At(new Vector2(9,10)),dir,gravity,2,frame+5);
    }
}
