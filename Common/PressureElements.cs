using System;
using System.Reflection;
using Terraria;
using Terraria.ModLoader;
using ProjectZenith.Buffs;

namespace ProjectZenith.Common;

// Register only our buff slot. Calamity computes the active multipliers for
// this NPC before it visits the slot, regardless of GlobalNPC load order.
public sealed class PressureElements : ModSystem
{
    private delegate void Regen(NPC npc, int type, ref int index, ref int damage);
    private static Regen regular, unbound;
    private static Array dataset;
    private static object entry;
    private static int slot;
    internal static bool Registered => entry!=null;

    public override void PostSetupContent()
    {
        if (!ModLoader.TryGetMod("CalamityMod",out var cal) ||
            !cal.TryFind<ModItem>("ElementalGauntlet",out _)) return;

        // Bind the optional public API once. No assembly dependency, reflection
        // in combat, or changes to Elemental Mix or another mod's debuff.
        try {
            var sets=cal.Code.GetType("CalamityMod.Systems.Collections.CalamityBuffSets");
            var table=sets?.GetField("DebuffDataset")?.GetValue(null) as Array;
            int id=ModContent.BuffType<ZenithPressure>();
            if (table==null || id>=table.Length || table.GetValue(id)!=null)
                throw new InvalidOperationException("No free Calamity debuff entry for Zenith Pressure.");
            var data=table.GetType().GetElementType();
            FieldInfo Field(string name) => data.GetField(name,BindingFlags.Instance|BindingFlags.Public)
                ?? throw new MissingFieldException(data.FullName,name);
            var callback=Field("NPCLifeRegenMethod");
            var native=data.GetMethod("BaseUpdateNPCLifeRegen",BindingFlags.Instance|BindingFlags.Public)
                ?? throw new MissingMethodException(data.FullName,"BaseUpdateNPCLifeRegen");
            object Profile(int dps, out Regen calculate)
            {
                var value=Activator.CreateInstance(data);
                Field("EnemyLostRegen").SetValue(value,2f*dps);
                Field("DrawAboveNPC").SetValue(value,false); // Keep the single PZ seal.
                Field("MultiplierDamageTickSize").SetValue(value,.1f);
                foreach (string element in new[]{"Heat","Cold","Sickness","Water","Electric"})
                    Field(element+"DebuffScaling").SetValue(value,.2f);
                calculate=native.CreateDelegate<Regen>(value);
                return value;
            }
            // The dataset holds one stable ID. Never edit the shared damage
            // value when another NPC upgrades, expires, or joins the session.
            var profile=Profile(PressureState.ElementalMixDps,out var normal);
            Profile(PressureState.ElementalUnboundDps,out var strong);
            callback.SetValue(profile,Delegate.CreateDelegate(callback.FieldType,
                typeof(PressureElements).GetMethod(nameof(Apply),BindingFlags.NonPublic|BindingFlags.Static)));
            table.SetValue(profile,id);
            regular=normal;
            unbound=strong;
            dataset=table;
            slot=id;
            entry=profile;
        } catch (Exception error) {
            Mod.Logger.Warn("Calamity elemental scaling unavailable. Using flat Zenith Pressure damage. "+error.Message);
        }
    }

    private static void Apply(NPC npc,int type,ref int index,ref int damage)
    {
        var mark=npc.GetGlobalNPC<PressureState>();
        if (mark.Rank!=11 || !mark.CanDrain(npc)) return;
        int before=Math.Min(0,npc.lifeRegen);
        (mark.Unbound ? unbound : regular)(npc,type,ref index,ref damage);
        mark.ElementalLoss=before-npc.lifeRegen;
    }

    public override void Unload()
    {
        if (dataset!=null && ReferenceEquals(dataset.GetValue(slot),entry))
            dataset.SetValue(null,slot);
        entry=dataset=null;
        regular=unbound=null;
    }
}
