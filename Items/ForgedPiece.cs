using System;
using System.Collections.Generic;
using System.IO;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using ProjectZenith.Common;

namespace ProjectZenith.Items;

// A receipt stores only alternative indices, never arbitrary item IDs or
// stack counts. Three bits per ingredient, plus route flags. Mod IDs are
// resolved at load, so receipts survive a changed load order.
public abstract class ForgedPiece : ModItem
{
    const ulong Forged=1UL<<63, Cal=1UL<<62, LegacyPlate=1UL<<61, JourneyLayout=1UL<<60;
    // Slot zero is always a fixed ingredient. Its unused choice bits on
    // new final equipment record legacy fragments. A mixed pair can have
    // two independent angel/demon choices and two pairs of boots.
    const ulong OldStart=1, OldEnd=2, ExtraDemon=4;
    // Bit 2 belongs to the fixed first slot. Wings use it for a legacy
    // Demon Wings choice. Armor instead records the new Forbidden payment.
    const ulong PaidHalo=4;
    // Wings slot 14 has always been the fixed Starboard. Encode the
    // alternate payment there, leaving existing saves and packets intact.
    const ulong ClassicBoard=1UL<<(3*14);
    internal bool OldFragment => this is Component && (receipt&JourneyLayout)==0;
    internal bool ArchivedFragment => OldFragment && receipt!=0;
    private ulong receipt;
    internal bool NoSource => this is ZenithSigil && receipt==0;
    internal bool MissingMaterials => (receipt&Cal)!=0 &&
        (!Forge.Paths.TryGetValue(Type,out var p)||p.Cal==null);
    public override void OnCreated(ItemCreationContext context)
    {
        if(context is not RecipeItemCreationContext c || !Forge.Paths.TryGetValue(Type,out var path))return;
        var parts=path.Materials(Forge.Extended);
        receipt=Forged | JourneyLayout | (path.Final && Forge.Extended?Cal:0UL);
        if(this is ZenithWings && c.Recipe.HasIngredient(ItemID.LunarBar) &&
            c.Recipe.HasIngredient(ItemID.Hoverboard) && !c.Recipe.HasIngredient(ItemID.LongRainbowTrailWings))
            receipt|=ClassicBoard;
        foreach(var item in c.ConsumedItems) {
            if(path.HaloSource!=0 && item.type==path.HaloSource) {
                receipt|=PaidHalo;
                continue;
            }
            if(path.Final && item.ModItem is Component component && Forge.Paths.TryGetValue(component.Type,out var slot)
                && ReferenceEquals(slot.Plain,path.Plain)) {
                var prior=((ForgedPiece)component).receipt;
                bool old=component.OldFragment;
                bool first=slot.Page==Forge.Stage.Start;
                if(old)receipt|=first?OldStart:OldEnd;
                if(first && prior==0)receipt|=LegacyPlate;
                foreach(int k in slot.Section(slot.Page,old)){
                    if(old && first && this is ZenithWings && k==1){
                        if(((prior>>3)&7)==1)receipt|=ExtraDemon;
                    }else if(k!=0)receipt|=prior & (7UL << (3*k));
                }
                continue;
            }
            foreach(int k in path.Final ? System.Linq.Enumerable.Range(0,parts.Length) : path.Section(path.Page)){
                int choice=Array.IndexOf(parts[k].Types,item.type);
                if(choice>=0) { receipt|=(ulong)choice<<(3*k); break; }
            }
        }
    }
    internal IEnumerable<Item> Recover()
    {
        if(!Forge.Paths.TryGetValue(Type,out var path)||MissingMaterials||NoSource)yield break;
        bool cal=(receipt&Cal)!=0;
        var pieces=path.Materials(cal);
        bool legacy=(receipt&Forged)==0;
        bool stagedOld=path.Final && this is not ZenithSigil &&
            (receipt&JourneyLayout)!=0 && (receipt&(OldStart|OldEnd))!=0;

        IEnumerable<(int index,bool archivedPinion)> Slots() {
            if(!path.Final) {
                foreach(int k in path.Section(path.Page,OldFragment))yield return (k,false);
            }else if(stagedOld){
                foreach(int k in path.Section(Forge.Stage.Start,(receipt&OldStart)!=0))
                    yield return (k,this is ZenithWings && (receipt&OldStart)!=0);
                foreach(int k in path.Section(Forge.Stage.End,(receipt&OldEnd)!=0))yield return (k,false);
                foreach(int k in path.Closing(cal))yield return (k,false);
            }else for(int k=0;k<pieces.Length;k++)yield return (k,false);
        }
        foreach(var (i,archivedPinion) in Slots()){
            // Pre-0.9 items used a gold/platinum piece instead of evil armor.
            // Never mint an expansion material from old gear or the test kit.
            var slot=pieces[i];
            if(legacy && path.Final && i>=8 && i<path.Plain.Length-4)continue;
            if(this is ZenithWings && slot.Types[0]==ItemID.LongRainbowTrailWings &&
                (receipt&(Forged|ClassicBoard))==(Forged|ClassicBoard)) {
                yield return new Item(ItemID.Hoverboard);
                yield return new Item(ItemID.LunarBar,Forge.ClassicBars);
                continue;
            }
            int choice=archivedPinion && i==1 ? ((receipt&ExtraDemon)!=0?1:0) : (int)(receipt>>(3*i)&7);
            int id=slot.Types[choice<slot.Types.Length?choice:0];
            if(i==1 && (legacy || (receipt&LegacyPlate)!=0))id=id switch {
                ItemID.ShadowHelmet=>ItemID.GoldHelmet, ItemID.ShadowScalemail=>ItemID.GoldChainmail,
                ItemID.ShadowGreaves=>ItemID.GoldGreaves, _=>id };
            yield return new Item(id,slot.Stack);
        }
        if(path.HaloSource!=0 && (receipt&(Forged|JourneyLayout|PaidHalo))==(Forged|JourneyLayout|PaidHalo))
            yield return new Item(path.HaloSource);
    }
    public override void ModifyTooltips(List<TooltipLine> lines) => GearText.Describe(this,lines);
    public override bool CanStack(Item other) => other.ModItem is ForgedPiece b && receipt==b.receipt;
    public override bool CanStackInWorld(Item other) => CanStack(other);
    public override void SaveData(TagCompound tag){ if(receipt!=0)tag["Forge09"]=unchecked((long)receipt); }
    public override void LoadData(TagCompound tag)=>receipt=unchecked((ulong)tag.GetLong("Forge09"));
    public override void NetSend(BinaryWriter writer)=>writer.Write(receipt);
    public override void NetReceive(BinaryReader reader)=>receipt=reader.ReadUInt64();
}
