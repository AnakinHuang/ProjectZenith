using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

// Local feedback only. Piercing shots are still a threat to other players.
// Never destroy, redirect, or edit a projectile's combat or network state.
public sealed class SolarAfterglow : GlobalProjectile
{
    public override bool InstancePerEntity => true;
    public override bool AppliesToEntity(Projectile p,bool lateInstantiation) =>
        lateInstantiation && p.hostile && !p.friendly && !p.trap;
    // Store a launch coordinate, not a living NPC reference. A remote
    // projectile with no parent can still use its initial world position.
    internal float? SourceX { get; private set; }
    public override void OnSpawn(Projectile p,IEntitySource source)
    {
        SourceX=source is EntitySource_Parent { Entity: NPC or Projectile } parent
            ? parent.Entity.Center.X : p.Center.X;
        fading=false;
    }

    private bool fading;
    private uint start;

    internal void Deflect(Projectile p)
    {
        if(!p.hostile || p.friendly || p.trap || p.width>48 || p.height>48 ||
            p.velocity.LengthSquared()<.5f)return;
        start=Main.GameUpdateCount;
        fading=true;
    }

    public override bool PreDraw(Projectile p,ref Color lightColor)
    {
        if(fading) {
            uint age=unchecked(Main.GameUpdateCount-start);
            if(age>=18 || !p.hostile || p.friendly || VortexDisplay.CurrentDetail!=EffectDetail.Full)fading=false;
            else lightColor*=.35f+.65f*ZenithMotion.Ease(((float)age-6f)/12f);
        }
        return true;
    }
}
