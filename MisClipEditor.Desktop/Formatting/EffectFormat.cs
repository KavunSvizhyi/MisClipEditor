using MisClipEditor.Domain.Effects;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.Formatting
{
    public static class EffectFormat
    {
        public static string Name(ClipEffect effect) => effect switch
        {
            FadeInEffect => "Поява",
            FadeOutEffect => "Зникнення",
            ColorAdjustEffect => "Корекція кольору",
            _ => effect.GetType().Name
        };

        public static string Details(ClipEffect effect) => effect switch
        {
            FadeInEffect f => $"{Seconds(f.Duration)} с",
            FadeOutEffect f => $"{Seconds(f.Duration)} с",
            ColorAdjustEffect c => ColorDetails(c),
            _ => string.Empty
        };

        private static string Seconds(TimeSpan time) => time.TotalSeconds.ToString("0.##");

        private static string ColorDetails(ColorAdjustEffect c)
        {
            var parts = new List<string>();
            if (Math.Abs(c.Brightness) > 1e-9) parts.Add($"Яскравість {c.Brightness:+0.##;-0.##}");
            if (Math.Abs(c.Contrast - 1) > 1e-9) parts.Add($"Контраст ×{c.Contrast:0.##}");
            if (Math.Abs(c.Saturation - 1) > 1e-9) parts.Add($"Насиченість ×{c.Saturation:0.##}");

            return parts.Count == 0 ? "Без змін" : string.Join(" · ", parts);
        }
    }
}
