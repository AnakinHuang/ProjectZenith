using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

// The reference loadout is a complete set, no prefix, accessories or external
// buffs. Compute once per load. Never resample a held item's modified damage:
// rank, affixes, random rolls and other mods must not feed back into scaling.
public sealed class ZenithRelease : ModSystem
{
    public static float Boost => 1f+Tuning.Gear.SwordBoost/100f;
    public static float EarthTarget => Tuning.Gear.EarthPermille/1000f;
    // Separate Unbound from the 7-tick historical Fractal reference.
    // Changing the emission period affects only dedicated Zenith echoes.
    public const int FirstFractalPeriod = 7;
    public static int UnboundPeriod => Tuning.Gear.SwordPeriod;
    public static int CalamityPeriod => Tuning.Gear.CalSwordPeriod;
    public static int PulsePeriod { get; private set; } = UnboundPeriod;
    public static float DamageFactor { get; private set; } = Boost;
    public static bool EarthTuning { get; private set; }

    private static bool ready;
    internal static void RefreshIfReady(){ if(ready)Refresh(); }
    public override void PostAddRecipes(){ ready=true; Refresh(); }
    private static void Refresh()
    {
        ResetProfile();
        if (ModLoader.HasMod("CalamityMod")) PulsePeriod=CalamityPeriod;
        if (!ModContent.TryFind<ModItem>("CalamityMod/Earth", out var id)) return;
        if (!ContentSamples.ItemsByType.TryGetValue(id.Type, out var earth) ||
            !ContentSamples.ItemsByType.TryGetValue(ItemID.Zenith, out var sword) ||
            earth.damage < 1 || sword.damage < 1 || earth.useAnimation < 1 || sword.useTime < 1)
            return;

        // Same set on both weapons, no Sigil, prefixes or temporary buffs.
        // Count native hits only. Earth's three-use cycle has two arcs,
        // a meteor and its burst. Zenith has one connection per useTime.
        // PZ echo sliders must never feed back into either native weapon.
        var gear=Tuning.Gear;
        float gearCrit=4f+gear.HelmCrit+gear.PlateCrit+gear.LegCrit;
        int earthTicks=Math.Max(1,(int)(earth.useAnimation/(1f+gear.MeleeSpeed/100f)));
        int swordTicks=Math.Max(1,(int)(sword.useTime/Boost));
        float earthCrit=Math.Clamp(earth.crit+gearCrit,0f,100f);
        float swordCrit=Math.Clamp((int)((sword.crit+gearCrit)*Boost),0,100);
        float earthPerTick=earth.damage*(2f+1.2f+1.2f*.75f)*(1f+.01f*earthCrit)/(3f*earthTicks);
        float nativeSword=(1f+.01f*swordCrit)/swordTicks;
        float target=EarthTarget*earthPerTick/nativeSword;
        DamageFactor = Math.Max(Boost, target / sword.damage);
        EarthTuning = true;
    }

    private static void ResetProfile()
    {
        PulsePeriod = UnboundPeriod;
        DamageFactor = Boost;
        EarthTuning = false;
    }

    private static void ClearHands()
    {
        foreach (var p in Main.player)
            if (p != null && p.TryGetModPlayer<ZenithPlayer>(out var state)) state.ClearRelease();
    }
    public override void PreSaveAndQuit() => ClearHands();
    public override void OnWorldUnload() => ClearHands();
    public override void Unload() { ready=false; ResetProfile(); }
}
