using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectZenith.Common;

public enum Arsenal : byte { Rifle, Bow, Rocket, Flame, Pulse }

// Copy value data at creation, never read a projectile slot six ticks later.
// The engine can already have killed and recycled that slot.
public readonly record struct RoundSeed(int Type, Vector2 Start, Vector2 Velocity, Vector3 AI,
    int Extra, int ArmorPiercing, float Scale, bool Tiles, bool Native, bool RemoteOrigin);

public readonly record struct MirrorRound(int Gun, Arsenal Style, Vector2 Direction, float Speed,
    int Damage, int Critical, float Knockback, float Spread, bool Phased,
    RoundSeed Seed=default, Vector2? Target=null, ulong Tick=0);

// Each original projectile is replayed once at its own delay. Only shots
// from the same tick share a muzzle and an integer rounding remainder.
public sealed class MirrorLedger
{
    public const int Delay = 6, Hold = 24;
    public static int NormalPercent => Tuning.Gear.Mirror;
    public static int PhasePercent => Tuning.Gear.PhaseMirror;
    private readonly Queue<MirrorRound> pending = new();
    private ulong tick;
    private int gun;
    private bool phased;
    private Vector2 aim;
    private Vector2? cursor;
    public bool Pending => pending.Count>0;
    public int Count => pending.Count;
    public bool Due(ulong now) => pending.TryPeek(out var head) && now>=head.Tick && now-head.Tick>=Delay;
    public void Clear()
    {
        pending.Clear();
        gun=0;
        cursor=null;
    }

    public static float Ease(float t)
    {
        t=Math.Clamp(t,0f,1f);
        return t*t*(3-2*t);
    }

    public bool Capture(ulong now,int item,Arsenal kind,Vector2 bearing,Vector2 travel,
        int damage,int critical,float kick,bool phase,RoundSeed seed=default,Vector2? focus=null)
    {
        if (item<=0 || damage<=0 || !float.IsFinite(travel.LengthSquared()) ||
            !float.IsFinite(bearing.LengthSquared()) || !float.IsFinite(kick) ||
            !float.IsFinite(seed.Start.LengthSquared()) || !float.IsFinite(seed.AI.LengthSquared())) return false;
        float speed=travel.Length();
        if (speed<.0001f && bearing.LengthSquared()<.0001f) return false;
        if (!Pending || tick!=now || gun!=item || phased!=phase) {
            tick=now;
            gun=item;
            phased=phase;
            aim=bearing.LengthSquared()>.0001f?Vector2.Normalize(bearing):Vector2.Normalize(travel);
            cursor=focus;
        }
        Vector2 ray=speed>.0001f ? travel/speed : aim;
        float angle=MathF.Atan2(aim.X*ray.Y-aim.Y*ray.X,Vector2.Dot(aim,ray));
        pending.Enqueue(new MirrorRound(item,kind,aim,speed,damage,Math.Clamp(critical,0,100),kick,
            angle,phase,seed with {Velocity=travel},cursor,now));
        return true;
    }

    public int Take(ulong now,List<MirrorRound> result)
    {
        result.Clear();
        if (!Due(now)) return 0;
        var first=pending.Peek();
        int remainder=50;
        int percent=first.Phased?PhasePercent:NormalPercent;
        bool damage=false;
        while(pending.TryPeek(out var entry)&&entry.Tick==first.Tick&&entry.Gun==first.Gun&&entry.Phased==first.Phased){
            pending.Dequeue();
            long scaled=(long)entry.Damage*percent+remainder;
            int share=(int)Math.Min(int.MaxValue,scaled/100);
            remainder=(int)(scaled%100);
            damage|=share>0;
            result.Add(entry with {Damage=share});
        }
        // Keep the old one-point minimum per burst, never per pellet.
        if(!damage)result[0]=result[0] with {Damage=1};
        return result.Count;
    }
}

// Same player pose for observers and for the owner. Hidden and opacity settings
// change the ink only, never the muzzle geometry, ammo or projectile damage.
public readonly record struct MirrorPose(int Gun, Arsenal Style, Vector2 Aim, float Raise,
    float Flash, float Recoil, float Draw, float Phase)
{
    public bool Visible => Raise > 0 && Gun > 0;
    public int Facing => Aim.X < 0 ? -1 : 1;
}

public sealed class MirrorGesture
{
    private int gun;
    private Arsenal style;
    private Vector2 aim;
    private ulong first, start, flash, recent;
    private bool fired;
    public void Reset() { gun = 0; fired = false; }

    public void Lift(ulong now, int item, Arsenal kind, Vector2 bearing)
    {
        if (item <= 0 || bearing.LengthSquared() < .0001f || !float.IsFinite(bearing.LengthSquared())) return;
        if (gun != item || now - recent >= MirrorLedger.Hold + 9) {
            first = now;
            fired = false;
        }
        gun = item;
        style = kind;
        start = recent = now;
        aim = Vector2.Normalize(bearing);
    }
    public void Fire(ulong now, MirrorRound shot)
    {
        if (gun != shot.Gun) {
            Lift(now,shot.Gun,shot.Style,shot.Direction);
            first = now >= MirrorLedger.Delay ? now - MirrorLedger.Delay : 0;
        }
        aim = shot.Direction;
        recent = flash = now;
        fired = true;
    }
    public MirrorPose At(ulong now,float phase)
    {
        if (gun == 0 || now - recent >= MirrorLedger.Hold + 9)
            return new MirrorPose(0, default, Vector2.UnitX, 0, 0, 0, 0, phase);
        var opacity = MirrorLedger.Ease((now-first+1)/6f) *
            (1f - MirrorLedger.Ease(((float)(now-recent)-MirrorLedger.Hold)/9f));
        float age = fired ? now-flash : 100;
        float flare = MathF.Max(0, 1f - age / 5f);
        float kick = 1 - MirrorLedger.Ease(age / 7f);
        float draw = style == Arsenal.Bow && (!fired || start > flash) ?
            MirrorLedger.Ease((now-start+1)/6f) : 0f;
        return new MirrorPose(gun,style,aim,opacity,flare,kick,draw,phase);
    }
}

