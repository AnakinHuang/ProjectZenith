using System;
using Microsoft.Xna.Framework;
using Terraria;

namespace ProjectZenith.Common;

// One resolver per defender. Only confirmed hits update contact history.
// A damage hook can stop or reflect a projectile before OnHit runs.
internal struct ParryDirection
{
    private Entity pending, last;
    private uint preparedAt, lastAt;
    private int pendingId, pendingSide, lastId, lastSide;

    private static int Key(Entity e) => e is Projectile shot ? shot.identity : ((NPC)e).type;

    public void Prepare(Player defender, Entity attacker)
    {
        pending=attacker;
        pendingId=Key(attacker);
        preparedAt=Main.GameUpdateCount;
        pendingSide=Resolve(defender,attacker);
    }

    public int Confirm(Player defender, Entity attacker, int knockback)
    {
        int id=Key(attacker);
        int side=ReferenceEquals(pending,attacker) && pendingId==id && preparedAt==Main.GameUpdateCount
            ? pendingSide : Resolve(defender,attacker);
        pending=null;
        // Knockback can be inverted or computed after crossing the player.
        // Use it only if the attack has no discernible horizontal origin.
        if(side==0)side=knockback!=0 ? -Math.Sign(knockback) : defender.direction<0 ? -1 : 1;
        last=attacker;
        lastId=id;
        lastSide=side;
        lastAt=Main.GameUpdateCount;
        return side;
    }

    private readonly int Resolve(Player defender, Entity attacker)
    {
        float x=defender.Center.X;
        float dx=attacker.Center.X-x;
        // Limit hysteresis to the small overlap at the player's center.
        // It cannot lock out a second enemy or an actual returning shot.
        float overlap=Math.Clamp(defender.width*.4f,3f,10f);
        bool recent=ReferenceEquals(last,attacker) && lastId==Key(attacker) &&
                    unchecked(Main.GameUpdateCount-lastAt)<=90;
        if(attacker is Projectile shot) {
            // Even the previous sub-update may be on the far side. A
            // lateral shot coming from the left always travels right.
            var v=shot.velocity;
            if(v.LengthSquared()<.0025f)v=shot.oldVelocity;
            if(MathF.Abs(v.X)>MathF.Max(.04f,MathF.Abs(v.Y)*.10f))return v.X>0 ? -1 : 1;

            // Near-vertical, stationary or scripted attacks can have no
            // useful velocity. Prefer their offset or recorded emitter.
            if(MathF.Abs(dx)>overlap)return Math.Sign(dx);
            if(recent)return lastSide;
            if(shot.TryGetGlobalProjectile<SolarAfterglow>(out var fx) &&
                fx.SourceX is float origin && MathF.Abs(origin-x)>1f)return Math.Sign(origin-x);
        } else {
            if(MathF.Abs(dx)>overlap)return Math.Sign(dx);
            if(recent)return lastSide;
        }

        // Contact with a moving NPC, or a projectile repositioned by AI.
        // Never infer a left-side hit from the uninitialized world origin.
        if(attacker.oldPosition!=Vector2.Zero) {
            float previous=attacker.oldPosition.X+attacker.width*.5f-x;
            if(MathF.Abs(previous)>1f && MathF.Abs(previous-dx)<96f)return Math.Sign(previous);
        }
        if(MathF.Abs(dx)>.25f)return Math.Sign(dx);
        if(attacker is NPC && MathF.Abs(attacker.velocity.X)>.05f)
            return attacker.velocity.X>0 ? -1 : 1;
        return 0;
    }
}
