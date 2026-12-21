// AQoL shared UI. Copyright (c) 2026 Yuesong Huang. See LICENSE.txt.
using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria.GameContent;
using Terraria.Localization;
using Terraria.UI;
using Terraria.UI.Chat;

namespace ProjectZenith.Common.UI;

// Preserve the native rich label and reload marker, but fit the actual font
// to the space left of the 116px precision-input/button cluster.
internal static class NativePrecisionLabel
{
    internal static void Draw(SpriteBatch batch, CalculatedStyle bounds, string label, bool canWrite, bool reloadChanged)
    {
        float width = bounds.Width - 128f;
        if (width <= 2f || string.IsNullOrEmpty(label)) return;
        if (reloadChanged)
            label += " - [c/FF0000:" + Language.GetTextValue("tModLoader.ModReloadRequired") + "]";
        var font = FontAssets.ItemStack.Value;
        float measured = ChatManager.GetStringSize(font, label, Vector2.One, -1f).X;
        if (!float.IsFinite(measured) || measured <= 0f) return;
        float scale = Math.Min(0.8f, (width - 2f) / measured);
        ChatManager.DrawColorCodedStringWithShadow(batch, font, label,
            new Vector2(bounds.X + 8f, bounds.Y + 8f), canWrite ? Color.White : Color.Gray,
            0f, Vector2.Zero, new Vector2(scale), -1f, 2f);
    }
}
