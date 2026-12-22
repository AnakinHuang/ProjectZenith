using System;
using System.IO;
using System.Reflection;
using Mono.Cecil;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

// On multiplayer hit callbacks the owner reports only the victim and source.
// A report is paired with a positive native strike in either order. The server
// owns the equipment checks, echo launch history, durations and tier.
public sealed class PressureContact : ModPlayer
{
    private struct Contact
    {
        public PressureState Target;
        public ulong Echo, Strike, Pending, Sent;
        public byte Tickets;
        public bool Glove, SentStrong;
    }
    private Contact[] slots;
    internal bool SoleFire { get; private set; }
    internal int HighestOtherGlove;
    internal bool SeparateElemental;
    public override void ResetEffects()
    {
        HighestOtherGlove=0;
        SoleFire=SeparateElemental=false;
    }
    public override void PostUpdateEquips()
    {
        if (!Player.GetModPlayer<ZenithPlayer>().Sigil) return;
        // EVS 5.0.2 supplies sum minus highest for the six native glove
        // types. The Sigil already owns the top slot in Calamity. Add the
        // omitted native maximum once, only while EVS owns stacking.
        if (HighestOtherGlove>0 && SigilGloves.StackSpeed)
            Player.GetAttackSpeed(DamageClass.Melee)+=HighestOtherGlove/100f;
        SoleFire=Forge.Elemental==null && !Player.magmaStone;
        if (SoleFire) Player.magmaStone=true; // Keep the original particles and PvP behavior.
    }
    private ref Contact For(NPC n)
    {
        slots??=new Contact[Main.maxNPCs];
        ref var entry=ref slots[n.whoAmI];
        var identity=n.GetGlobalNPC<PressureState>();
        if (entry.Target!=identity) entry=new Contact {Target=identity};
        return ref entry;
    }
    private void Clear()=>slots=null;
    public override void OnEnterWorld()=>Clear();
    public override void PlayerDisconnect()=>Clear();
    public override void UpdateDead()=>Clear();

    private static bool Recent(ulong stamp, ulong limit) =>
        stamp!=0 && Main.GameUpdateCount-(stamp-1)<=limit;

    internal void Launched(int slot)
    {
        if ((uint)slot>=Main.maxNPCs || !Main.npc[slot].active) return;
        ref var c=ref For(Main.npc[slot]);
        c.Tickets=Recent(c.Echo,120) ? (byte)Math.Min(16,c.Tickets+1) : (byte)1;
        c.Echo=Main.GameUpdateCount+1;
    }

    internal void Record(NPC n)
    {
        ref var c=ref For(n);
        c.Strike=Main.GameUpdateCount+1;
        if (Recent(c.Pending,6)) Resolve(n,c.Glove);
    }
    private void Resolve(NPC n, bool glove)
    {
        var z=Player.GetModPlayer<ZenithPlayer>();
        ref var c=ref For(n);
        if (!Player.active || Player.dead || !n.active || !CombatContact.Valid(n) ||
            (glove ? !z.Sigil || !(SigilGauntlet.Linked || SigilGauntlet.FireLinked) : !z.Full || c.Tickets==0 || !Recent(c.Echo,120))) return;
        if (Recent(c.Strike,6)) {
            c.Strike=c.Pending=0;
            if (!glove) c.Tickets--;
            PressureState.Apply(n,z.Sigil);
        } else {
            c.Pending=Main.GameUpdateCount+1;
            c.Glove=glove;
        }
    }

    internal static void Hit(Player p, NPC n, bool glove)
    {
        if (p==null || !p.active || p.dead || n==null || !n.active || (uint)n.whoAmI>=Main.maxNPCs) return;
        var z=p.GetModPlayer<ZenithPlayer>();
        if (glove ? !z.Sigil : !z.Full) return;
        if (Main.netMode!=NetmodeID.MultiplayerClient) { PressureState.Apply(n,z.Sigil); return; }
        if (p.whoAmI!=Main.myPlayer) return;
        var contact=p.GetModPlayer<PressureContact>();
        ref var c=ref contact.For(n);
        if (Recent(c.Sent,5) && c.SentStrong==z.Sigil) return;
        c.Sent=Main.GameUpdateCount+1;
        c.SentStrong=z.Sigil;
        var packet=contact.Mod.GetPacket();
        packet.Write((byte)16);
        packet.Write((byte)n.whoAmI);
        packet.Write(glove);
        packet.Send();
    }

    internal static void Receive(BinaryReader r, int sender)
    {
        if (Main.netMode!=NetmodeID.Server || (uint)sender>=Main.maxPlayers) return;
        int slot=r.ReadByte();
        bool glove=r.ReadBoolean();
        if (slot>=Main.maxNPCs || !Main.player[sender].active || !Main.npc[slot].active) return;
        Main.player[sender].GetModPlayer<PressureContact>().Resolve(Main.npc[slot],glove);
    }
}

