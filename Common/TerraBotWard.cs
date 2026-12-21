using System;
using System.Reflection;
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
            if (registered != null && reference != null) return;
            break;
        }
        registered = null;
        reference = null;
        Mod.Logger.Warn("TerraPlayerBot registry unavailable. AI ward integration is disabled.");
    }

    public override void Unload()
    {
        registered = null;
        reference = null;
    }

    internal static bool Owns(Player p)
    {
        int i = p.whoAmI;
        return registered != null && Main.netMode != NetmodeID.MultiplayerClient &&
            (uint)i < Main.maxPlayers && ReferenceEquals(Main.player[i], p) &&
            registered(i) && ReferenceEquals(reference(i), p);
    }
}
