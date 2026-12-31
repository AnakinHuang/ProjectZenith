using System;
using Microsoft.Xna.Framework;
using Terraria;

namespace ProjectZenith.Common;
public sealed partial class TrialBlade {
    private bool terminal,traced;
    private Vector2 flightFrom;

    // Preserve launch timing, then let the outward wave cross the whole field.
    // No extra projectiles, extra updates, homing, or lingering trails
    // that deal damage. Typhoons finish their turn rather than orbiting forever.
    internal static Vector2 AdvanceSpell(Vector2 v,int stage,int age){
        if(stage==2&&v.LengthSquared()<196)v*=1.043f;
        if(age<=24){
            if(stage==4)v=v.RotatedBy(.042f*MathF.Cos(age*.18f));
            if(stage==6)v=v.RotatedBy(.017f);
        }else{
            float speed=v.Length();
            if(speed>.001f)v*=Math.Min(speed+1.68f,76)/speed;
        }
        return v;
    }
    private void Travel(int stage,int t){
        flightFrom=Projectile.Center;traced=true;
        var v=AdvanceSpell(Projectile.velocity,stage,t);
        if(DuelField.Bounded){
            float speed=v.Length();
            var d=v.SafeNormalize(Vector2.UnitX);
            float span=DuelField.Limit(flightFrom,d,speed+1);
            if(span<=speed+.05f){
                // Finish the last swept collision inside the wall before
                // retiring on the next tick. PostAI must not eat this step.
                v=d*Math.Max(0,span-.05f);
                terminal=true;
            }
        }
        Projectile.velocity=v;
    }
}