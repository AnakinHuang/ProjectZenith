// AQoL shared UI. Copyright (c) 2026 Yuesong Huang. See LICENSE.txt.
using System;
using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameInput;
using Terraria.GameContent.UI.Elements;
using Terraria.ModLoader.Config.UI;
using Terraria.UI;

namespace ProjectZenith.Common.UI;

// Same real pending member as the native range element, never a proxy config.
public abstract class NativeIntegerPrecisionElement : ConfigElement
{
    protected abstract UIElement CreateStepButton(bool plus);

    public override void OnBind()
    {
        base.OnBind();
        DrawLabel = false;
        Height.Set(66f, 0f);
        if (RangeAttribute?.Min is not int min || RangeAttribute.Max is not int max ||
            IncrementAttribute?.Increment is not int step || max <= min || step <= 0)
            throw new InvalidOperationException("Native integer precision requires an explicit valid range and increment.");
        int Read() => IntegerPrecisionPolicy.Normalize((int)GetObject(), min, max, step);
        void Write(int value)
        {
            if (!MemberInfo.CanWrite) return;
            int normalized = IntegerPrecisionPolicy.Normalize(value, min, max, step);
            if ((int)GetObject() != normalized) SetObject(normalized);
        }

        NativeIntegerPrecision.Attach(this, Read, Write, min, max, step, MemberInfo.CanWrite, CreateStepButton,
            Item is ZenithBalance && typeof(ZenithBalance).GetProperty(MemberInfo.Name)?.IsDefined(typeof(MillisecondsAttribute), false) == true);
        var slider = new IntegerSlider();
        slider.Bind(MemberInfo, Item, List, Index);
        slider.OnBind();
        slider.Top.Set(34f, 0f);
        slider.Height.Set(30f, 0f);
        slider.Width.Set(0f, 1f);
        Append(slider);
    }

    protected override void DrawSelf(SpriteBatch spriteBatch)
    {
        base.DrawSelf(spriteBatch);
        NativePrecisionLabel.Draw(spriteBatch, GetDimensions(), TextDisplayFunction(), MemberInfo.CanWrite, ReloadRequired && ValueChanged);
    }

    private sealed class IntegerSlider : PrimitiveRangeElement<int>
    {
        public override void OnBind()
        {
            base.OnBind();
            DrawLabel = false;
        }

        public override int NumberTicks => (Max - Min) / Increment + 1;
        public override float TickIncrement => (float)Increment / (Max - Min);
        protected override float Proportion
        {
            get => (GetValue() - Min) / (float)(Max - Min);
            set
            {
                if (float.IsFinite(value))
                    SetValue(IntegerPrecisionPolicy.Normalize((long)Math.Round(Min + Math.Clamp(value, 0f, 1f) * (Max - Min)), Min, Max, Increment));
            }
        }

        protected override int GetValue() => IntegerPrecisionPolicy.Normalize(base.GetValue(), Min, Max, Increment);
        protected override void SetValue(object value)
        {
            if (MemberInfo.CanWrite && value is int number)
            {
                int normalized = IntegerPrecisionPolicy.Normalize(number, Min, Max, Increment);
                if ((int)GetObject() != normalized) base.SetValue(normalized);
            }
        }
    }
}

