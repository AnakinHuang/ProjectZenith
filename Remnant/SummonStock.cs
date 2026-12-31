using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

// Shop policy is separate from the required spirit list. In particular, a
// dual-evil world offers both rematches without adding a second story gate.
internal static class SummonStock {
    internal static bool Both=>Main.drunkWorld||Main.zenithWorld;
    internal static bool Everything=>Main.zenithWorld||(Main.remixWorld&&Main.getGoodWorld);
    internal static bool WorldAllows(string home)=>home==""||Both||(home=="red")==WorldGen.crimson;
    internal static bool Show(Chapters.Entry e){
        if(!e.Exists||e.Call<=0||!WorldAllows(e.Home))return false;
        if(e.Id==45&&!Main.zenithWorld)return false; // Calamity's NO
        // Native victory flags also recover old worlds that predate the ledger.
        // Neither the date nor the current event is a requirement for a rematch.
        return (SoulWorld.Killed&e.Bit)!=0||e.Types[0] switch {
            NPCID.Pumpking=>NPC.downedHalloweenKing,
            NPCID.IceQueen=>NPC.downedChristmasIceQueen,
            _=>false
        };
    }
    internal static bool Mech=>Everything&&SoulWorld.MechVictory;
    internal static int Stamp=>(WorldGen.crimson?1:0)|(Both?2:0)|(Main.zenithWorld?4:0)|
        (Mech?8:0)|(NPC.downedHalloweenKing?16:0)|(NPC.downedChristmasIceQueen?32:0);
    internal const int MechKey=RemnantTrade.SummonOffset+55;
    internal static int MechPrice=>2*(RemnantTrade.Price(9)+RemnantTrade.Price(10)+RemnantTrade.Price(11));
}

// The vanilla summon creates a linked Prime, both eyes and a Destroyer head.
// A new quartet invalidates unfinished credit. Individual mech kills never
// unlock the combined summon and the transient mask never enters a save.
public sealed class MechanicalQuartet:GlobalNPC {
    private static int serial,mask,prime=-1;
    private int encounter;
    internal static void Reset(){prime=-1;mask=0;serial=0;}
    internal static int Part(int type)=>type switch{
        NPCID.SkeletronPrime=>1,NPCID.Retinazer=>2,NPCID.Spazmatism=>4,NPCID.TheDestroyer=>8,_=>0
    };
    public override bool InstancePerEntity=>true;
    public override bool AppliesToEntity(NPC npc,bool lateInstantiation)=>Part(npc.type)!=0;
    public override void OnSpawn(NPC npc,Terraria.DataStructures.IEntitySource source){
        if(!SoulWorld.Host||!SummonStock.Everything||SoulWorld.MechVictory)return;
        if(npc.type==NPCID.SkeletronPrime){
            mask=0;prime=-1;serial++;
            if(NPC.mechQueen!=-2)return;
            prime=npc.whoAmI;
        }else if(prime<0||NPC.mechQueen!=prime||!Main.npc[prime].active||
            Main.npc[prime].type!=NPCID.SkeletronPrime||Main.GameUpdateCount!=spawnTick)return;
        if(npc.type==NPCID.SkeletronPrime)spawnTick=Main.GameUpdateCount;
        encounter=serial;
    }
    private static ulong spawnTick;
    public override void OnKill(NPC npc){
        if(!SoulWorld.Host||!SummonStock.Everything||SoulWorld.MechVictory||encounter==0||encounter!=serial)return;
        mask|=Part(npc.type);
        if(mask!=15)return;
        SoulWorld.MechVictory=true;
        SoulWire.Broadcast();
    }
}

// Restrict only the corresponding entries in Mutant's own shops. Other
// vendors, availability conditions and normal uses of carried items stay intact.
public sealed class MutantWorldOffers:GlobalNPC {
    public override void ModifyShop(NPCShop shop){
        if(!ModContent.TryFind<ModNPC>("Fargowiltas/Mutant",out var seller)||shop.NpcType!=seller.Type)return;
        int purple=Chapters.CalItem("Teratoma"),red=Chapters.CalItem("BloodyWormFood"),lord=Chapters.CalItem("NO");
        foreach(var entry in shop.Entries){
            int type=entry.Item.type;
            if(type<=0)continue;
            if(type==ItemID.WormFood||type==purple)
                entry.AddCondition(new Condition("Mods.ProjectZenith.Remnant.CorruptStock",()=>SummonStock.WorldAllows("purple")));
            if(type==ItemID.BloodySpine||type==red)
                entry.AddCondition(new Condition("Mods.ProjectZenith.Remnant.CrimsonStock",()=>SummonStock.WorldAllows("red")));
            if(type==lord)entry.AddCondition(Condition.ZenithWorld);
            if(type==ItemID.MechdusaSummon)
                entry.AddCondition(new Condition("Mods.ProjectZenith.Remnant.MechStock",()=>SummonStock.Mech));
        }
    }
}
