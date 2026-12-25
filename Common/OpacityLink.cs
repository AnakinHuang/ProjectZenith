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
    private static Mod vanity;
    private static Func<object,int> phaseOpacity;
    private static Func<int> armor;
    private static Func<EquipType,int,int> equipment;
    private static Func<Projectile,int> projectile;
    private static Action<Player,List<DrawData>,int,EquipType?> replacement;
    private static Func<string,bool> layerOverride;

    public override void PostSetupContent()
    {
        if(Main.dedServ)return;
        if(ModLoader.TryGetMod("ProjectileEffectOpacity",out var otc))Connect(otc);
        // EVS and OTC are independent. Resolve a field or property once,
        // then read the current config, even after the user changes presets.
        if(ModLoader.TryGetMod("EquipmentVanitySwitch",out var evs) &&
            evs.GetConfig("EVSClientConfig") is { } cfg) {
            try {
                var arg=Expression.Parameter(typeof(object));
                var member=Expression.PropertyOrField(Expression.Convert(arg,cfg.GetType()),"InvisiblePlayerOpacity");
                if(member.Type!=typeof(int))return;
                phaseOpacity=Expression.Lambda<Func<object,int>>(member,arg).Compile();
                vanity=evs;
            }catch(ArgumentException) { /* Earlier EVS without the opacity setting. */ }
        }
    }

    internal static int Phase(int fallback) => vanity?.GetConfig("EVSClientConfig") is { } cfg
        ? phaseOpacity(cfg) : fallback;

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
        vanity=null;
        phaseOpacity=null;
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
