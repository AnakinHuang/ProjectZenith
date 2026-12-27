using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using MonoMod.RuntimeDetour;
using Terraria;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

internal enum ScaleEffect : byte { None, Boost, Tired }

// Optional data access only. Keep the other mods' effects, timers and input
// settings intact. No dependency instance is retained across a mod reload.
public sealed class RushIntegration : ModSystem
{
    private static Mod cal;
    private static ModPlayer role,soul;
    private static FieldInfo diamond,spirit,shell,turtle,reaver;
    private static ModPlayer scales;
    private static FieldInfo scalesOn,tired,fatigue,recoverTimer;
    private static int fatigueCost,maxFatigue,recoverTime;
    private static PropertyInfo fargoDash;
    private static readonly Dictionary<object,int> dashKinds=new();
    private static Func<Player,StatModifier> best;
    private static Func<Player,string,bool> cooling;
    private static Func<Player,int> dodge;
    private static Func<Player,bool> jungle,monk,shinobi,spooky,crystal;
    private static Func<Player,int> monkDamage;
    private static FieldInfo shadowTimer;
    private static int firstStrike;
    private static MethodInfo cooldown;
    private static Func<ModKeybind> key;
    private static int deepType,spiritType,veilType,flame,inferno,riptide,crunch;
    private Hook manager;
    private const BindingFlags Static=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static;

    public override void PostSetupContent()
    {
        // A changed optional ABI must not prevent the base suit from loading.
        try { BindCalamity(); }
        catch (Exception e) { Mod.Logger.Warn($"Calamity dash integration incomplete: {e.GetType().Name}"); }
        try { BindFargo(); }
        catch (Exception e) { Mod.Logger.Warn($"Fargo dash integration incomplete: {e.GetType().Name}"); }
    }

