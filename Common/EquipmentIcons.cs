using System;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;
using ProjectZenith.Buffs;

namespace ProjectZenith.Common;

// Native HUD owns position, tint, hiding and hit testing for the entire sprite.
[Autoload(Side = ModSide.Client)]
public sealed class EquipmentIcons : ModSystem
{
    private sealed class Icon
    {
        private readonly int type;
        private readonly Asset<Texture2D> original;
        private Asset<Texture2D> current;
        private int frame;
        public Icon(int type)
        {
            this.type = type;
            current = original = TextureAssets.Buff[type];
        }
        public void Show(int next, string family = null)
        {
            var assets = TextureAssets.Buff;
            if (next == frame || assets == null || (uint)type >= assets.Length ||
                !ReferenceEquals(assets[type], current)) return;
            current = next == 0 ? original : ModContent.Request<Texture2D>(
                "ProjectZenith/Art/Status/" + family + Math.Abs(next), AssetRequestMode.ImmediateLoad);
            assets[type] = current;
            frame = next;
        }
    }
    private Icon ward, dodge, rift;
    public override void PostSetupContent()
    {
        ward = new Icon(ModContent.BuffType<ZenithWard>());
        dodge = new Icon(ModContent.BuffType<ZenithDodge>());
        rift = new Icon(ModContent.BuffType<RiftCooldown>());
    }
    public override void PostUpdateEverything()
    {
        if (Main.gameMenu || Main.myPlayer >= Main.maxPlayers) return;
        var player = Main.LocalPlayer;
        var state = player.GetModPlayer<ZenithPlayer>();
        if (!player.active || player.dead || !state.Full) { Restore(); return; }
        using var scope=new Ascent.Scope(player);
        var w = state.Ward;
        ward.Show(w.Layers == 3 ? 0 : w.Layers + 1, "Ward");
        int seconds = (state.RealTicks(w.DodgeWait) + 59) / 60;
        if (w.Cooldown > 0) dodge.Show(Math.Clamp(seconds, 1, 120), "Dodge");
        else dodge.Show(-Math.Clamp(seconds, 0, 40), "Charge");
        rift.Show(Math.Clamp(player.GetModPlayer<ZenithRush>().WallSeconds, 0, 60), "Rift");
    }
    private void Restore()
    {
        ward?.Show(0);
        dodge?.Show(0);
        rift?.Show(0);
    }
    public override void OnWorldUnload() => Restore();
    public override void Unload() => Restore();
}
