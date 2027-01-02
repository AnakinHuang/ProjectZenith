using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using ProjectZenith.Common;

namespace ProjectZenith;

public sealed class ZenithMod : Mod
{
    internal static ModKeybind ToggleKey, RogueToggle, RogueNext;
    public override void Load()
    {
        if (Main.dedServ) return;
        RogueToggle=KeybindLoader.RegisterKeybind(this,"ToggleRogueLock","OemComma");
        RogueNext=KeybindLoader.RegisterKeybind(this,"NextRogueTarget","OemPeriod");
        ToggleKey = KeybindLoader.RegisterKeybind(this, "ToggleApparition", "None");
    }
    public override void Unload() => ToggleKey = RogueToggle = RogueNext = null;

    // Editors can enumerate all loaded IDs or ask for compatible IDs on a
    // specific item. Never return the mutable internal list or sample a roll.
    public override object Call(params object[] args) => args switch {
        ["RegisterPrefixEquipEffects", ModPrefix prefix, System.Action<Item, Player> callback] =>
            MiscPrefixCompat.Register(prefix, callback),
        ["GetPrefixIds"] => ModContent.GetInstance<PrefixEditors>().Ids(null),
        ["GetPrefixIds", Item item] => ModContent.GetInstance<PrefixEditors>().Ids(item),
        _ => base.Call(args)
    };