    private void BindCalamity()
    {
        if (ModLoader.TryGetMod("CalamityMod",out cal) && cal.TryFind("CalamityPlayer",out role)) {
            Type utils=cal.Code.GetType("CalamityMod.CalamityUtils");
            key=cal.Code.GetType("CalamityMod.CalamityKeybinds")?.GetProperty("DashHotkey",Static)?
                .GetMethod?.CreateDelegate<Func<ModKeybind>>();
            best=utils?.GetMethod("GetBestClassDamage",new[]{typeof(Player)})?.CreateDelegate<Func<Player,StatModifier>>();
            cooling=utils?.GetMethod("HasCooldown",new[]{typeof(Player),typeof(string)})?.CreateDelegate<Func<Player,string,bool>>();
            dodge=utils?.GetMethod("ComputeDodgeIFrames",new[]{typeof(Player)})?.CreateDelegate<Func<Player,int>>();
            cooldown=utils?.GetMethod("AddCooldown",new[]{typeof(Player),typeof(string),typeof(int),typeof(bool),typeof(object[])});
            int Shot(string name) => cal.TryFind<ModProjectile>(name,out var shot)?shot.Type:0;
            int Buff(string name) => cal.TryFind<ModBuff>(name,out var buff)?buff.Type:0;
            deepType=Shot("DiamondOfTheDeepProjectile"); spiritType=Shot("AmuletEnergy"); veilType=Shot("SandCloakVeil");
            flame=Buff("HolyFlames"); inferno=Buff("GodSlayerInferno"); riptide=Buff("RiptideDebuff"); crunch=Buff("ArmorCrunch");
            FieldInfo Field(string name,Type type) {
                var field=role.GetType().GetField(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
                return field?.FieldType==type && !field.IsInitOnly ? field : null;
            }
            diamond=Field("dOfTheDeepTimer",typeof(int)); spirit=Field("sSpiritAmuletTimer",typeof(int));
            shell=Field("giantShellPostHit",typeof(int)); turtle=Field("tortShellPostHit",typeof(int));
            reaver=Field("reaverSpeed",typeof(bool));
            BindScales();
            Mod.Logger.Info($"Rush Calamity {cal.Version}: key={key!=null}, damage={best!=null}, scarf={ScarfReady}, "+
                $"orbits={OrbitsReady}, debuffs={DebuffsReady}, scales={scales!=null}");
        }
    }

    private static void BindScales()
    {
        if (!cal.TryFind<ModPlayer>("OldDukeScalesPlayer",out var effect) ||
            !cal.TryFind<ModItem>("OldDukeScales",out var item)) return;
        var type=effect.GetType();
        FieldInfo Instance(string name,Type expected) {
            var f=type.GetField(name,BindingFlags.Instance|BindingFlags.Public);
            return f?.FieldType==expected && !f.IsInitOnly ? f : null;
        }
        int Setting(string name) => item.GetType().GetField(name,Static)?.GetValue(null) is int n ? n : 0;
        scalesOn=Instance("OldDukeScalesOn",typeof(bool));
        tired=Instance("IsTired",typeof(bool));
        fatigue=Instance("Fatigue",typeof(int));
        recoverTimer=Instance("RecoverTimer",typeof(int));
        fatigueCost=Setting("DashFatigueIncrease");
        maxFatigue=Setting("MaxFatigue");
        recoverTime=Setting("RecoverTime");
        if (scalesOn!=null && tired!=null && fatigue!=null && recoverTimer!=null &&
            fatigueCost>0 && maxFatigue>=fatigueCost && recoverTime>0) scales=effect;
    }

    // Calamity normally charges the first frame of dashDelay == -1. Our
    // movement never sets that flag. Debit its real meter once at takeoff,
    // leaving the bar, exhaustion transition, sound and recovery to Calamity.
    internal static ScaleEffect Scales(Player p,bool spend)
    {
        if (scales==null || !p.TryGetModPlayer(scales,out ModPlayer mp)) return ScaleEffect.None;
        // The native penalty survives removing the accessory.
        if (tired.GetValue(mp) is true) return ScaleEffect.Tired;
        if (scalesOn.GetValue(mp) is not true) return ScaleEffect.None;
        if (spend) {
            int value=(int)fatigue.GetValue(mp);
            fatigue.SetValue(mp,Math.Clamp(value,0,maxFatigue-fatigueCost)+fatigueCost);
            recoverTimer.SetValue(mp,recoverTime);
        }
        return ScaleEffect.Boost;
    }

    private void BindFargo()
    {
        if (!ModLoader.TryGetMod("FargowiltasSouls",out var souls) || !souls.TryFind("FargoSoulsPlayer",out soul)) return;
        // Bind by the current owner's callable signature. An update to a separate
        // accessory effect must not prevent arbitration of the two dash inputs.
        var dashType=souls.Code.GetType("FargowiltasSouls.Core.Systems.DashManager");
        var method=dashType?.GetMethod("ManageDashes",Static|BindingFlags.DeclaredOnly,null,new[]{typeof(Player)},null);
        if (dashType?.Assembly==souls.Code && method?.ReturnType==typeof(void) && method.IsStatic &&
            !method.ContainsGenericParameters && method.GetMethodBody()!=null)
            manager=new Hook(method,(Action<Action<Player>,Player>)Manage);
        else Mod.Logger.Warn("Unknown Fargo dash manager, keeping original handling.");

        // Map semantic names to PZ bonuses once. Unknown kinds
        // get the base suit dash even if the upstream enum has been reordered.
        var selection=soul.GetType().GetProperty("FargoDash",BindingFlags.Instance|BindingFlags.Public);
        if (selection?.CanRead==true && selection.GetIndexParameters().Length==0 &&
            selection.PropertyType.IsEnum && selection.PropertyType.Assembly==souls.Code) {
            string[] kinds={"None","Shadow","Supersonic","Valhalla","Monk","Jungle","Crystal","DeerSinew"};
            for (int i=0;i<kinds.Length;i++)
                if (Enum.TryParse(selection.PropertyType,kinds[i],out object value))
                    dashKinds.TryAdd(value,i);
            if (dashKinds.Count>0) fargoDash=selection;
        }
        const string enchants="FargowiltasSouls.Content.Items.Accessories.Enchantments.";
        var has=souls.Code.GetType("FargowiltasSouls.Core.AccessoryEffectSystem.AccessoryEffectLoader")?.GetMethods(Static)
            .FirstOrDefault(m=>m.Name=="HasEffect" && m.IsGenericMethodDefinition && m.GetGenericArguments().Length==1 &&
                m.ReturnType==typeof(bool) && m.GetParameters() is [{ParameterType:var t}] && t==typeof(Player));
        Func<Player,bool> Effect(string name) => souls.Code.GetType(enchants+name) is Type type
            ? has?.MakeGenericMethod(type).CreateDelegate<Func<Player,bool>>() : null;
        jungle=Effect("JungleDashCooldownEffect");
        monk=Effect("MonkDashEffect"); shinobi=Effect("ShinobiDashEffect");
        spooky=Effect("SpookyEffect"); crystal=Effect("CrystalAssassinDash");
        firstStrike=souls.TryFind<ModBuff>("FirstStrikeBuff",out var buff)?buff.Type:0;
        monkDamage=souls.Code.GetType(enchants+"MonkDashEffect")?
            .GetMethod("BaseDamage",Static,null,new[]{typeof(Player)},null)?.CreateDelegate<Func<Player,int>>();
        shadowTimer=soul.GetType().GetField("IFrameDashTimer",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
        Mod.Logger.Info($"Rush Fargo {souls.Version}: manager={manager!=null}, selection={fargoDash!=null}, effects={FargoReady}");
    }

    public override void Unload()
    {
        manager?.Dispose(); manager=null;
        cal=null; role=soul=null; diamond=spirit=shell=turtle=reaver=null;
        scales=null; scalesOn=tired=fatigue=recoverTimer=null;
        fatigueCost=maxFatigue=recoverTime=0;
        dashKinds.Clear(); fargoDash=null; best=null; cooling=null; cooldown=null; key=null; jungle=null; dodge=null;
        monk=shinobi=spooky=crystal=null; monkDamage=null; shadowTimer=null; firstStrike=0;
        deepType=spiritType=veilType=flame=inferno=riptide=crunch=0;
    }
    private static void Manage(Action<Player> original,Player player)
    {
        if (!player.TryGetModPlayer<ZenithRush>(out var dash) || !dash.ReplacesDash) original(player);
    }
    internal static bool Hotkey => key?.Invoke()?.JustPressed==true;
    internal static int Fargo(Player p) => fargoDash!=null && p.TryGetModPlayer(soul,out ModPlayer mp) &&
        fargoDash.GetValue(mp) is object value && dashKinds.TryGetValue(value,out int kind) ? kind : 0;
    internal static bool FargoReady => firstStrike>0 && monkDamage!=null && monk!=null && shinobi!=null &&
        spooky!=null && crystal!=null && jungle!=null && shadowTimer?.FieldType==typeof(int);
    internal static (int frames,int damage,int delay) FargoBonus(Player p,int selected)
    {
        // IsDashingTimer measures motion, not immunity. Only Shinobi and
        // the Monk-powered Shadow Force actually grant invulnerability.
        if (selected==4 && monk?.Invoke(p)==true) return (shinobi?.Invoke(p)==true?20:0,monkDamage?.Invoke(p)??0,100);
        if (selected!=1 || monk?.Invoke(p)!=true || shadowTimer?.FieldType!=typeof(int) ||
            !p.TryGetModPlayer(soul,out ModPlayer mp) || shadowTimer.GetValue(mp) is not 0) return default;
        shadowTimer.SetValue(mp,250);
        float Factor(DamageClass type) {
            var mod=p.GetTotalDamage(type);
            return mod.Additive*mod.Multiplicative;
        }
        int power=spooky?.Invoke(p)==true?(int)(1400*(Factor(DamageClass.Melee)+Factor(DamageClass.Summon))):0;
        return (30,power,250);
    }
    internal static void CrystalJump(Player p)
    {
        if (p.controlJump && p.releaseJump && firstStrike>0 && crystal?.Invoke(p)==true)
            p.AddBuff(firstStrike,60,true);
    }
    internal static bool ScarfReady => cooling!=null && cooldown!=null && dodge!=null;
    internal static bool OrbitsReady => diamond!=null && spirit!=null && deepType>0 && spiritType>0;
    internal static bool DebuffsReady => flame>0 && inferno>0 && riptide>0 && crunch>0;
    private static ModPlayer Cal(Player p) => role!=null && p.TryGetModPlayer(role,out ModPlayer mp) ? mp : null;

    internal static int ExtraRecovery(Player p,bool amber)
    {
        int value=p.miscCounter%4==3 && jungle?.Invoke(p)==true ? 1 : 0;
        if (p.miscCounter%3==2) {
            if (amber) value++;
            // Includes the active Reaver toggle from Fargo's DLC.
            if (Cal(p) is ModPlayer mp && reaver?.GetValue(mp) is true) value++;
        }
        return value;
    }
    internal static int ShellCount(Player p,RushLoadout load)
    {
        if ((!load.Shell && !load.Tortoise) || Cal(p) is not ModPlayer mp) return 0;
        return (load.Shell && shell?.GetValue(mp) is 0?1:0)+(load.Tortoise && turtle?.GetValue(mp) is 0?1:0);
    }
    internal static int Dodge(Player p,bool evasion)
    {
        if (!ScarfReady || cooling(p,"ScarfCooldown")) return 0;
        cooldown.Invoke(null,new object[]{p,"ScarfCooldown",1800,true,new object[]{evasion?"evasionscarf":"counterscarf"}});
        return dodge(p);
    }

    internal static void Discharge(Player p,RushLoadout load)
    {
        if (load.Sand && veilType>0 && cooling?.Invoke(p,"SandCloak")==false && p.ownedProjectileCounts[veilType]==0)
            Projectile.NewProjectile(p.GetSource_FromThis(),p.Center,Vector2.Zero,veilType,10,2.5f,p.whoAmI);
        if ((!load.Diamond && !load.Spirit) || Cal(p) is not ModPlayer mp) return;
        bool deep=load.Diamond && deepType>0 && diamond?.GetValue(mp) is int timer && timer>0;
        bool sea=load.Spirit && spiritType>0 && spirit!=null;
        if (!deep && !sea) return;
        bool sentDeep=false,sentSea=false;
        foreach (var shot in Main.ActiveProjectiles) {
            if (shot.owner!=p.whoAmI || shot.ai[2]!=0) continue;
            if (deep && shot.type==deepType) sentDeep=true;
            else if (sea && shot.type==spiritType) sentSea=true;
            else continue;
            shot.ai[2]=5; shot.netUpdate=true;
        }
        if (sentDeep) diamond.SetValue(mp,-75);
        if (sentSea) spirit.SetValue(mp,-225);
    }

    internal static int BestDamage(Player p,int raw) => raw==0 ? 0 :
        (int)(best?.Invoke(p) ?? p.GetTotalDamage(DamageClass.Generic)).ApplyTo(raw);
    internal static void Debuffs(NPC npc,RushLoadout load)
    {
        void Apply(int type,int ticks) { if (type>0) npc.AddBuff(type,ticks); }
        if (load.Bash==1000) Apply(inferno,300);
        if (load.Bash==500) Apply(flame,300);
        if (load.Bash==50) Apply(324,180);
        if (load.Amber) { Apply(103,300); Apply(riptide,180); }
        if (load.Pauldron) { Apply(323,240); Apply(crunch,300); }
    }
}
