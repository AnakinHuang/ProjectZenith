using System;
using System.Reflection;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

// The single-player world or the server runs these companions. A remote
// human also has a player slot, so slot number or connection state alone
// cannot decide who should handle equipment, hits or visual snapshots.
public sealed class TerraBotWard : ModSystem
{
    private static Func<int, bool> registered;
    private static Func<int, Player> reference;
    private static Func<int, object> brain;
    private static PropertyInfo victim, aim;
    internal static bool Linked=>registered!=null&&reference!=null&&brain!=null;

    public override void PostSetupContent()
    {
        if (!ModLoader.TryGetMod("TerraPlayerBot", out var mod)) return;
        foreach (var system in mod.GetContent<ModSystem>()) {
            Type type = system.GetType();
            if (type.FullName != "TerraPlayerBot.TerraPlayerBotSystem") continue;
            // Resolve public accessors once. No lookups, allocations or calls
            // into the bot registry on a multiplayer observer.
            const BindingFlags access = BindingFlags.Instance | BindingFlags.Public;
            T Bind<T>(string name) where T : Delegate
            {
                var method = type.GetMethod(name, access, null, new[] { typeof(int) }, null);
                return method == null || method.ContainsGenericParameters ? null :
                    Delegate.CreateDelegate(typeof(T), system, method, false) as T;
            }
            registered = Bind<Func<int, bool>>("IsBot");
            reference = Bind<Func<int, Player>>("GetReference");
            if (registered == null || reference == null) break;
            var info=type.GetMethod("GetBrain",access,null,new[] {typeof(int)},null);
            if (info==null || info.ReturnType.IsValueType) return;
            brain=Bind<Func<int,object>>("GetBrain");
            var slot=info.ReturnType.GetProperty("CurrentTargetNpc",access);
            var point=info.ReturnType.GetProperty("AimPosition",access);
            if (slot?.PropertyType==typeof(int) && slot.CanRead) victim=slot;
            if (point?.PropertyType==typeof(Vector2) && point.CanRead) aim=point;
            return;
        }
        registered = null;
        reference = null;
        Mod.Logger.Warn("TerraPlayerBot registry unavailable. AI ward integration is disabled.");
    }

    public override void Unload()
    {
        registered = null;
        reference = null;
        brain=null;victim=aim=null;
    }

    // Only the local human has a pointer. Some bot updates temporarily put
    // their own slot into Main.myPlayer. A remote multiplayer human still
    // owns a real input stream, so never classify one by slot alone.
    internal static bool Autonomous(Player p) =>
        Main.netMode == NetmodeID.SinglePlayer && p.whoAmI != Main.myPlayer || Owns(p);

    internal static bool HasPointer(Player p) =>
        Main.netMode != NetmodeID.Server && p.whoAmI == Main.myPlayer && !Owns(p);

    private static object Brain(Player p) => brain != null && Owns(p) ? brain(p.whoAmI) : null;

    // A bot's current NPC is authoritative for fresh weapon swings. Never
    // turn a stale aim point into a hit or borrow another player's focus.
    internal static NPC Opponent(Player p, float range, bool rogue=false)
    {
        object state=Brain(p);
        int slot=state != null && victim != null ? (int)victim.GetValue(state) : p.MinionAttackTargetNPC;
        if ((uint)slot>=Main.maxNPCs || !(range>0)) return null;
        NPC n=Main.npc[slot];
        if (n==null || !n.active || n.life<=0 || n.friendly || n.dontTakeDamage ||
            !(n.DistanceSQ(p.Center)<=range*range)) return null;
        if (!rogue && n.type==NPCID.TargetDummy) return n;
        return ApparitionFocus.Hostile(p,n) ? n : null;
    }

    // This vector is just for pointing. It never authorizes a free echo.
    internal static Vector2 PoseAim(Player p)
    {
        object state=Brain(p);
        if (state!=null && aim?.GetValue(state) is Vector2 point && point!=Vector2.Zero &&
            float.IsFinite((point-p.Center).LengthSquared())) return point;
        return Opponent(p,ZenithStrike.DetectionRange)?.Center ??
            p.MountedCenter + p.itemRotation.ToRotationVector2()*(p.direction*200f);
    }

    internal static bool Owns(Player p)
    {
        int i = p.whoAmI;
        return registered != null && Main.netMode != NetmodeID.MultiplayerClient &&
            (uint)i < Main.maxPlayers && ReferenceEquals(Main.player[i], p) &&
            registered(i) && ReferenceEquals(reference(i), p);
    }
}
