using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Domain.Effects
{
    public static class EffectLimits
    {
        public static readonly TimeSpan MaxFade = TimeSpan.FromSeconds(4);

        public const double MinBrightness = -1;
        public const double MaxBrightness = 1;
        public const double MinContrast = 0;
        public const double MaxContrast = 2;
        public const double MinSaturation = 0;
        public const double MaxSaturation = 3;
    }
}
