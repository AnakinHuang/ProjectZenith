using Microsoft.Xna.Framework;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

// The native renderer uses scale to set the muzzle offset and the beam's
// length *before* constructing its two-component draw scale. Change only X
// on that local, for both native passes. Never mutate projectile.scale.
public sealed class PrismWidth : ModSystem
{
    public static bool Installed { get; private set; }
    private delegate void Widen(ref Vector2 scale, Projectile prism);

    public override void Load() => IL_Main.DrawProj_DrawNormalProjs += WidthOnly;
    public override void Unload()
    {
        IL_Main.DrawProj_DrawNormalProjs -= WidthOnly;
        Installed = false;
    }

    public static void Apply(ref Vector2 scale, Projectile p)
    {
        if (p.type == ProjectileID.LastPrismLaser) scale.X *= ZenithLens.Factor(p);
    }

    private void WidthOnly(ILContext il)
    {
        var c = new ILCursor(il);
        int local = -1;
        Installed = false;
        if (!c.TryGotoNext(i=>i.MatchLdcI4(ProjectileID.LastPrismLaser)) ||
            !c.TryGotoNext(i=>i.MatchCallOrCallvirt<Projectile>("GetLastPrismHue")) ||
            !c.TryGotoNext(MoveType.Before, i=>i.MatchLdarg(1),
                i=>i.MatchLdfld<Projectile>("scale"), i=>i.MatchCall<Vector2>(".ctor")))
            return;
        var addr = c.Prev;
        while (addr != null && addr.OpCode == OpCodes.Nop) addr = addr.Previous;
        if (addr == null || !addr.MatchLdloca(out local) || local < 0 || il.Body.Variables[local].VariableType.FullName != typeof(Vector2).FullName)
            return;
        c.Index += 3;
        c.Emit(OpCodes.Ldloca, il.Body.Variables[local]);
        c.Emit(OpCodes.Ldarg_1);
        c.EmitDelegate<Widen>(Apply);
        Installed = true;
    }
}
