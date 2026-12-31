using System;
using System.Reflection;
using Terraria;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

// Opt in to Calamity's own hit/recovery rules on selected heavy sources only.
// No direct writes to player state, no second DealDefenseDamage call.
public sealed class TrialFracture:ModSystem {
    private static FieldInfo body,shot;
    private static PropertyInfo loss;
    private static ModPlayer template;
    public override void AddRecipes(){
        if(!ModLoader.TryGetMod("CalamityMod",out var pack))return;
        FieldInfo Flag(string type,string name){
            var f=pack.Code.GetType("CalamityMod."+type)?.GetField(name,BindingFlags.Instance|BindingFlags.Public);
            return f?.FieldType==typeof(bool)&&!f.IsInitOnly?f:null;
        }
        body=Flag("NPCs.CalamityGlobalNPC","canBreakPlayerDefense");
        shot=Flag("Projectiles.CalamityGlobalProjectile","DealsDefenseDamage");
        if(pack.TryFind("CalamityPlayer",out template))
            loss=template.GetType().GetProperty("CurrentDefenseDamage",BindingFlags.Public|BindingFlags.Instance);
        if(body==null||shot==null||loss?.PropertyType!=typeof(int))
            Mod.Logger.Warn("Optional Calamity defense-damage API changed. Using available components only.");
    }
    public override void Unload(){body=shot=null;template=null;loss=null;}
    internal static void Contact(NPC n,int stage){
        if(body==null||stage<6)return;
        foreach(var g in n.Globals)if(g.GetType()==body.DeclaringType){body.SetValue(g,true);return;}
    }
    internal static bool Heavy(int stage,int style)=>stage>=6&&
        style is TrialShot.DrawCut or TrialShot.Prism or TrialShot.Well;
    internal static void ProjectileHit(Projectile q,int stage,int style){
        if(shot==null||!Heavy(stage,style))return;
        foreach(var g in q.Globals)if(g.GetType()==shot.DeclaringType){shot.SetValue(g,true);return;}
    }
    internal static int Current(Player p)=>template!=null&&loss?.PropertyType==typeof(int)&&
        p.TryGetModPlayer(template,out ModPlayer role)&&loss.GetValue(role) is int value?Math.Max(0,value):0;
}