using System;
using System.Collections.Generic;
using System.Reflection;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using ProjectZenith.Buffs;

namespace ProjectZenith.Common;

// The equipment milestones inform the encounter. They are not equipped on
// a fake player. Protect only named ailments, never minion tags or all buffs.
public sealed class RemnantWard : ModSystem
{
    private static int[][] tiers;
    private static GlobalNPC calamity;
    private static FieldInfo sickness,heat,water;
    private static readonly object Protected=false;
    internal static void Innate(int type)=>NPCID.Sets.SpecificDebuffImmunity[type][ModContent.BuffType<ZenithPressure>()]=true;

    public override void PostSetupContent(){
        var masks=new int[12][];
        var known=new HashSet<int>{TrialPressure.Id};
        ModLoader.TryGetMod("CalamityMod",out var cal);
        // Calamity distinguishes reduced elemental damage from named immunities.
        // Read only public optional targets, never inherit a segmented boss's
        // blanket immunity flags or elemental weaknesses.
        if(cal!=null&&cal.TryFind("CalamityGlobalNPC",out calamity)){
            FieldInfo Element(string name){
                var f=calamity.GetType().GetField("VulnerableTo"+name,BindingFlags.Public|BindingFlags.Instance);
                return f!=null&&!f.IsInitOnly&&f.FieldType==typeof(bool?)?f:null;
            }
            sickness=Element("Sickness");heat=Element("Heat");water=Element("Water");
        }
        void Next(int at,int[] vanilla,params string[] optional){
            known.UnionWith(vanilla);
            if(cal!=null)foreach(string name in optional)
                if(cal.TryFind<ModBuff>(name,out var buff)&&Main.debuff[buff.Type]&&!BuffID.Sets.IsATagBuff[buff.Type])known.Add(buff.Type);
            masks[at]=new List<int>(known).ToArray();
        }
        Next(1,[]);
        Next(2,[BuffID.Poisoned,BuffID.Bleeding,BuffID.Slow],"RiptideDebuff","SagePoison");
        Next(3,[BuffID.OnFire,BuffID.Burning,BuffID.Weak,BuffID.Confused,BuffID.Darkness,BuffID.WindPushed],
            "BurningBlood","BrainRot","HeavyBleeding","SulphuricPoisoning");
        // Complete the vanilla Ankh line and the High Ruler's fourteen flags.
        Next(4,[BuffID.BrokenArmor,BuffID.Silenced,BuffID.Cursed,BuffID.Stoned,BuffID.Frostburn,
            BuffID.Chilled,BuffID.Frozen],"WindChilled","FrozenLungs","ArmorCrunch","WeakPetrification");
        Next(5,[BuffID.OnFire3,BuffID.Frostburn2,BuffID.Venom,BuffID.CursedInferno,BuffID.Webbed],
            "BrimstoneFlames","WeakBrimstoneFlames","Irradiated","CrushDepth","Eutrophication");
        Next(6,[BuffID.ShadowFlame,BuffID.Electrified,BuffID.Oiled,BuffID.Ichor,BuffID.Dazed],
            "Plague","StaticDischarge","AstralInfectionDebuff","GalvanicCorrosion","Laceration");
        Next(7,[BuffID.WitheredArmor,BuffID.WitheredWeapon,BuffID.BetsysCurse,BuffID.Daybreak],
            "Daybroken","MarkedforDeath","Crumbling","Withered","Shred","Shadowflame","SearingLava");
        // Refined Zenith loadouts add the post-Moon protections in order.
        Next(8,[],"HolyFlames","HolyInferno","Nightwither","ProfanedWeakness");
        Next(9,[],"GodSlayerInferno","Voidfrost","ElementalMix","Warped","TemporalSadness");
        Next(10,[],"Dragonfire","MiracleBlight","Vaporfied","AuricRebuke","VermillionFlux");
        Next(11,[],"VulnerabilityHex","TrueVulnerabilityHex","BanishingFire","DemonicFlames","HadopelagicPressure","ManaBurn");
        tiers=masks;
    }
    public override void Unload(){
        tiers=null;calamity=null;sickness=heat=water=null;
    }
    internal static void Grant(NPC npc,int rank){
        if(tiers==null)return;
        foreach(int id in tiers[Math.Clamp(rank,1,11)])npc.buffImmune[id]=true;
        if(rank<9||calamity==null||!npc.TryGetGlobalNPC(calamity,out var profile))return;
        sickness?.SetValue(profile,Protected);             // Exo Mechs
        if(rank>=10)heat?.SetValue(profile,Protected);   // Yharon and Supreme Calamitas
        if(rank>=11)water?.SetValue(profile,Protected);  // Primordial Wyrm
    }
}