// Reused by integer members and opaque RGB byte channels; visual metrics
// match the MSL native editor, while each owner keeps its own StepButton.
internal static class NativeIntegerPrecision
{
    internal static void Attach(UIElement owner, Func<int> read, Action<int> write,
        int min, int max, int step, bool editable, Func<bool, UIElement> buttonFactory, bool duration)
    {
        var inputPanel = new UIPanel();
        inputPanel.SetPadding(0f);
        inputPanel.Left.Set(-116f, 1f);
        inputPanel.Top.Set(2f, 0f);
        inputPanel.Width.Set(72f, 0f);
        inputPanel.Height.Set(28f, 0f);
        owner.Append(inputPanel);
        var input = new PrecisionIntegerInput(read, write);
        // The complete visible 72x28 input panel is the hit target.
        input.Left.Set(0f, 0f);
        input.Top.Set(0f, 0f);
        input.Width.Set(0f, 1f);
        input.Height.Set(0f, 1f);
        input.IgnoresMouseInteraction = !editable;
        inputPanel.Append(input);

        AddStepButton(false, -1, -42f);
        AddStepButton(true, 1, -21f);
        void AddStepButton(bool plus, int direction, float left)
        {
            var button = buttonFactory(plus);
            button.SetPadding(0f);
            button.Left.Set(left, 1f);
            button.Top.Set(2f, 0f);
            button.Width.Set(19f, 0f);
            button.Height.Set(28f, 0f);
            button.IgnoresMouseInteraction = !editable;
            button.OnLeftClick += (_, _) =>
            {
                if (!editable) return;
                input.Commit();
                write(duration ? Duration.Step(read(), direction) : IntegerPrecisionPolicy.Step(read(), direction, min, max, step));
                input.Refresh();
            };
            owner.Append(button);
        }
    }
}

internal sealed class PrecisionIntegerInput : UIElement
{
    private readonly Func<int> getValue;
    private readonly Action<int> setValue;
    private string text;
    private bool focused;
    private int blinkCounter;

    internal PrecisionIntegerInput(Func<int> getValue, Action<int> setValue)
    {
        this.getValue = getValue;
        this.setValue = setValue;
        Refresh();
    }

    internal void Refresh() => text = getValue().ToString(CultureInfo.InvariantCulture);

    public override void LeftClick(UIMouseEvent evt)
    {
        base.LeftClick(evt);
        // Native ModConfig text fields own their local focus lifecycle.
        // The transient global override belongs to other UI contexts.
        if (IgnoresMouseInteraction || focused || !Main.hasFocus) return;
        Main.clrInput();
        Main.inputTextEnter = false;
        Main.inputTextEscape = false;
        focused = true;
        blinkCounter = 0;
        Refresh();
    }

    public override void Update(GameTime gameTime)
    {
        if (focused && (!Main.hasFocus || IgnoresMouseInteraction)) Cancel();
        if (focused && Main.mouseLeft && !ContainsPoint(new Vector2(Main.mouseX, Main.mouseY))) Commit();
        if (!focused) Refresh();
        base.Update(gameTime);
    }

    protected override void DrawSelf(SpriteBatch spriteBatch)
    {
        if (focused && (!Main.hasFocus || IgnoresMouseInteraction)) Cancel();
        if (focused)
        {
            PlayerInput.WritingText = true;
            Main.instance.HandleIME();
            string next = Main.GetInputText(text);
            if (next.Length <= 32 || next.Length < text.Length) text = next;
            if (Main.inputTextEscape)
            {
                Main.inputTextEscape = false;
                Cancel();
            }
            else if (Main.inputTextEnter)
            {
                Main.inputTextEnter = false;
                Commit();
            }
            blinkCounter++;
        }
        else Refresh();
        string display = text.Length > 6 ? text.Substring(text.Length - 6) : text;
        if (focused && (blinkCounter / 20) % 2 == 0) display += "|";
        var dimensions = GetDimensions();
        Utils.DrawBorderString(spriteBatch, display, new Vector2(dimensions.X + 5f, dimensions.Y + 4f), Color.White, 0.85f);
    }

    private void ReleaseFocus()
    {
        focused = false;
    }

    private void Cancel()
    {
        ReleaseFocus();
        Refresh();
    }

    public override void OnDeactivate()
    {
        Cancel();
        base.OnDeactivate();
    }

    internal void Commit()
    {
        if (!focused) return;
        ReleaseFocus();
        if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) ||
            int.TryParse(text, NumberStyles.Integer, CultureInfo.CurrentCulture, out value))
            setValue(value);
        Refresh();
    }
}
