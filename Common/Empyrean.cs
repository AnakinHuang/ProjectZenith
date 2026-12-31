using System;
using System.Reflection;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

// The meter, strike thresholds, cost and attack-specific multipliers belong
// to Calamity. Do not introduce a second meter or substitute a full bar test.
public sealed class Empyrean : ModSystem
{
    static Mod cal;
    static ModPlayer template;
    static FieldInfo recovery, power, ui;
    public static DamageClass Rogue { get; private set; }
    public static bool Available => cal != null && Rogue != null;
    public override void PostSetupContent()
    {
        if (!ModLoader.TryGetMod("CalamityMod", out var mod) ||
            !mod.TryFind<DamageClass>("RogueDamageClass", out var rogue) ||
            !mod.TryFind("CalamityPlayer",out template)) return;
        cal=mod; Rogue=rogue;
        FieldInfo Find(string name, Type type) {
            var f=template.GetType().GetField(name,BindingFlags.Public|BindingFlags.Instance);
            return f?.FieldType==type && !f.IsInitOnly ? f : null;
        }
        ui=Find("stealthUIAlpha",typeof(float));
        recovery=Find("accStealthGenBoost",typeof(float));
        power=Find("bonusStealthDamage",typeof(double));
        if (power==null || recovery==null) Mod.Logger.Warn("Optional stealth modifiers unavailable on this Calamity build.");
    }
    public override void Unload() { cal=null; Rogue=null; template=null; ui=recovery=power=null; }

    internal static void Equip(Player p)
    {
        if (!Available || !p.TryGetModPlayer(template,out ModPlayer role)) return;
        cal.Call("SetWearingRogueArmor",p,true);
        cal.Call("AddMaxStealth",p,Tuning.Gear.Stealth/100f);
        cal.Call("AddRogueVelocity",p,Tuning.Gear.RogueSpeed/100f);
        if (recovery?.GetValue(role) is float r) recovery.SetValue(role,r+Tuning.Gear.StealthRegen/100f);
        if (power?.GetValue(role) is double v) power.SetValue(role,v+Tuning.Gear.StealthPower/100d);
    }
    // A prefix can augment an existing stealth meter without claiming that
    // an unrelated armor set provides rogue armor or makes strikes ready.
    internal static void ReforgeStealth(Player p, float max, float regen)
    {
        if (!Available || !p.TryGetModPlayer(template, out ModPlayer role)) return;
        if (max > 0) cal.Call("AddMaxStealth", p, max / 100f);
        if (regen > 0 && recovery?.GetValue(role) is float current)
            recovery.SetValue(role, current + regen / 100f);
    }

    internal static void KeepMeter(Player p)
    {
        // StealthUI still owns visibility settings, location and readiness.
        // Keep its empty track visible even during sustained rogue fire.
        if (ui!=null && p.TryGetModPlayer(template,out ModPlayer role) && ui.GetValue(role) is float alpha && alpha<1)
            ui.SetValue(role,Math.Min(1,alpha+.09f));
    }
    public static bool Ready(Player p) => Native(p.HeldItem) && cal.Call("CanStealthStrike",p) is true;
    public static float Charge(Player p) => Available && cal.Call("GetMaxStealth",p) is float max && max>0 &&
        cal.Call("GetCurrentStealth",p) is float now ? MathHelper.Clamp(now/max,0,1) : 0;
    internal static bool Strike(Projectile p) => Available && cal.Call("GetStealthProjectile",p) is true;
    public static bool Weapon(Item item) => CombatAffinity.Weapon(item) == Affinity.Empyrean;
    internal static bool Native(Item item) => Available && Weapon(item) && item.CountsAsClass(Rogue) &&
        item.DamageType != DamageClass.Throwing;
    internal static bool Compatible(Item item) => Weapon(item) && !Native(item);
    internal static bool Launched(Item item) => Native(item) && item.ModItem!=null && item.shoot>0;

    public static float Near => Tuning.Gear.RogueRange*Ascent.Range(Ascent.Rank);
    public static float Far => Tuning.Gear.StealthRange*Ascent.Range(Ascent.Rank);
    public static float LockRange(bool stealth) => stealth ? Far : Near;
    // Manual hits keep their original reach even with guidance disabled.
    internal static float HitRange(bool stealth) => Math.Max(2000f, LockRange(stealth));
    public static bool Valid(Player p,int index,float range) => range>0 &&
        (uint)index<Main.maxNPCs && ApparitionFocus.Hostile(p,Main.npc[index]) &&
        Main.npc[index].DistanceSQ(p.Center)<=range*range;

    // Explicit aim at a hit box wins over a distant manual summon mark.
    // Rank the remainder by angular error and cursor distance. No OS input.
    public static int Pick(Player p,Vector2 aim,bool stealth,bool los=true,int previous=-1)
    {
        float range=LockRange(stealth);
        if (range<=0) return -1;
        if (!float.IsFinite(aim.LengthSquared())) return -1;
        Vector2 dir=(aim-p.Center).SafeNormalize(Vector2.UnitX*p.direction);
        float best=float.PositiveInfinity;
        int choice=-1;
        foreach (var n in Main.ActiveNPCs) {
            float distance=n.Distance(p.Center);
            if (distance>range || !ApparitionFocus.Hostile(p,n)) continue;
            float angle=Vector2.Dot(dir,(n.Center-p.Center).SafeNormalize(dir));
            float cursor=Vector2.Distance(aim,n.Hitbox.ClosestPointInRect(aim));
            bool marked=n.whoAmI==p.MinionAttackTargetNPC;
            if (angle<.50f && !marked && cursor>32) continue;
            float score=cursor<=32 ? -3000+cursor : marked ? -2000 :
                (1-angle)*1100 + cursor*.32f + distance*.12f - (previous==n.whoAmI?48:0);
            if (score>=best || los && !Collision.CanHitLine(p.Center,1,1,n.position,n.width,n.height)) continue;
            best=score;
            choice=n.whoAmI;
        }
        return choice;
    }
    public static Vector2 Lead(Vector2 origin, NPC n, float speed)
    {
        var lead=n.velocity*Math.Min(18,n.Distance(origin)/Math.Max(1,speed));
        return n.Center+(lead.LengthSquared()>96*96 ? lead.SafeNormalize(Vector2.Zero)*96 : lead);
    }
    public static Vector2 Bend(Vector2 speed,Vector2 delta,bool stealth,float factor=1f)
    {
        if (speed.LengthSquared()<.001f || delta.LengthSquared()<.001f) return speed;
        float angle=MathHelper.WrapAngle(delta.ToRotation()-speed.ToRotation());
        float turn=MathHelper.ToRadians(stealth?5:3)*factor;
        return speed.RotatedBy(MathHelper.Clamp(angle,-turn,turn));
    }
}
