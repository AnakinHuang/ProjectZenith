using System;
using System.Reflection;
using Mono.Cecil;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using Terraria;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

// Better Boss Health Bar 0.9.2.4 reads live contact damage and Calamity's
// own DR in GlobalBossBar.PostDraw. Do not fake either value on the NPC:
// doing so enables idle hits or applies mitigation twice. Change only the
// three label values, keeping the bar's settings, style and targeting.
public sealed class TrialBarInfo:ModSystem {
    internal bool Linked { get; private set; }
    public override void PostSetupContent(){
        if(!Main.dedServ)Connect();
    }
    internal void Connect(){
        if(Linked||!ModLoader.TryGetMod("BetterBossBarPlus",out var plus))return;
        var method=plus.Code.GetType("BetterBossBarPlus.BossBar")?.GetMethod(
            nameof(GlobalBossBar.PostDraw),BindingFlags.Instance|BindingFlags.Public|BindingFlags.DeclaredOnly,
            null,[typeof(Microsoft.Xna.Framework.Graphics.SpriteBatch),typeof(NPC),
                typeof(Terraria.DataStructures.BossBarDrawParams)],null);
        if(method!=null)MonoModHooks.Modify(method,Decorate);
        if(!Linked)Mod.Logger.Warn("Unrecognized BetterBossBarPlus labels. Keeping the original bar.");
    }
    public override void Unload()=>Linked=false;
    internal static string Armour(string live,NPC n){
        if(n.ModNPC is not (TrialAvatar or ZenithGod)||n.defDefense<=0||n.defense==n.defDefense)return live;
        return n.defDefense+"/"+live;
    }
    internal static string Impact(string live,NPC n)=>
        n.ModNPC is ZenithGod g?g.Touch.ToString():n.ModNPC is TrialAvatar a&&a.Touch>0?a.Touch.ToString():live;
    internal static float Reduction(float percent,NPC n){
        if(n.ModNPC is ZenithGod g)return MathF.Round(percent+(100-percent)*g.Reduction,1);
        if(n.ModNPC is not TrialAvatar a||a.BaseReduction<=0)return percent;
        // Calamity and this encounter reduce the remaining damage in series.
        return MathF.Round(percent+(100-percent)*a.BaseReduction,1);
    }

    private void Decorate(ILContext il){
        // Verify the whole shape before adding any delegates. No offsets or
        // locals are tied to the current build of the optional dependency.
        Linked=false;
        Instruction Label(string field){
            var cursor=new ILCursor(il);
            return cursor.TryGotoNext(MoveType.After,i=>i.MatchLdarg(2),
                i=>i.OpCode==OpCodes.Ldflda&&i.Operand is FieldReference f&&
                   f.DeclaringType.FullName==typeof(NPC).FullName&&f.Name==field,
                i=>i.MatchCall<int>(nameof(int.ToString)))?cursor.Prev:null;
        }
        var defence=Label(nameof(NPC.defense));
        var contact=Label(nameof(NPC.damage));
        var dr=new ILCursor(il);
        if(defence==null||contact==null||
            !dr.TryGotoNext(MoveType.After,i=>i.MatchLdstr("GetDamageReduction"))||
            !dr.TryGotoNext(MoveType.After,i=>i.MatchCallvirt<Mod>(nameof(Mod.Call)),
                i=>i.OpCode==OpCodes.Unbox_Any&&i.Operand is TypeReference t&&t.FullName=="System.Single",
                i=>i.MatchLdcR4(100f),i=>i.OpCode==OpCodes.Mul))return;
        dr.Emit(OpCodes.Ldarg_2);
        dr.EmitDelegate<Func<float,NPC,float>>(Reduction);
        void Insert(Instruction at,Func<string,NPC,string> label){
            var c=new ILCursor(il);
            c.Goto(at,MoveType.After);
            c.Emit(OpCodes.Ldarg_2);
            c.EmitDelegate(label);
        }
        Insert(defence,Armour);
        Insert(contact,Impact);
        Linked=true;
    }
}

