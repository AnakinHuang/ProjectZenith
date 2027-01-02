using System;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.GameContent.UI.BigProgressBar;
using Terraria.ID;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

// One shared tML bar. Keep the default drawing path for GlobalBossBar
// decorators (including BetterBossBarPlus) and the user's chosen style.
public sealed class RemnantLifeBar : ModBossBar {
    private int head=-1;
    public override bool? ModifyInfo(ref BigProgressBarInfo info,ref float life,ref float lifeMax,
        ref float shield,ref float shieldMax){
        head=-1;
        int i=info.npcIndexToAimAt;
        if((uint)i>=Main.maxNPCs)return false;
        NPC n=Main.npc[i];
        if(!n.active||n.life<=0||n.lifeMax<=0)return false;
        if(n.type==NPCID.HallowBoss&&n.TryGetGlobalNPC<EmpressDay>(out var pair)&&pair.Bar(n,out int hp,out int max)){
            life=hp;lifeMax=max;
        }else if(n.ModNPC is TrialAvatar or ZenithGod){
            life=n.life;lifeMax=n.lifeMax;
        }else return false;
        head=n.GetBossHeadTextureIndex();
        // Parry stacks aren't secondary hit points. Never hide the HP
        // total behind a fake shield or drop tracking during the final rite.
        shield=shieldMax=0;
        return true;
    }
    public override Asset<Texture2D> GetIconTexture(ref Rectangle? iconFrame){
        iconFrame=null;
        return head>=0&&head<TextureAssets.NpcHeadBoss.Length?TextureAssets.NpcHeadBoss[head]:null;
    }
}

internal readonly record struct ArmourSource(int Page,int Type,int BaseDefense,int DRType,float BaseReduction) {
    // The comparison is against the unmodified A14 budget, never the result of a previous fight.
    internal int Defense(int original)=>BaseDefense>original?(3*BaseDefense+1)/2:original;
    internal float Reduction(float original)=>BaseReduction>original+1e-6f?Math.Min(.99f,BaseReduction*1.5f):original;
}

// Read the installed chapter once. Armour and DR have independent leaders.
public sealed class TrialArmour : ModSystem {
    private static readonly int[] Skin=[0,8,14,19,26,32,39,48];
    internal static int PriorDefense(int stage,int diff,int mode,int rank)=>Skin[stage]+(mode==0?2*diff:3*diff+2*(mode-1)+9*rank);
    internal static float PriorReduction(int stage,int diff,int mode,int rank)=>stage!=7||mode==0?0:
        (mode==3&&diff==3?18+8*rank:12+5*rank)*.01f;
    internal static int Defense(int stage,int diff,int mode,int rank){
        int prior=PriorDefense(stage,diff,mode,rank);
        var source=For(stage,mode,rank);
        // Preserve the highest same-stage floor when switching up a difficulty.
        return Math.Max(prior,source.Defense(Skin[stage]));
    }
    internal static float ResolveDR(int stage,int diff,int mode,int rank)=>stage==7&&mode>0?TrialScale.Budget(diff,mode,rank,1).dr:For(stage,mode,rank).Reduction(PriorReduction(stage,diff,mode,rank));
    private static readonly ArmourSource[,,] rows=new ArmourSource[2,2,12];
    private static PropertyInfo reduction;
    private static FieldInfo allowBar;
    private static Type globalType;
    public override void AddRecipes(){
        // NPC samples are still being constructed in PostSetupContent.
        Array.Clear(rows);
        if(!ModLoader.TryGetMod("CalamityMod",out var cal))return;
        globalType=cal.Code.GetType("CalamityMod.NPCs.CalamityGlobalNPC");
        reduction=globalType?.GetProperty("DR",BindingFlags.Instance|BindingFlags.Public);
        allowBar=globalType?.GetField("CanHaveBossHealthBar",BindingFlags.Instance|BindingFlags.Public);
        if(reduction?.PropertyType!=typeof(float)||allowBar?.FieldType!=typeof(bool))
            Mod.Logger.Warn("Calamity optional DR / boss bar metadata changed. Falling back to available fields.");
    }
    public override void Unload(){
        Array.Clear(rows);reduction=null;allowBar=null;globalType=null;
    }
    private static GlobalNPC CalData(NPC n){
        if(globalType!=null)foreach(var g in n.Globals)if(g.GetType()==globalType)return g;
        return null;
    }
    internal static bool SetDayDR(NPC n,float value){
        if(reduction?.PropertyType!=typeof(float)||!reduction.CanWrite||CalData(n) is not {} data)return false;
        reduction.SetValue(data,value);
        return true;
    }
    internal static void EnableBar(NPC n){
        // Calamity's own style chooses the bar slot. Never insert a UI element,
        // touch the user's settings or modify another mod's lists.
        if(allowBar?.FieldType==typeof(bool)&&!allowBar.IsInitOnly&&CalData(n) is {} data)
            allowBar.SetValue(data,true);
    }
    internal static float BaseDR(NPC n){
        if(reduction?.PropertyType==typeof(float)&&CalData(n) is {} data&&reduction.GetValue(data) is float dr&&float.IsFinite(dr))
            return Math.Max(0,dr);
        return 0;
    }
    internal static ArmourSource For(int stage,int mode,int bracket){
        bool cal=mode>0;
        int page=stage==7&&cal&&Forge.Extended?7+TrialScale.Column(bracket):stage;
        ref var row=ref rows[cal?1:0,WorldGen.crimson?1:0,page];
        if(row.Type>0)return row;
        ArmourSource best=new(page,0,0,0,0);
        foreach(var entry in Chapters.All){
            if(entry.Page!=page||!entry.Required)continue;
            foreach(int id in entry.Types){
                if(id<=0||(!cal&&id>=NPCID.Count)||!ContentSamples.NpcsByNetId.TryGetValue(id,out var n)
                    ||n.ModNPC is TrialAvatar)continue;
                int defense=n.defDefense;
                float dr=cal?BaseDR(n):0;
                // Spawn immunity such as sealed Storm Weaver / closed Thanatos
                // is a mechanic, not permanent armour. Do not inherit it.
                if(!TrialScale.Regular(id,n)||dr>=.80f)continue;
                if(defense>best.BaseDefense)best=best with { Type=id, BaseDefense=defense };
                if(dr>best.BaseReduction)best=best with { DRType=id, BaseReduction=dr };
            }
        }
        if(best.Type>0)return row=best;
        // SetDefaults is also called while tML constructs content samples.
        // Never cache a bootstrap result or a missing optional chapter.
        return best;
    }
}
public partial class TrialAvatar {
    internal float BaseReduction {get;private set;}
    public override bool? DrawHealthBar(byte hbPosition,ref float scale,ref Vector2 position)=>false;
    private void BindArmour(float dr){
        BaseReduction=dr;
        TrialArmour.EnableBar(NPC);
        TrialFracture.Contact(NPC,Stage);
    }
}

