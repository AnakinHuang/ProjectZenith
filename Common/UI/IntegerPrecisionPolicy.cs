// AQoL shared UI. Copyright (c) 2026 Yuesong Huang. See LICENSE.txt.
using System;

namespace ProjectZenith.Common.UI;

// Only explicitly declared, finite integral native ranges use this editor.
internal static class IntegerPrecisionPolicy
{
    internal static int Normalize(long value, int min, int max, int step)
    {
        if (max <= min || step <= 0) throw new ArgumentOutOfRangeException(nameof(step));
        if (value <= min) return min;
        if (value >= max) return max;
        long offset = value - min;
        long steps = (offset + step / 2L) / step;
        return (int)Math.Clamp((long)min + steps * step, min, max);
    }

    internal static int Step(int value, int direction, int min, int max, int step) =>
        Normalize((long)value + (long)direction * step, min, max, step);
}