    // Packet 1 is strictly cosmetic. The sender cannot change a remote ward or player stats.
    internal static void Visual(int owner, int layers, int dir, int to = -1, int except = -1, int remaining = 0)
    {
        var msg = ModContent.GetInstance<ZenithMod>().GetPacket();
        msg.Write((byte)1);
        msg.Write((byte)owner);
        msg.Write((byte)layers);
        msg.Write((sbyte)dir);
        msg.Write((byte)remaining);
        msg.Send(to, except);
    }
    internal static void UpdateAim(Vector2 aim)
    {
        var msg = ModContent.GetInstance<ZenithMod>().GetPacket();
        msg.Write((byte)2);
        msg.Write(aim.X);
        msg.Write(aim.Y);
        msg.Send();
    }
    internal static void ReportCompanion(int identity, int victim)
    {
        var msg = ModContent.GetInstance<ZenithMod>().GetPacket();
        msg.Write((byte)3);
        msg.Write(identity);
        msg.Write((short)victim);
        msg.Send();
    }
    internal static void ReportWeapon(int victim, int item, int shot)
    {
        var msg = ModContent.GetInstance<ZenithMod>().GetPacket();
        msg.Write((byte)6);
        msg.Write((short)victim);
        msg.Write(item);
        msg.Write(shot);
        msg.Send();
    }
    internal static void SendStage(int owner, int stage, int to)
    {
        var msg = ModContent.GetInstance<ZenithMod>().GetPacket();
        msg.Write((byte)7);
        msg.Write((byte)owner);
        msg.Write((byte)stage);
        msg.Send(to, owner);
    }
    internal static void CompanionVisual(int owner, int victim)
    {
        if (Main.netMode != NetmodeID.Server) return;
        var msg = ModContent.GetInstance<ZenithMod>().GetPacket();
        msg.Write((byte)4);
        msg.Write((byte)owner);
        msg.Write((short)victim);
        msg.Send(-1, owner);
    }
    public override void HandlePacket(BinaryReader reader, int whoAmI)
    {
        try {
            switch (reader.ReadByte()) {
                case 20:
                    SpiritBond.Receive(reader,whoAmI);
                    break;
                case 19:
                    ProjectZenith.Common.SoulWire.Read(reader,whoAmI);
                    break;
                case 18:
                    EmpyreanPlayer.ReceiveControl(reader,whoAmI);
                    break;
                case 17:
                    SolarResponse.Receive(reader.ReadByte(),whoAmI);
                    break;
                case 16:
                    PressureContact.Receive(reader,whoAmI);
                    break;
                case 15 when Main.netMode == NetmodeID.MultiplayerClient && whoAmI >= Main.maxPlayers:
                    StarRite.Receive(reader);
                    break;
                case 14:
                    TwinStreams.Receive(reader,whoAmI);
                    break;
                case 1:
                    int owner = reader.ReadByte(), layers = reader.ReadByte(), side = reader.ReadSByte();
                    // Join sync also sends our own ward. Consume its optional tail even when the preview is ignored.
                    int bloom = reader.BaseStream.Position < reader.BaseStream.Length ? reader.ReadByte() : 0;
                    bool server = Main.netMode == NetmodeID.Server;
                    if (owner >= Main.maxPlayers || layers > 4 || side < -1 || side > 2 || (side == 2 && layers != 3) ||
                        (server && whoAmI != owner) || !Main.player[owner].active || owner == Main.myPlayer) return;
                    var p = Main.player[owner].GetModPlayer<ZenithPlayer>();
                    p.PreviewLayers = layers;
                    p.PreviewBloom=layers<4 && bloom<=Resonance.BloomWindow ? bloom : 0;
                    if (side == 2) p.BeginBlink();
                    else if (side != 0) p.BeginParry(side);
                    if (server) Visual(owner, layers, side, -1, owner, p.PreviewBloom);
                    break;
                case 2 when Main.netMode == NetmodeID.Server && (uint)whoAmI < Main.maxPlayers:
                    var point = new Vector2(reader.ReadSingle(), reader.ReadSingle());
                    Main.player[whoAmI].GetModPlayer<ZenithPlayer>().RememberAim(point);
                    break;
                case 3 when Main.netMode == NetmodeID.Server && (uint)whoAmI < Main.maxPlayers:
                    ZenithStrike.CompanionHit(Main.player[whoAmI], reader.ReadInt32(), reader.ReadInt16());
                    break;
                // Client-side display only. Never accept or relay a client-sent mark.
                case 4 when Main.netMode == NetmodeID.MultiplayerClient && whoAmI >= Main.maxPlayers:
                    int from = reader.ReadByte(), target = reader.ReadInt16();
                    if (from >= Main.maxPlayers || from == Main.myPlayer || (uint)target >= Main.maxNPCs) return;
                    Main.player[from].GetModPlayer<ZenithPlayer>().ReceiveMark(Main.npc[target]);
                    break;
                case 13 when Main.netMode == NetmodeID.Server && (uint)whoAmI < Main.maxPlayers:
                    Main.player[whoAmI].GetModPlayer<UnboundCollection>().Receive(reader.ReadByte());
                    break;
                case 11:
                    EmpyreanPlayer.Receive(reader,whoAmI,false);
                    break;
                case 12:
                    EmpyreanPlayer.Receive(reader,whoAmI,true);
                    break;
                case 10:
                    ZenithRush.Receive(reader,whoAmI);
                    break;
                case 8:
                    VortexPlayer.Receive(reader,whoAmI,false);
                    break;
                case 9:
                    VortexPlayer.Receive(reader,whoAmI,true);
                    break;
                case 6 when Main.netMode == NetmodeID.Server && (uint)whoAmI < Main.maxPlayers:
                    var state = Main.player[whoAmI].GetModPlayer<ZenithPlayer>();
                    state.Contacts.Report(state,reader.ReadInt16(),reader.ReadInt32(),reader.ReadInt32());
                    break;
                case 7 when Main.netMode == NetmodeID.MultiplayerClient && whoAmI >= Main.maxPlayers:
                    int caster = reader.ReadByte(), stage = reader.ReadByte();
                    if (caster < Main.maxPlayers && caster != Main.myPlayer && stage <= 67)
                        Main.player[caster].GetModPlayer<ZenithPlayer>().RemoteStage = stage;
                    break;
                case 5 when Main.netMode == NetmodeID.MultiplayerClient && whoAmI >= Main.maxPlayers:
                    int slot = reader.ReadByte();
                    if (slot < Main.maxPlayers) Main.player[slot].GetModPlayer<ZenithPlayer>().Volley.Read(reader, Main.player[slot]);
                    break;
            }
        }
        catch (EndOfStreamException) { /* Ignore incomplete visual or aim data. */ }
    }
}
