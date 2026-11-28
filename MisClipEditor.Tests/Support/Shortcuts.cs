using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace MisClipEditor.Tests.Support
{
    public static class Shortcuts
    {
        public static TimeSpan S(double seconds) => TimeSpan.FromSeconds(seconds);

        public static Keyframe Key(
            double seconds, double x = 0, double y = 0, double scale = 1, double rotation = 0, double opacity = 1,
            Easing easing = Easing.Linear) =>
            new(S(seconds), x, y, scale, rotation, opacity, easing);
    }
}
