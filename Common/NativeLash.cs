using System;
using System.Reflection;
using Microsoft.Xna.Framework;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using ProjectZenith.Projectiles;

namespace ProjectZenith.Common;

// Invoke the installed game's whip animator and renderer directly. Only the
// apparition's projectiles substitute the hand, virtual item and use clock.
// No inventory swaps, writes to the player or replacements of vanilla assets.
public sealed class NativeLash : ModSystem
{
    public const float Opacity=.90f;
    private static Action<Main,Projectile> draw;
    [ThreadStatic] private static Projectile drawing;
    [ThreadStatic] private static float drawOpacity;
    internal static bool Own(Projectile p) => StarCycle.ItemForShot(p.type)!=0 &&
        p.TryGetGlobalProjectile<StarWhip>(out var state) && state.Issued;
    public override void Load(){
        On_Projectile.GetWhipSettings+=Clock;
        IL_Projectile.FillWhipControlPoints+=MountToFist;
        draw=typeof(Main).GetMethod("DrawWhip",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic)
            .CreateDelegate<Action<Main,Projectile>>();
        IL_Main.DrawWhip+=DimLine;
        IL_Main.DrawWhip_WhipScythe+=DimMetal;
        IL_Main.DrawWhip_WhipMace+=DimMetal;
        IL_Main.DrawWhip_RainbowWhip+=DimRainbow;
    }
    public override void Unload(){
        On_Projectile.GetWhipSettings-=Clock;
        IL_Projectile.FillWhipControlPoints-=MountToFist;
        IL_Main.DrawWhip-=DimLine;
        IL_Main.DrawWhip_WhipScythe-=DimMetal;
        IL_Main.DrawWhip_WhipMace-=DimMetal;
        IL_Main.DrawWhip_RainbowWhip-=DimRainbow;
        draw=null;
        drawing=null;
        drawOpacity=0;
    }
    internal static void Draw(Projectile p){
        var owner=Main.player[p.owner];
        if(owner.dead || !owner.active || owner.invis || Main.gameMenu || owner.GetModPlayer<ZenithPlayer>().Blink!=0)return;
        float alpha=OpacityLink.Shot(p);
        if(alpha<=0)return;
        // One resolution per draw, including all native tip and line segments.
        var previous=drawing;
        float prior=drawOpacity;
        drawing=p;
        drawOpacity=Opacity*alpha;
        try { draw(Main.instance,p); }
        finally { drawing=previous; drawOpacity=prior; }
    }
    private static void Clock(On_Projectile.orig_GetWhipSettings orig,Projectile p,out float duration,out int segments,out float range){
        orig(p,out duration,out segments,out range);
        if(Own(p))duration=p.ai[1]*p.MaxUpdates;
    }
    private static void MountToFist(ILContext il) {
        var c=new ILCursor(il);
        c.GotoNext(MoveType.After,i=>i.MatchCallOrCallvirt<Player>("get_HeldItem"));
        c.Emit(OpCodes.Ldarg_0);
        c.EmitDelegate<Func<Item,Projectile,Item>>((held,p)=>Own(p)?ContentSamples.ItemsByType[StarCycle.ItemForShot(p.type)]:held);
        c.GotoNext(MoveType.After,i=>i.MatchLdfld<Player>(nameof(Player.whipRangeMultiplier)));
        c.Emit(OpCodes.Ldarg_0);
        c.EmitDelegate<Func<float,Projectile,float>>((value,p)=>{
            if(!Own(p))return value;
            float baseLength=2f*ContentSamples.ItemsByType[StarCycle.ItemForShot(p.type)].useAnimation*
                p.velocity.Length()*p.WhipSettings.RangeMultiplier;
            return baseLength>0?p.ai[2]/baseLength:value;
        });
        c.GotoNext(MoveType.After,i=>i.MatchCall(typeof(Main),nameof(Main.GetPlayerArmPosition)));
        c.Emit(OpCodes.Ldarg_0);
        c.EmitDelegate<Func<Vector2,Projectile,Vector2>>((at,p)=>Own(p)?p.GetGlobalProjectile<StarWhip>().Fist:at);
    }
    // Multiplying the final color preserves vanilla lighting, the rainbow
    // tip's additive highlights, and resource-pack substitutions.
    public static Color Shade(Color tint, Projectile p)=>
        ReferenceEquals(p,drawing) && p!=null ? tint*drawOpacity : Own(p)?tint*Opacity:tint;
    private static void Dim(ILContext il,bool line,bool rainbow){
        var c=new ILCursor(il);
        while(c.TryGotoNext(MoveType.After,i=>rainbow ?
              i.MatchCall<Color>("Lerp")||i.MatchCall<Color>("op_Multiply"):
              i.MatchCall(typeof(Lighting),"GetColor"))){
            c.Emit(line?OpCodes.Ldarg_1:OpCodes.Ldarg_0);
            c.EmitDelegate<Func<Color,Projectile,Color>>(Shade);
        }
    }
    private static void DimLine(ILContext il)=>Dim(il,true,false);
    private static void DimMetal(ILContext il)=>Dim(il,false,false);
    private static void DimRainbow(ILContext il)=>Dim(il,false,true);
}
