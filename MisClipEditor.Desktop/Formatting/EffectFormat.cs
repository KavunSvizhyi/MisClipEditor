using MisClipEditor.Domain.Effects;

namespace MisClipEditor.Desktop.Formatting
{
    public static class EffectFormat
    {
        public static string Name(ClipEffect effect)
        {
            return effect switch
            {
                FadeInEffect => "Fade In",
                FadeOutEffect => "Fade Out",
                ColorAdjustEffect => "Color Adjustment",
                _ => effect.GetType().Name
            };
        }

        public static string Details(ClipEffect effect)
        {
            return effect switch
            {
                FadeInEffect f => $"{Seconds(f.Duration)} s",
                FadeOutEffect f => $"{Seconds(f.Duration)} s",
                ColorAdjustEffect c => ColorDetails(c),
                _ => string.Empty
            };
        }

        private static string Seconds(TimeSpan time) => time.TotalSeconds.ToString("0.##");

        private static string ColorDetails(ColorAdjustEffect c)
        {
            var parts = new List<string>();

            if (Math.Abs(c.Brightness) > 1e-9) 
                parts.Add($"Brightness {c.Brightness:+0.##;-0.##}");
            if (Math.Abs(c.Contrast - 1) > 1e-9) 
                parts.Add($"Contrast ×{c.Contrast:0.##}");
            if (Math.Abs(c.Saturation - 1) > 1e-9) 
                parts.Add($"Saturation ×{c.Saturation:0.##}");

            return parts.Count == 0 ? "No changes" : string.Join(" · ", parts);
        }
    }
}
