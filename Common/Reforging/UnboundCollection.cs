using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent.Achievements;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.UI;
using Terraria.ModLoader.IO;
using ProjectZenith.Items;
using static Terraria.ModLoader.ModContent;

namespace ProjectZenith.Common;

// Each bit represents a piece, not an item ID. Mod IDs change with load order.
// This is a character achievement, independent of both the world and loadout.
public sealed class UnboundCollection : ModPlayer
{
    private const byte Complete = 0b1_1111;
    private static int[] required;
    private byte pieces;
    private bool sentEntryState;

    public override void SetStaticDefaults() => required = [
        ItemID.Zenith, ItemType<ZenithHelm>(), ItemType<ZenithPlate>(),
        ItemType<ZenithGreaves>(), ItemType<ZenithWings>()
    ];

    internal bool Unlocked => pieces == Complete;

    // Bit 0 = Zenith. Bits 1..4 = helm, plate, greaves, wings. The same
    // character data is used for both the reforge and the personal story.
    internal byte Acquired => pieces;
    internal static byte Remembered(Player p) =>
        p != null && p.TryGetModPlayer<UnboundCollection>(out var book) ? book.Acquired : (byte)0;

    internal static bool CanRoll(Player player) =>
        player != null && (uint)player.whoAmI < Main.maxPlayers &&
        player.TryGetModPlayer<UnboundCollection>(out var progress) && progress.Unlocked;

    public override void SaveData(TagCompound tag)
    {
        if (pieces != 0) tag["Pieces"] = pieces;
    }

    public override void LoadData(TagCompound tag) => pieces = (byte)(tag.GetByte("Pieces") & Complete);

    // Include vanilla's entry scan of equipment, loadouts and personal banks.
    // The pickup event carries a 16-bit net ID, including for modded equipment.
    public override void Load() => AchievementsHelper.OnItemPickup += Pickup;
    public override void Unload()
    {
        AchievementsHelper.OnItemPickup -= Pickup;
        required = null;
    }

    private static void Pickup(Player player, short type, int stack)
    {
        if (stack > 0) Record(player, unchecked((ushort)type));
    }

    public override bool OnPickup(Item item)
    {
        Record(Player, item.type);
        return true;
    }

    internal static void Record(Player player, int type)
    {
        if (Main.netMode == NetmodeID.Server || player == null || player.whoAmI != Main.myPlayer ||
            (uint)player.whoAmI >= Main.maxPlayers || !player.TryGetModPlayer<UnboundCollection>(out var progress)) return;
        if(!Main.gameMenu && type>=ItemID.Count && ItemLoader.GetItem(type) is ForgedPiece)
            TrialScale.Learn(player,TrialScale.Find(type));
        if(progress.Unlocked) return;
        int index = Array.IndexOf(required, type);
        if (index < 0) return;
        byte before = progress.pieces;
        progress.pieces |= (byte)(1 << index);
        if (before == progress.pieces) return;
        if (Main.netMode == NetmodeID.SinglePlayer && player.active)
            SoulWorld.For(player).Obtained = progress.Acquired;
        progress.Send();
    }

    internal string Missing()
    {
        var icons = new List<string>(required.Length);
        for (int i = 0; i < required.Length; ++i)
            if ((pieces & (1 << i)) == 0) icons.Add($"[i:{required[i]}]");
        return Language.GetTextValue("Mods.ProjectZenith.Reforging.Locked",
            required.Length - icons.Count, string.Join(" ", icons));
    }

    // Share partial character acquisition on join and on newly collected items.
    // Neither craft receipts nor world progression travel in this packet.
    public override void OnEnterWorld()
    {
        if (Player.whoAmI != Main.myPlayer) return;
        if (Main.netMode == NetmodeID.SinglePlayer)
            SoulWorld.For(Player).Obtained = Acquired;
        else Send();
        // One entry scan also recovers old saves with items in a bank or another loadout.
        ushort mask=0;
        void Scan(Item[] items){
            if(items==null)return;
            foreach(var i in items)if(i!=null&&!i.IsAir&&i.ModItem is ForgedPiece)
                mask|=TrialScale.Find(i.type);
        }
        Scan(Player.inventory);Scan(Player.armor);
        Scan(Player.bank.item);Scan(Player.bank2.item);Scan(Player.bank3.item);Scan(Player.bank4.item);
        foreach(var set in Player.Loadouts)Scan(set.Armor);
        TrialScale.Learn(Player,mask);
    }

    public override void SyncPlayer(int toWho, int fromWho, bool newPlayer) => Send();

    private void Send()
    {
        if (Main.netMode != NetmodeID.MultiplayerClient || Player.whoAmI != Main.myPlayer) return;
        var packet = Mod.GetPacket();
        packet.Write((byte)13);
        packet.Write(pieces);
        packet.Send();
    }

    public override void PlayerDisconnect()
    {
        // Only the server's temporary mirror belongs to the connection.
        if (Main.netMode == NetmodeID.Server) { pieces = 0; sentEntryState = false; }
    }

    internal void Receive(byte mask)
    {
        if (Main.netMode != NetmodeID.Server || (mask & ~Complete) != 0) return;
        // Never downgrade during a connection if the join snapshot arrives late.
        pieces |= mask;
        if (!Player.active || string.IsNullOrEmpty(Player.name)) return;
        var journal = SoulWorld.For(Player);
        // Clients report even an empty collection on entry. A waiting lobby has
        // no periodic broadcast. Send the roster and personal ledger once to
        // this connection even if the saved collection has not changed.
        if (sentEntryState && journal.Obtained == Acquired) return;
        if (!sentEntryState && DuelField.Running) DuelField.Sync(Player.whoAmI);
        sentEntryState = true;
        journal.Obtained = Acquired;
        SoulWire.Sync(Player);
    }
}

// As in Boss Checklist, only acquisition contexts count. Editor previews,
// recipe previews, item cloning and reapplying an ID do not create progress.
public sealed class CollectedItem : GlobalItem
{
    public override void OnCreated(Item item, ItemCreationContext context)
    {
        if (Main.netMode != NetmodeID.Server && context is RecipeItemCreationContext or BuyItemCreationContext)
            UnboundCollection.Record(Main.LocalPlayer, item.type);
    }

    public override void ModifyTooltips(Item item, List<TooltipLine> tooltips)
    {
        if (item.tooltipContext != ItemSlot.Context.PrefixItem ||
            !Main.LocalPlayer.TryGetModPlayer<UnboundCollection>(out var progress) ||
            progress.Unlocked || !ReforgePool.OffersUnbound(item)) return;

        tooltips.Add(new TooltipLine(Mod, "UnboundCollection", progress.Missing()) {
            OverrideColor = new Color(227, 201, 137)
        });
    }
}
