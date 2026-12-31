using System;
using System.Collections.Generic;
using System.IO;
using Terraria;
using Terraria.ID;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

// Cooldown runs on world ticks, independently of visuals, loadouts and weapon speed.
// Saturating the counter stores one opportunity, never a heal or a bottle's potency.
public struct BottleClock
{
    public int Count { get; private set; }
    public int Left { get; private set; }
    public void Tick() { if (Left > 0) Left--; }
    public void ClearCount() => Count = 0;
    public bool Drink(int needed,int delay,bool missing=true)
    {
        if (Left==0 && !missing) return false;
        Count = Math.Min(needed,Count+1);
        if (Left > 0 || Count < needed) return false;
        Count = 0;
        Left = delay * 60;
        return true;
    }
}

public sealed class TwinStreams : ModPlayer
{
    private BottleClock crimson, azure;
    private readonly Queue<bool> waiting = new();
    internal int Age { get; private set; } = -1;
    internal bool FromLife { get; private set; }
    private int netLock;
    private Item drinking;
    private int life, mana;
    // Each direction gets half a second. Hold the exchange at the halo
    // for twelve ticks. This queue never delays the actual potion effect.
    public const int Leg=30, Exchange=12, Return=Leg+Exchange, Duration=Return+Leg;

    public override void Load()
    {
        On_Player.ApplyLifeAndOrMana += Drink;
        IL_Player.ApplyLifeAndOrMana += Observe;
    }
    public override void Unload()
    {
        IL_Player.ApplyLifeAndOrMana -= Observe;
        On_Player.ApplyLifeAndOrMana -= Drink;
    }

    // Read the actual, post-hook amounts at the two call sites. Hooking the tiny
    // getters themselves can miss inlined calls. Never execute a healing hook twice.
    private void Observe(ILContext il)
    {
        var c=new ILCursor(il);
        foreach (string getter in new[]{"GetHealLife","GetHealMana"}) {
            if (!c.TryGotoNext(MoveType.After,i=>i.MatchCallOrCallvirt<Player>(getter))) {
                Mod.Logger.Warn("Potion potency unavailable for "+getter+"; using the base item amount.");
                continue;
            }
            c.Emit(OpCodes.Dup);
            c.Emit(OpCodes.Ldarg_0);
            c.Emit(OpCodes.Ldarg_1);
            c.EmitDelegate<Action<int,Player,Item>>((n,p,item)=>{
                if (p.whoAmI!=Main.myPlayer || !p.TryGetModPlayer<TwinStreams>(out var s) || s.drinking!=item) return;
                if (getter=="GetHealLife") s.life=n;
                else s.mana=n;
            });
        }
    }

    private static void Drink(On_Player.orig_ApplyLifeAndOrMana orig, Player p, Item item)
    {
        if (Main.netMode == NetmodeID.Server || p.whoAmI != Main.myPlayer || !p.active || p.dead ||
            item == null || !item.consumable || !NebulaCharge.IsSpell(p.HeldItem) ||
            !p.TryGetModPlayer<ZenithPlayer>(out var z) || !z.Full || z.Nebula.Stage < 1 ||
            !p.TryGetModPlayer<TwinStreams>(out var s) || s.drinking != null) {
            orig(p,item);
            return;
        }
        // Snapshot eligibility before the native use. At zero stacks the drink
        // is wholly vanilla, including cooldown, banking and visual queues.
        int stage = z.Nebula.Stage;
        s.drinking = item;
        s.life = item.healLife;
        s.mana = item.healMana;
        try { orig(p,item); }
        finally { s.drinking = null; }
        // A single mixed bottle has a single primary type. Two distinct
        // drinks on one tick still use independent budgets.
        if (s.life > 0) s.Convert(true,s.life,stage);
        else if (s.mana > 0) s.Convert(false,s.mana,stage);
    }

    public static int Amount(int value, bool red, int stage)
    {
        if (stage < 1) return 0;
        int percent = Ascent.Rank switch {
            <=2=>0,3=>red?50:0,
            4=>red?40+10*Math.Min(2,stage):5*Math.Min(2,stage),
            5=>red?45+10*Math.Min(3,stage):10+5*Math.Min(3,stage),
            6=>red?60+10*Math.Min(3,stage):20+5*Math.Min(3,stage),
            _=>red ? (stage >= 4 ? 125 : stage == 3 ? 100 : 75)
                          : (stage >= 4 ? 50 : stage == 3 ? 40 : 25) };
        return (int)Math.Clamp((long)value * percent / 100,0,int.MaxValue);
    }
    private void Convert(bool red,int potency,int stage)
    {
        int n = Amount(potency,red,stage);
        var g = Tuning.Gear;
        if (n == 0 || Player.dead) return;
        if (red) {
            n = Math.Min(n,Player.statManaMax2-Player.statMana);
            if (!crimson.Drink(g.CrimsonBottles,g.CrimsonDelay,n>0)) return;
            Player.statMana += n;
            Player.ManaEffect(n);
            if (Main.netMode == NetmodeID.MultiplayerClient)
                NetMessage.SendData(MessageID.PlayerMana,number:Player.whoAmI);
        } else {
            n = Math.Min(n,Player.statLifeMax2-Player.statLife);
            if (!azure.Drink(g.AzureBottles,g.AzureDelay,n>0)) return;
            Player.Heal(n);
        }
        ZenithAudio.Play(Player, red ? ZenithCue.ToMana : ZenithCue.ToLife);
        Enqueue(red);
        if (Main.netMode == NetmodeID.MultiplayerClient) Send(red);
    }

    private void Enqueue(bool red)
    {
        if (Age < 0) { FromLife=red; Age=0; }
        else if (waiting.Count < 8) waiting.Enqueue(red);
    }
    private void Send(bool red, int except=-1)
    {
        var m = Mod.GetPacket();
        m.Write((byte)14);
        m.Write((byte)Player.whoAmI);
        m.Write(red);
        m.Send(-1,except);
    }
    internal static void Receive(BinaryReader input,int sender)
    {
        int id=input.ReadByte();
        bool red=input.ReadBoolean();
        bool server=Main.netMode==NetmodeID.Server;
        if (id>=Main.maxPlayers || id==Main.myPlayer || (server ? id!=sender : sender<Main.maxPlayers)) return;
        var p=Main.player[id];
        if (!p.active || p.dead || !p.GetModPlayer<ZenithPlayer>().Full) return;
        var s=p.GetModPlayer<TwinStreams>();
        if (!server) s.Enqueue(red);
        else if (s.netLock<78) { s.netLock+=39; s.Send(red,sender); }
    }
    public override void PostUpdate()
    {
        crimson.Tick(); azure.Tick();
        if (netLock>0) netLock--;
        if (!Player.GetModPlayer<ZenithPlayer>().Full) { Cancel(); return; }
        if (Age >= 0 && ++Age >= Duration) {
            Age=-1;
            if (waiting.TryDequeue(out bool red)) Enqueue(red);
        }
    }
    private void Cancel()
    {
        Age=-1; waiting.Clear();
        crimson.ClearCount(); azure.ClearCount();
    }
    public override void UpdateDead() { Cancel(); crimson.Tick(); azure.Tick(); }
    public override void OnEnterWorld() { Cancel(); crimson=azure=default; }
}
