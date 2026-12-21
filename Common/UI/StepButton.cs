// AQoL shared UI. Copyright (c) 2026 Yuesong Huang. See LICENSE.txt.
using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria.GameContent;
using Terraria.ModLoader.UI;

namespace ProjectZenith.Common.UI;

// Font-independent, centered +/- marks. Same pixel drawing principle as ResizeGrip.
internal sealed class StepButton : UIAutoScaleTextTextPanel<string>
{
    private readonly bool plus;
    internal StepButton(bool plus) : base("", 1f) => this.plus = plus;

    protected override void DrawSelf(SpriteBatch spriteBatch)
    {
        BackgroundColor = IsMouseHovering ? new Color(50, 105, 126) : new Color(40, 68, 88);
        base.DrawSelf(spriteBatch);
        Rectangle r = GetDimensions().ToRectangle();
        int length = Math.Min(10, Math.Min(r.Width, r.Height) - 8);
        if (length < 4)
            return;
        const int thickness = 2;
        var pixel = TextureAssets.MagicPixel.Value;
        Color color = IsMouseHovering ? new Color(255, 222, 151) : Color.White;
        Rectangle horizontal = new(r.Center.X - length / 2, r.Center.Y - thickness / 2, length, thickness);
        Rectangle vertical = new(r.Center.X - thickness / 2, r.Center.Y - length / 2, thickness, length);

        // Draw the complete one-pixel dark outline before the fill, just
        // like native outlined text. No inner seam in the plus intersection.
        Rectangle outline = horizontal;
        outline.Inflate(1, 1);
        spriteBatch.Draw(pixel, outline, Color.Black);
        if (plus)
        {
            outline = vertical;
            outline.Inflate(1, 1);
            spriteBatch.Draw(pixel, outline, Color.Black);
        }
        spriteBatch.Draw(pixel, horizontal, color);
        if (plus)
            spriteBatch.Draw(pixel, vertical, color);
    }
}
