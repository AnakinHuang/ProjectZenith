using System.Reflection;
using Terraria;
using Terraria.ModLoader;

namespace ProjectZenith.Common;

public sealed class WingBootSupport : ModSystem
{
    // Resolve only the public per-player accessory flags. Avoid invoking a
    // second accessory's update or adding any dependency on Calamity assets.
    private static ModPlayer profile;
    private static FieldInfo tracers, treads;
    private static readonly object Enabled = true;

    public override void Load() => On_Player.ApplyTouchDamage += TileContact;
    public override void Unload()
    {
        On_Player.ApplyTouchDamage -= TileContact;
        profile = null;
        tracers = treads = null;
    }
    private static void TileContact(On_Player.orig_ApplyTouchDamage orig, Player player, int type, int x, int y)
    {
        // Only intercept direct tile contact. Neither enemy damage nor darts,
        // explosives or other trap projectiles pass through this hook.
        if (player.TryGetModPlayer<ZenithPlayer>(out var state) && state.Wings) return;
        orig(player, type, x, y);
    }
    public override void PostSetupContent()
    {
        // Shoe Slot indexes types at load time. The functional wingSlot
        // value is per item and never participates in its boot registry.
        if (ModLoader.TryGetMod("ShoeSlot", out Mod shoes))
            shoes.Call(ModContent.ItemType<Items.ZenithWings>());
        if (!ModLoader.TryGetMod("CalamityMod", out Mod cal)) return;
        if (cal.TryFind("CalamityPlayer", out profile)) {
            tracers = Find("seraphTracers");
            treads = Find("angelTreads");
        }
        if (tracers == null || treads == null)
            Mod.Logger.Warn("Calamity wing boot flags unavailable. Vanilla boot effects remain active.");
    }
    private static FieldInfo Find(string name)
    {
        FieldInfo field = profile.GetType().GetField(name, BindingFlags.Public | BindingFlags.Instance);
        return field?.FieldType == typeof(bool) && !field.IsInitOnly ? field : null;
    }
    internal static void Apply(Player player, bool ground)
    {
        if (profile == null || !player.TryGetModPlayer(profile, out ModPlayer target)) return;
        tracers?.SetValue(target, Enabled);
        if (ground) treads?.SetValue(target, Enabled);
    }
}
