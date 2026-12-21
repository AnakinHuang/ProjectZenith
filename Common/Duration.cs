using System;

namespace ProjectZenith.Common;

// The editor uses milliseconds. Saved presets and simulation stay in their
// original units so old character settings and multiplayer timing agree.
internal static class Duration
{
    internal static int Milliseconds(int frames) => (int)Math.Round(frames * 1000d / 60);
    internal static int Frames(int milliseconds) => (int)Math.Round(milliseconds * 60d / 1000);
    internal static int Step(int milliseconds, int direction) => Milliseconds(Frames(milliseconds) + direction);
}

[AttributeUsage(AttributeTargets.Property)]
internal sealed class MillisecondsAttribute : Attribute { }
