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
        public ulong Strike, Pending, Sent;
        public (ulong Tick,byte Count)[] Echoes;
        public bool SentStrong;
        public Origin Report;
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

    private readonly record struct Origin(Affinity Family, bool Echo, int Identity=-1)
    {
        internal bool Strong(ZenithPlayer z) => !Echo || z.StrongEcho(Family);
    }

    internal void Launched(int slot,Affinity form)
    {
        if ((uint)slot>=Main.maxNPCs || !Main.npc[slot].active) return;
        ref var c=ref For(Main.npc[slot]);
        c.Echoes??=new (ulong,byte)[(int)Affinity.Empyrean+1];
        ref var launch=ref c.Echoes[(int)form];
        launch.Count=Recent(launch.Tick,120) ? (byte)Math.Min(16,launch.Count+1) : (byte)1;
        launch.Tick=Main.GameUpdateCount+1;
    }

    internal void Record(NPC n)
    {
        ref var c=ref For(n);
        c.Strike=Main.GameUpdateCount+1;
        if (Recent(c.Pending,6)) Resolve(n,c.Report);
    }

    private bool ValidClassHit(ZenithPlayer z, Origin source)
    {
        if (!z.Wears(source.Family)) return false;
        if (source.Identity>=0) {
            foreach(var shot in Main.ActiveProjectiles) {
                if (shot.owner!=Player.whoAmI || shot.identity!=source.Identity) continue;
                if (!WeaponOrigin.Accept(shot)) return false;
                // Remote vanilla throws arrive without an item-use source
                // and with the ranged class. Match the concrete weapon/shot
                // pair before falling back to the projectile damage class.
                if (Player.HeldItem.shoot==shot.type &&
                    shot.TryGetGlobalProjectile<WeaponOrigin>(out var origin) && origin.Weapon==0 &&
                    RelicWeapons.Form(Player.HeldItem)==Affinity.Empyrean)
                    return source.Family==Affinity.Empyrean;
                return RelicWeapons.Form(shot)==source.Family;
            }
        }
        // A single-hit projectile may already have been removed.
        return RelicWeapons.Form(Player.HeldItem)==source.Family;
    }
    private void Resolve(NPC n, Origin source)
    {
        var z=Player.GetModPlayer<ZenithPlayer>();
        ref var c=ref For(n);
        if (!Player.active || Player.dead || !n.active || !DuelField.MayAttack(Player,n) || !CombatContact.Valid(n)) return;
        int family=(int)source.Family;
        if (source.Echo) {
            if (!z.Full || c.Echoes==null || c.Echoes[family].Count==0 || !Recent(c.Echoes[family].Tick,120)) return;
        } else if (source.Family==Affinity.Solar) {
            if (!z.Sigil || !(SigilGauntlet.Linked || SigilGauntlet.FireLinked)) return;
        } else if (!ValidClassHit(z,source)) return;
        if (Recent(c.Strike,6)) {
            c.Strike=c.Pending=0;
            if (source.Echo) c.Echoes[family].Count--;
            PressureState.Apply(n,source.Strong(z),source.Echo?z.Rank:11);
        } else {
            c.Pending=Main.GameUpdateCount+1;
            c.Report=source;
        }
    }

    internal static void Hit(Player p,NPC n,bool glove,Affinity family=Affinity.Unknown) =>
        ReportHit(p,n,new Origin(glove?Affinity.Solar:family,!glove));

    internal static void ClassHit(Player p,NPC n,Affinity family,int identity) =>
        ReportHit(p,n,new Origin(family,false,identity));

    private static void ReportHit(Player p, NPC n, Origin source)
    {
        if (p==null || !p.active || p.dead || n==null || !n.active || (uint)n.whoAmI>=Main.maxNPCs || !DuelField.MayAttack(p,n)) return;
        var z=p.GetModPlayer<ZenithPlayer>();
        if (source.Echo ? !z.Full : source.Family==Affinity.Solar ? !z.Sigil : !z.Wears(source.Family)) return;
        bool strong=source.Strong(z);
        if (Main.netMode!=NetmodeID.MultiplayerClient) {
            PressureState.Apply(n,strong,source.Echo?z.Rank:11);
            return;
        }
        if (p.whoAmI!=Main.myPlayer) return;
        var contact=p.GetModPlayer<PressureContact>();
        ref var c=ref contact.For(n);
        if (Recent(c.Sent,5) && c.SentStrong==strong) return;
        c.Sent=Main.GameUpdateCount+1;
        c.SentStrong=strong;
        var packet=contact.Mod.GetPacket();
        packet.Write((byte)16);
        packet.Write((byte)n.whoAmI);
        packet.Write((byte)source.Family);
        packet.Write(source.Echo);
        if (!source.Echo && source.Family!=Affinity.Solar) packet.Write(source.Identity);
        packet.Send();
    }

    internal static void Receive(BinaryReader r, int sender)
    {
        if (Main.netMode!=NetmodeID.Server || (uint)sender>=Main.maxPlayers) return;
        int slot=r.ReadByte();
        Affinity family=(Affinity)r.ReadByte();
        bool echo=r.ReadBoolean();
        if (slot>=Main.maxNPCs || family>Affinity.Empyrean || !Main.player[sender].active || !Main.npc[slot].active) return;
        int identity=echo || family==Affinity.Solar ? -1 : r.ReadInt32();
        if (identity < -1) return;
        Main.player[sender].GetModPlayer<PressureContact>().Resolve(Main.npc[slot],new Origin(family,echo,identity));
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
