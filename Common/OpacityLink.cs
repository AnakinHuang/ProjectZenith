using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
using ProjectZenith.Items;

namespace ProjectZenith.Common;

// All decisions belong to the viewer. Never consult this bridge for
// collision, projectile ownership, the summon clock or network state.
public sealed class OpacityLink : ModSystem
{
    private static Func<int?> evsPhase;
    private static Func<(int? Opacity, bool Preferred)> otcPhase;
    private static Func<int> armor;
    private static Func<EquipType,int,int> equipment;
    private static Func<Projectile,int> projectile;
    private static Action<Player,List<DrawData>,int,EquipType?> replacement;
    private static Func<string,bool> layerOverride;

    public override void PostSetupContent()
    {
        if (Main.dedServ) return;
        // The two phase links borrow only the local opacity slider. The
        // effects bridge and vanilla invisibility rendering stay independent.
        if (ModLoader.TryGetMod("EquipmentVanitySwitch", out var evs) &&
            evs.GetConfig("EVSClientConfig") is { } vanity &&
            Reader<int>(vanity, "InvisiblePlayerOpacity") is { } evsOpacity) {
            evsPhase = () => evs.GetConfig("EVSClientConfig") is { } cfg ? evsOpacity(cfg) : null;
        }
        if (!ModLoader.TryGetMod("ProjectileEffectOpacity", out var otc)) return;
        Connect(otc);
        if (otc.GetConfig("OpacityConfig") is { } opacity &&
            Reader<int>(opacity, "InvisiblePlayerOpacity") is { } otcOpacity) {
            var enabled = Reader<bool>(opacity, "Enabled");
            var prefer = Reader<bool>(opacity, "PreferOtcInvisibleSelf");
            otcPhase = () => {
                if (otc.GetConfig("OpacityConfig") is not { } cfg || enabled?.Invoke(cfg) == false)
                    return default;
                return (otcOpacity(cfg), prefer?.Invoke(cfg) == true);
            };
        }
    }

    // Bind each available field/property once. A preset switch can replace
    // the config instance, so the delegates above always fetch the live one.
    private static Func<object,T> Reader<T>(object config, string name)
    {
        try {
            var arg = Expression.Parameter(typeof(object));
            var member = Expression.PropertyOrField(Expression.Convert(arg, config.GetType()), name);
            return member.Type == typeof(T) ? Expression.Lambda<Func<object,T>>(member, arg).Compile() : null;
        } catch (ArgumentException) {
            return null;
        }
    }

    internal static int Phase(int fallback, bool followEVS, bool followOTC)
    {
        var otc = followOTC && otcPhase != null ? otcPhase() : default;
        if (otc.Preferred && otc.Opacity is int chosen) return chosen;
        if (followEVS && evsPhase?.Invoke() is int evs) return evs;
        return otc.Opacity ?? fallback;
    }

    private void Connect(Mod otc)
    {
        try {
            if (otc.Call("GetRenderOpacityV1") is not ValueTuple<Func<int>,Func<EquipType,int,int>,
                Func<Projectile,int>,Action<Player,List<DrawData>,int,EquipType?>,Func<string,bool>> readers)
                return;
            (armor,equipment,projectile,replacement,layerOverride)=readers;
            otc.Call("RegisterApparitionWhipV1",Mod,(Func<Projectile,bool>)Issued);
        } catch(Exception ex) {
            Reset();
            Mod.Logger.Warn("OTC render bridge unavailable. "+ex.GetType().Name);
        }
    }

    private static void Reset()
    {
        armor=null;
        equipment=null;
        projectile=null;
        replacement=null;
        layerOverride=null;
    }
    public override void Unload()
    {
        Reset();
        evsPhase=null;
        otcPhase=null;
    }

    internal static bool Enabled => armor!=null && !Main.dedServ &&
        ModContent.GetInstance<VortexDisplay>()?.FollowOTC==true;
    private static bool Issued(Projectile p) => Enabled && NativeLash.Own(p);
    internal static float Shot(Projectile p) => Enabled ? projectile(p)*.01f : 1f;
    internal static float Effects => Enabled ? armor()*.01f : 1f;
    internal static float Glow(Projectile p) => Enabled ? Math.Min(armor(),projectile(p))*.01f : 1f;
    internal static float Foreground => Enabled && !layerOverride("ProjectZenith/ParryLayer") ? armor()*.01f : 1f;
    internal static (float Effects,float Wings) Back => Enabled && !layerOverride("ProjectZenith/ApparitionLayer")
        ? (armor()*.01f,equipment(EquipType.Wings,ZenithWings.RegisteredSlot)*.01f) : (1f,1f);
    internal static void Replaced(Player p,List<DrawData> data,int index,EquipType? slot)
    {
        if (Enabled) replacement(p,data,index,slot);
    }
}
