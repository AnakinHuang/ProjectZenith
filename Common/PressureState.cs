using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using ProjectZenith.Buffs;

namespace ProjectZenith.Common;

public sealed class PressureState : GlobalNPC
{
    public override bool InstancePerEntity => true;
    public const int BaseTime = 240, UnboundTime = 360;
    private static int Id => ModContent.BuffType<ZenithPressure>();
    public bool Unbound { get; private set; }
    public int Age { get; private set; }
    // Match the glove the Sigil actually inherits, independent of recipe and
    // stat presets. Reference DPS on a neutral target in vanilla 1.4.4.9 and
    // Calamity 2.2.4. Never sample the victim's combined life regeneration.
    private const int HellfireDps = 15;
    internal const int ElementalMixDps = 200, ElementalUnboundDps = ElementalMixDps*6/5;
    internal static int DamagePerSecond(bool unbound)
    {
        if (Forge.Elemental==null) return unbound ? HellfireDps*6/5 : HellfireDps;
        // A missing elemental API removes the modifiers, never changes the base.
        return unbound ? ElementalUnboundDps : ElementalMixDps;
    }
    internal int ElementalLoss { get; set; }
    public float CurrentDps => PressureElements.Registered && ElementalLoss>0 ? ElementalLoss*.5f : Dps;
    internal int Rank {get;private set;}=11;
    public int Dps => Rank switch {5=>0,6=>8,7=>24,8=>45,9=>80,10=>130,_=>DamagePerSecond(Unbound)};
    public int Weaken => Rank==5?0:Rank==6?3:Unbound ? 10 : 5;
    public int Cap => Rank==5?2:Rank==6?6:Unbound ? 24 : 12;
    // Half the limit at two seconds. Rounded only for the actual defense change.
    public int Erosion => (Cap * Age + (Age + 120) / 2) / (Age + 120);
    private bool applied, dirty;
    private bool inRow;

    // Calamity asks its predicates only when it lays out a row for this NPC.
    // Consume that draw request once, rather than guessing by NPC type.
    internal bool OfferToRow(NPC n,bool gold)
    {
        if (!applied || Unbound!=gold || Root(n)!=n || Remaining(n)<=0 ||
            !n.active || n.friendly || n.hide || Main.gameMenu ||
            Main.LocalPlayer is not {active:true,dead:false}) return false;
        var prefs=ModContent.GetInstance<VortexDisplay>();
        if (!prefs.ShowPressure || !prefs.PressureInRow) return false;
        inRow=true;
        return true;
    }

    internal bool ConsumeRow()
    {
        bool used=inRow;
        inRow=false;
        return used;
    }

    private int delay;

    // All segments of one worm share an exposure clock and one life drain.
    internal static NPC Root(NPC n) => (uint)n.realLife < Main.maxNPCs &&
        Main.npc[n.realLife] is {active:true} root ? root : n;

    public static bool Affected(NPC n, out PressureState state)
    {
        NPC root=Root(n);
        state=root.GetGlobalNPC<PressureState>();
        return state.applied && root.active && Remaining(root)>0;
    }

    public static int Remaining(NPC n)
    {
        int slot=n.FindBuffIndex(Id);
        return slot<0 ? 0 : n.buffTime[slot];
    }

    private void Clear()
    {
        inRow=applied=dirty=Unbound=false;
        Age=delay=ElementalLoss=0;
    }

    public override void ResetEffects(NPC npc)
    {
        if (applied && Remaining(npc)<=0) Clear();
    }

    internal void Advance(NPC n)
    {
        if (!applied || Root(n)!=n) return;
        // Long fights reach the asymptote without overflowing the packet counter.
        if (Age<ushort.MaxValue) Age++;
        if (delay>0 && --delay==0 && dirty) Sync(n);
    }

    private void Sync(NPC n)
    {
        n.netUpdate=true;
        delay=30;
        dirty=false;
    }

    internal static void Apply(NPC victim, bool unbound,int rank=11)
    {
        if (Main.netMode==NetmodeID.MultiplayerClient || !victim.active || victim.friendly ||
            victim.dontTakeDamage || victim.life<=0) return;
        NPC n=Root(victim);
        if (n.friendly || n.life<=0 || n.buffImmune[Id] || n.ModNPC is TrialAvatar or AscentKeeper) return;
        var mark=n.GetGlobalNPC<PressureState>();
        bool fresh=!mark.applied || Remaining(n)<=0;
        if (rank<5 || !fresh && mark.Rank>rank) return;
        if (fresh) mark.Clear();
        if(rank!=mark.Rank)mark.ElementalLoss=0;
        mark.Rank=rank;
        // A weaker teammate cannot keep a stronger cast alive indefinitely.
        if (mark.Unbound && !unbound) return;
        bool upgrade=unbound && !mark.Unbound;
        int duration=rank==5?120:rank==6?180:unbound ? UnboundTime : BaseTime;
        if (Remaining(n)<=0) n.AddBuff(Id,duration,quiet:true);
        int slot=n.FindBuffIndex(Id);
        if (slot<0) return; // A full set of debuff slots or an immunity veto.
        n.buffTime[slot]=duration;
        mark.applied=true;
        if (upgrade) mark.ElementalLoss=0;
        mark.Unbound=unbound;
        if (Main.netMode!=NetmodeID.Server) return;
        if (fresh || upgrade || mark.delay==0) mark.Sync(n);
        else mark.dirty=true; // Include the very last hit in a rapid sequence.
    }

