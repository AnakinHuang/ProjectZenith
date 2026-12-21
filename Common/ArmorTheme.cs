using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

public enum ArmorForm { Zenith, Solar, Vortex, Nebula, Stardust, Empyrean }

// A client's fallback for shared materials. It never manufactures a
// gameplay pose. Use exactly the same vetoes in all three rendering passes.
public static class ArmorTheme
{
    public static ArmorForm Passive(ArmorForm form, in WingMotion m, float block,
        in RushPose dash, float rogue, float phase)
    {
        if (form==ArmorForm.Zenith || block>0 || dash.Visible || rogue>0 || phase>0 ||
            m.Stardust.Power>0 || m.Wave.Level>0 || m.Wave.Power>0 ||
            m.Wave.Spirit>0 || m.Wave.Armor>0 || m.Wave.Visor>0 || m.Wave.Hand>0 || m.Cast>0)
            return ArmorForm.Zenith;
        return form is >=ArmorForm.Solar and <=ArmorForm.Empyrean ? form : ArmorForm.Zenith;
    }

    internal static int Tone(ArmorForm form) => form switch {
        ArmorForm.Solar => 18, ArmorForm.Vortex => -9, ArmorForm.Nebula => 9,
        ArmorForm.Stardust => StardustLight.Bank+9,
        ArmorForm.Empyrean => CelestialRig.BloodBank+9, _ => 0
    };
}

public sealed partial class CelestialRig
{
    // The shared halo, sockets, plates and grips use the existing atlases.
    // Attack motifs, vortex optics, smoke, the sword and telegraphs stay native.
    private void TintCommon(int first, ArmorForm form)
    {
        int tone=ArmorTheme.Tone(form);
        if (tone==0) return;
        for (int i=first; i<Parts.Count; i++) {
            var p=Parts[i];
            if (p.Palette==0 && (p.Tile is >=0 and <=28 || p.Tile>=Halo && p.Tile<SweepFrame))
                Parts[i]=p with { Palette=tone };
        }
    }
}

public sealed partial class CelestialArt
{
    internal static void WearTheme(List<DrawData> entries, ArmorForm form)
    {
        // Use only the color atlas, including for Vortex. No phase alpha,
        // player.stealth, aggro or corresponding afterimage is applied here.
        var ink=form switch {
            ArmorForm.Solar => sunArmor, ArmorForm.Vortex => veil,
            ArmorForm.Nebula => regalia, ArmorForm.Stardust => stellarSuit,
            ArmorForm.Empyrean => bloodSuit, _ => null
        };
        if (ink!=null) RecolorArmor(entries,9,9,helmet.Value,plate.Value,ink.Value);
    }
}

// While in a world the config shows the same local character choice as
// /pz hide and the keybind. Restore the menu preference on leaving.
public sealed class AppearanceSession : ModSystem
{
    private static bool? menuHidden;
    internal static void Enter(ZenithPlayer state)
    {
        if (Main.dedServ || state.Player.whoAmI!=Main.myPlayer) return;
        var cfg=ModContent.GetInstance<VortexDisplay>();
        menuHidden??=cfg.HideApparition;
        if (state.HasHiddenChoice) cfg.HideApparition=state.Hidden;
        else state.SetHidden(menuHidden.Value,false);
    }

    internal static void Apply(VortexDisplay cfg)
    {
        if (menuHidden==null || Main.gameMenu || Main.dedServ ||
            !Main.LocalPlayer.TryGetModPlayer<ZenithPlayer>(out var state)) return;
        if (state.Hidden!=cfg.HideApparition) state.SetHidden(cfg.HideApparition,true);
    }

    public override void OnWorldUnload()
    {
        if (menuHidden is bool value && ModContent.GetInstance<VortexDisplay>() is {} cfg)
            cfg.HideApparition=value;
        menuHidden=null;
    }
    public override void Unload() => menuHidden=null;
}
