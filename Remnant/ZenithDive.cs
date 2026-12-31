using System;
using System.Reflection;
using System.Collections.Generic;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

// Calamity recomputes the values in ResetEffects and consumes them in
// PostUpdateMiscEffects. Keep its own oxygen, pressure and damage model.
public sealed class ZenithDive : ModSystem
{
    private static ModPlayer template;
    private static PropertyInfo inAbyss;
    private static FieldInfo oxygen, darkness, glow;
    private static readonly float[] Brightness = [0, .16f, .32f, .54f, .80f];
    private static readonly float[] Clarity = [0, .10f, .20f, .35f, .50f];
    internal static bool Available => template != null;
    internal static int Tier(int rank) => rank is >=4 and <=11 ? Math.Min(rank-3,4) : 0;
    internal static Vector3 Light(int tier) => new Vector3(.61f,.91f,1f)*Brightness[tier];
    internal static bool BreathReady {get;private set;}
    public override void Load(){
        IL_Player.CheckDrowning+=Breathe;
        if(!BreathReady)Mod.Logger.Warn("Vanilla drowning check changed. Using normal Gills only outside inverted worlds.");
    }
    // Read the local drown decision AFTER the native Gills inversion, before
    // the merfolk/oxygen checks. Never change a seed, a breath meter, the
    // player's potions or the independent Calamity Abyss calculation.
    private static void Breathe(ILContext il){
        var c=new ILCursor(il);
        int flag=-1;
        if(!c.TryGotoNext(MoveType.After,
            i=>i.Operand is Mono.Cecil.MethodReference m&&m.Name=="DrownCollision",
            i=>i.MatchStloc(out flag))||
           !c.TryGotoNext(MoveType.After,i=>i.MatchLdfld<Player>(nameof(Player.gills)))||
           !c.TryGotoNext(MoveType.Before,i=>i.MatchLdarg(0),i=>i.MatchLdfld<Player>(nameof(Player.shimmering))))return;
        c.MoveAfterLabels();
        var value=il.Body.Variables[flag];
        c.Emit(OpCodes.Ldloc,value);
        c.Emit(OpCodes.Ldarg_0);
        c.EmitDelegate<Func<bool,Player,bool>>((drown,p)=>drown&&
            !(p.active&&!p.dead&&p.TryGetModPlayer<DiveMovement>(out var suit)&&suit.Breathing));
        c.Emit(OpCodes.Stloc,value);
        BreathReady=true;
    }
    internal static string BreathKey=>Main.getGoodWorld?(BreathReady?"SeedBreath":"BreathUnavailable"):"Breath";
    public override void PostSetupContent(){
        if(!Main.dedServ)InstallLights();
        if(!ModLoader.TryGetMod("CalamityMod",out var mod))return;
        if(!mod.TryFind<ModPlayer>("CalamityPlayer",out var role)){
            Mod.Logger.Warn("CalamityPlayer missing. Using normal diving effects.");return;
        }
        var type=role.GetType();
        FieldInfo Field(string name,Type expected){
            var field=type.GetField(name,BindingFlags.Public|BindingFlags.Instance);
            return field?.FieldType==expected && !field.IsInitOnly ? field : null;
        }
        inAbyss=type.GetProperty("ZoneAbyss",BindingFlags.Public|BindingFlags.Instance);
        oxygen=Field("externalBreathTickBoost",typeof(float));
        darkness=Field("abyssDarkness",typeof(float));
        glow=Field("abyssPlayerGlowMultiplier",typeof(float));
        if(inAbyss?.PropertyType!=typeof(bool)||!inAbyss.CanRead||oxygen==null||
           darkness==null||glow==null){
            Mod.Logger.Warn("Calamity Abyss fields differ on this version. Using normal diving effects.");return;
        }
        template=role;
        var effects=type.GetMethod("AbyssEffects",BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance, null,Type.EmptyTypes,null);
        var range=type.GetMethod("GetAbyssAggro",new[]{typeof(float)});
        if(effects!=null&&effects.ReturnType==typeof(void))MonoModHooks.Modify(effects,Pressure);
        if(range!=null&&!range.IsStatic&&range.ReturnType==typeof(float))MonoModHooks.Modify(range,Detection);
        if(!pressureReady||!aggroReady)Mod.Logger.Warn("Unsupported Calamity pressure or aggro calculation. Only compatible dive effects are enabled.");
    }
    public override void Unload(){
        IL_Player.CheckDrowning-=Breathe;BreathReady=false;
        template=null;inAbyss=null;oxygen=darkness=glow=null;wearers.Clear();pressureReady=aggroReady=false;
    }
    internal static void Equip(Player player,int rank){
        var wearer=player.GetModPlayer<DiveMovement>();
        wearer.AbyssTier=0;wearer.Breathing=false;
        int t=Tier(rank);
        if(t==0||player.dead||!player.active)return;
        // Keep the compatibility flag for other mods only where it is safe.
        wearer.Breathing=true;
        if(!Main.getGoodWorld)player.gills=true;
        if(!Main.dedServ&&!Main.gameMenu){
            try{ourLight=true;Lighting.AddLight(player.Center,Light(t));}
            finally{ourLight=false;}
        }
        if(!Available||!player.TryGetModPlayer(template,out ModPlayer cal)||inAbyss.GetValue(cal) is not true)return;
        // Add our light and breath contribution only; the native rate cap still applies.
        oxygen.SetValue(cal,(float)oxygen.GetValue(cal)+2*t);
        darkness.SetValue(cal,(float)darkness.GetValue(cal)-Clarity[t]);
        glow.SetValue(cal,(float)glow.GetValue(cal)+Brightness[t]);
        wearer.AbyssTier=t;
    }
    // Modify the *remaining* penalties, never Calamity's equipment flags.
    // Write once to the same local read by both the HUD and damage application.
    private static bool pressureReady,aggroReady;
    private static int Active(ModPlayer role)=>role.Player.TryGetModPlayer<DiveMovement>(out var dive)?dive.AbyssTier:0;
    private static int ReduceDefense(int value,ModPlayer role)=>value>0?value*(6-Active(role))/6:value;
    private static int ReduceDrowning(int value,ModPlayer role)=>Math.Max(0,value-Active(role));
    private static void Pressure(ILContext ctx){
        var defense=new ILCursor(ctx);var hurt=new ILCursor(ctx);
        int loss=-1,stat=-1,damage=-1;
        if(!defense.TryGotoNext(MoveType.Before,
              i=>i.MatchLdloc(out loss),
              i=>i.Operand is Mono.Cecil.MethodReference m&&m.Name=="op_Subtraction",
              i=>i.MatchStfld<Player>(nameof(Player.statDefense)),
              i=>i.MatchLdarg(0),
              i=>i.MatchLdloc(out stat),
              i=>i.Operand is Mono.Cecil.FieldReference f&&f.Name=="abyssDefenseLossStat")||loss!=stat||
           !hurt.TryGotoNext(MoveType.Before,i=>i.MatchLdloc(out damage),
              i=>i.Operand is Mono.Cecil.FieldReference f&&f.Name=="abyssLifeLostAtZeroBreathStat"))return;
        static void Apply(ILCursor c,int slot,Func<int,ModPlayer,int> change){
            c.Emit(OpCodes.Ldloc,c.Context.Body.Variables[slot]);
            c.Emit(OpCodes.Ldarg_0);
            c.EmitDelegate(change);
            c.Emit(OpCodes.Stloc,c.Context.Body.Variables[slot]);
        }
        Apply(hurt,damage,ReduceDrowning);
        Apply(defense,loss,ReduceDefense);
        pressureReady=true;
    }
    private static void Detection(ILContext ctx){
        var c=new ILCursor(ctx);
        while(c.TryGotoNext(MoveType.Before,i=>i.MatchRet())){
            c.Emit(OpCodes.Ldarg_0);
            c.EmitDelegate<Func<float,ModPlayer,float>>((range,role)=>range*(1f-Active(role)*.125f));
            c.Index++;aggroReady=true;
        }
    }