    public override void SendExtraAI(NPC npc, BitWriter bits, BinaryWriter w)
    {
        int left=applied ? Remaining(npc) : 0;
        bits.WriteBit(left>0);
        if (left<=0) return;
        bits.WriteBit(Unbound);
        w.Write((ushort)Age);
        w.Write((ushort)left);
        w.Write((byte)Rank);
    }

    public override void ReceiveExtraAI(NPC npc, BitReader bits, BinaryReader r)
    {
        bool active=bits.ReadBit();
        bool strong=active && bits.ReadBit();
        int age=active ? r.ReadUInt16() : 0;
        int ticks=active ? r.ReadUInt16() : 0;
        int incoming=active?r.ReadByte():11;
        if (Main.netMode!=NetmodeID.MultiplayerClient) return;
        if (!active || ticks<=0 || npc.buffImmune[Id] || npc.ModNPC is TrialAvatar or AscentKeeper) {
            int slot=npc.FindBuffIndex(Id);
            if (slot>=0) npc.DelBuff(slot);
            Clear();
            return;
        }
        if (npc.FindBuffIndex(Id)<0) npc.AddBuff(Id,ticks,quiet:true);
        int index=npc.FindBuffIndex(Id);
        if (index<0) { Clear(); return; }
        npc.buffTime[index]=Math.Min(ticks,strong ? UnboundTime : BaseTime);
        applied=true;
        if (!applied || Unbound!=strong) ElementalLoss=0;
        Rank=Math.Clamp(incoming,5,11);
        Unbound=strong;
        Age=age;
    }

    internal bool CanDrain(NPC npc) => applied && Root(npc)==npc && !npc.dontTakeDamage &&
        !npc.immortal && Remaining(npc)>0;

    public override void UpdateLifeRegen(NPC npc, ref int damage)
    {
        if (PressureElements.Registered && Rank==11 || Rank==5 || !CanDrain(npc)) return;
        int dps=Dps;
        npc.lifeRegen=Math.Min(npc.lifeRegen,0)-2*dps;
        // Use whole pulses so a standalone DoT deals the full amount in 60 ticks.
        damage=Math.Max(damage,dps/(Unbound ? 6 : 5));
    }

    public override void ModifyIncomingHit(NPC npc, ref NPC.HitModifiers modifiers)
    {
        if (npc.defense<=0 || npc.defense>=9999 || modifiers.SuperArmor || !Affected(npc,out var mark)) return;
        // Modify this hit once. Keep the enemy's actual defense intact.
        modifiers.Defense.Flat-=Math.Min(npc.defense,mark.Erosion);
    }

    public override void ModifyHitPlayer(NPC npc, Player target, ref Player.HurtModifiers modifiers)
    {
        if (Affected(npc,out var mark)) modifiers.FinalDamage*=1-mark.Weaken*.01f;
    }

    public override void PostDraw(NPC npc, SpriteBatch batch, Vector2 screen, Color drawColor)
    {
        bool row=ConsumeRow();
        if (Main.dedServ || Main.gameMenu || npc.hide || !npc.active || npc.friendly ||
            Main.LocalPlayer is not {active:true,dead:false} player) return;
        var display=ModContent.GetInstance<VortexDisplay>();
        float badgeRadius=0;
        if (display.ShowRogueLock && player.GetModPlayer<EmpyreanPlayer>().Marker(npc,out var pose))
            badgeRadius=TargetArt.DrawLock(batch,npc.Center-screen,pose);
        if (applied && display.ShowPressure && Remaining(npc)>0)
            TargetArt.DrawSeal(batch,npc,screen,this,row,badgeRadius);
    }
}

// Follow the actual parent, including a hostile projectile's children. Never
// guess a shooter from proximity or transfer an old missile to a reused slot.
public sealed class PressureShot : GlobalProjectile
{
    public override bool InstancePerEntity => true;
    private NPC source;
    private PressureState instance;
    private bool Live => source is {active:true} && source==Main.npc[source.whoAmI] &&
        source.GetGlobalNPC<PressureState>()==instance;
    private void Track(NPC npc)
    {
        source=npc==null ? null : PressureState.Root(npc);
        instance=source?.GetGlobalNPC<PressureState>();
    }
    public override void OnSpawn(Projectile p, IEntitySource origin)
    {
        if (origin is not EntitySource_Parent parent) return;
        if (parent.Entity is NPC npc && !npc.friendly && (uint)npc.whoAmI<Main.maxNPCs) Track(npc);
        else if (parent.Entity is Projectile other && other.TryGetGlobalProjectile<PressureShot>(out var prior)
            && prior.Live) Track(prior.source);
    }
    public override void SendExtraAI(Projectile p, BitWriter bits, BinaryWriter w)
    {
        bool linked=Main.netMode==NetmodeID.Server && Live;
        bits.WriteBit(linked);
        if (linked) w.Write((byte)source.whoAmI);
    }
    public override void ReceiveExtraAI(Projectile p, BitReader bits, BinaryReader r)
    {
        int slot=bits.ReadBit() ? r.ReadByte() : -1;
        if (Main.netMode==NetmodeID.MultiplayerClient)
            Track((uint)slot<Main.maxNPCs && Main.npc[slot].active ? Main.npc[slot] : null);
    }
    public override void ModifyHitPlayer(Projectile p, Player target, ref Player.HurtModifiers modifiers)
    {
        if (p.hostile && !p.friendly && !p.trap && Live && PressureState.Affected(source,out var mark))
            modifiers.FinalDamage*=1-mark.Weaken*.01f;
    }
}
