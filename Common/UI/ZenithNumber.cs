using System;
using Terraria;
using Terraria.ModLoader;
using Terraria.UI;

namespace ProjectZenith.Common.UI;

public sealed class ZenithNumber : NativeIntegerPrecisionElement
{
    protected override UIElement CreateStepButton(bool plus) => new StepButton(plus);
}

// LMC can edit these ordinary integer properties through its native
// controls. It does not have to load or execute this editor.
public sealed class LiveSettings : ModSystem
{
    public override void PostSetupContent()
    {
        if (Main.dedServ || !ModLoader.TryGetMod("LiveModConfig",out Mod live)) return;
        try {
            if(live.Call("GetScalarEditorApiVersion") is 1 &&
                live.Call("RegisterScalarEditor",Mod,typeof(ZenithNumber),typeof(int)) is not true)
                Mod.Logger.Warn("[PZ] Live Mod Config declined the integer editor.");
        } catch(Exception e) {
            Mod.Logger.Warn("[PZ] Live Mod Config integration unavailable. "+e.GetType().Name);
        }
    }
}