    // The engine takes a per-channel maximum for co-located light sources.
    // Add this suit's RGB once to each external emitter on its tile, so the
    // result is max(other emitters) + suit, independent of equipment order.
    private static readonly Dictionary<Point,int> wearers=new();
    [ThreadStatic] private static bool ourLight;
    private static void CollectLights(){
        wearers.Clear();
        if(Main.gameMenu||Main.dedServ)return;
        foreach(var p in Main.ActivePlayers){
            if(p.dead)continue;
            for(int rank=4;rank<=11;rank++){
                var kit=JourneyForge.Gear[rank];
                if(kit==null||kit[0]==0||p.armor[0].type!=kit[0]||p.armor[1].type!=kit[1]||p.armor[2].type!=kit[2])continue;
                Point pos=p.Center.ToTileCoordinates();
                wearers.TryGetValue(pos,out int old);wearers[pos]=Math.Max(old,Tier(rank));
                break;
            }
        }
    }
    public override void PreUpdatePlayers()=>CollectLights();
    public override void PostUpdatePlayers()=>CollectLights();
    public override void OnWorldUnload()=>wearers.Clear();
    internal static Vector3 Combined(Vector3 color,int x,int y)=>
        !ourLight&&wearers.Count>0&&wearers.TryGetValue(new Point(x,y),out int t)?color+Light(t):color;
    private void InstallLights(){
        foreach(var types in new[]{new[]{typeof(int),typeof(int),typeof(float),typeof(float),typeof(float)},
                   new[]{typeof(int),typeof(int),typeof(int),typeof(float)}}){
            var method=typeof(Lighting).GetMethod("AddLight",types);
            if(method==null)continue;
            MonoModHooks.Modify(method,il=>{
                var c=new ILCursor(il);
                if(!c.TryGotoNext(MoveType.Before,i=>i.OpCode==OpCodes.Callvirt&&i.Operand is Mono.Cecil.MethodReference m
                    &&m.Name=="AddLight"&&m.Parameters.Count==3&&m.Parameters[2].ParameterType.FullName==typeof(Vector3).FullName)){
                    Mod.Logger.Warn("Unrecognized lighting method, leaving native channel blending enabled.");return;
                }
                c.Emit(OpCodes.Ldarg_0);c.Emit(OpCodes.Ldarg_1);
                c.EmitDelegate<Func<Vector3,int,int,Vector3>>(Combined);
            });
        }
    }
    internal static bool Descending(Player p,int tier)=>tier>0 && p.wet && p.controlDown && !p.controlJump &&
        p.active && !p.dead && !p.CCed && !p.mount.Active && !p.pulley && p.grapCount==0 &&
        !p.tongued && !p.shimmering && p.velocity.Y*p.gravDir>=0;
    internal static float DiveLimit(int tier)=>5f+1.5f*tier;
    internal static void Sink(Player p,int tier,float existingLimit=0){
        if(!Descending(p,tier))return;
        float downward=p.velocity.Y*p.gravDir;
        float limit=Math.Max(DiveLimit(tier),existingLimit);
        if(downward<0||downward>=limit)return;
        p.velocity.Y=p.gravDir*Math.Min(limit,downward+.14f+.065f*tier);
    }
    private static readonly string[] summaries=new string[64];
    internal static string Describe(int rank){
        int level=Tier(rank);
        if(level==0)return "";
        int key=(level-1)+(JourneyText.CN?4:0)+(Main.getGoodWorld?8:0)+(Available?16:0)+(rank<11?32:0);
        return summaries[key]??=Format(rank);
    }
    private static string Format(int rank){
        int t=Tier(rank);
        if(t==0)return "";
        bool zh=JourneyText.CN;
        string intensity=zh?t switch{1=>"微量",2=>"少量",3=>"适量",_=>"大量"}:
            t switch{1=>"Faint",2=>"Low",3=>"Moderate",_=>"Strong"};
        string breath=rank<11?(zh?"，":". ")+GearText.Text(BreathKey):"";
        string result=zh?$"\n提供{intensity}照明，按住下键加快下潜{breath}":$"\n{intensity} light{breath}. Hold Down to dive faster.";
        if(!Available)return result;
        string strength=zh?t switch{1=>"微幅",2=>"小幅",3=>"适度",_=>"大幅"}:
            t switch{1=>"Slightly",2=>"Mildly",3=>"Moderately",_=>"Greatly"};
        return result+(zh?$"\n{strength}减缓深渊耗氧，降低深渊黑暗强度\n降低深渊溺水伤害和防御削减，深渊生物更难察觉你\n深渊效果和照明可与其他装备叠加":
            $"\n{strength} reduces oxygen use and darkness in the Abyss.\nReduces Abyss drowning damage, defense loss and detection range.\nLight and Abyss effects stack with other equipment.");
    }
}
public sealed class DiveMovement : ModPlayer
{
    internal int AbyssTier;
    internal bool Breathing;
    public override void ResetEffects(){AbyssTier=0;Breathing=false;}
    public override void PostUpdateRunSpeeds(){
        var state=Player.GetModPlayer<ZenithPlayer>();
        int tier=state.Full?ZenithDive.Tier(state.Rank):0;
        if(ZenithDive.Descending(Player,tier))
            Player.maxFallSpeed=Math.Max(Player.maxFallSpeed+1.5f*tier,ZenithDive.DiveLimit(tier));
    }
    public override void PreUpdateMovement(){
        var state=Player.GetModPlayer<ZenithPlayer>();
        if(state.Full&&!DuelMember.Watching(Player))ZenithDive.Sink(Player,ZenithDive.Tier(state.Rank),Player.maxFallSpeed);
    }
}