// Intercept only the Elemental Gauntlet gate inside Calamity's melee / flask
// branch. Leave its stat flag, other flasks and independently inflicted Mix intact.
public sealed class SigilGauntlet : ModSystem
{
    public static bool Linked { get; private set; }
    private static bool fireItem, fireShot;
    public static bool FireLinked => fireItem && fireShot;
    public override void Unload()=>Linked=fireItem=fireShot=false;
    public override void PostSetupContent()
    {
        if (!ModLoader.TryGetMod("CalamityMod",out var cal) || !cal.TryFind<ModItem>("ElementalGauntlet",out _)) {
            IL_Player.StatusToNPC+=FireItem;
            IL_Projectile.StatusNPC+=FireShot;
            if (!FireLinked) Mod.Logger.Warn("The Fire Gauntlet gates changed. Keeping native Hellfire. Sigil echoes still apply Unbound Zenith Pressure.");
            return;
        }
        if (cal.TryFind<ModPlayer>("CalamityPlayer",out var role)) {
            var method=role.GetType().GetMethod("NPCDebuffs",
                BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic,null,
                [typeof(NPC),typeof(bool),typeof(bool),typeof(bool),typeof(bool),typeof(bool),
                 typeof(bool),typeof(bool),typeof(bool),typeof(bool)],null);
            if (method!=null) MonoModHooks.Modify(method,Patch);
        }
        if (!Linked) Mod.Logger.Warn("Calamity's Elemental Gauntlet gate changed. Preserving its native effect. Sigil echoes still apply Unbound Zenith Pressure.");
    }

    // These two reads gate only Hellfire. The player flag itself can also
    // come from a Magma Stone or another mod, in either accessory order.
    private static ILCursor FireGate(ILContext il)
    {
        var c=new ILCursor(il);
        if (!c.TryGotoNext(MoveType.After,i=>i.MatchLdfld<Player>(nameof(Player.magmaStone)))) return null;
        c.Emit(OpCodes.Ldarg_0);
        return c;
    }
    private static void FireItem(ILContext il)
    {
        var c=FireGate(il);
        if (!(fireItem=c!=null)) return;
        c.Emit(OpCodes.Ldarg_2);
        c.EmitDelegate<Func<bool,Player,int,bool>>(KeepFire);
    }
    private static void FireShot(ILContext il)
    {
        var c=FireGate(il);
        if (!(fireShot=c!=null)) return;
        c.Emit(OpCodes.Ldarg_1);
        c.EmitDelegate<Func<bool,Projectile,int,bool>>((active,shot,slot)=>
            shot.noEnchantments || (uint)shot.owner>=Main.maxPlayers ? active : KeepFire(active,Main.player[shot.owner],slot));
    }
    private static bool KeepFire(bool enabled, Player p, int slot)
    {
        if (!enabled || !FireLinked || (uint)slot>=Main.maxNPCs || !p.GetModPlayer<ZenithPlayer>().Sigil) return enabled;
        PressureContact.Hit(p,Main.npc[slot],true);
        return !p.GetModPlayer<PressureContact>().SoleFire;
    }

    private static void Patch(ILContext il)
    {
        var c=new ILCursor(il);
        if (!c.TryGotoNext(MoveType.After,
            i=>i.OpCode==OpCodes.Ldfld && i.Operand is FieldReference f &&
                f.Name=="eGauntlet" && f.DeclaringType.Name=="CalamityPlayer",
            i=>i.OpCode==OpCodes.Brfalse || i.OpCode==OpCodes.Brfalse_S,
            i=>i.OpCode==OpCodes.Ldarg_1,
            i=>i.OpCode==OpCodes.Call && i.Operand is GenericInstanceMethod m && m.Name=="BuffType" &&
                m.GenericArguments.Count==1 && m.GenericArguments[0].FullName=="CalamityMod.Buffs.DamageOverTime.ElementalMix"))
            return;
        c.Index-=3;
        c.Emit(OpCodes.Ldarg_0);
        c.Emit(OpCodes.Ldarg_1);
        c.EmitDelegate<Func<bool,ModPlayer,NPC,bool>>(KeepOriginal);
        Linked=true;
    }

    private static bool KeepOriginal(bool enabled, ModPlayer role, NPC target)
    {
        if (!enabled || !role.Player.GetModPlayer<ZenithPlayer>().Sigil) return enabled;
        PressureContact.Hit(role.Player,target,true);
        // The Sigil calls the base ModItem directly. A separate, functional
        // Elemental Gauntlet has its own right to Calamity's original proc.
        return role.Player.GetModPlayer<PressureContact>().SeparateElemental;
    }
}
