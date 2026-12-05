namespace MisClipEditor.Domain.Effects
{
    public abstract record ClipEffect;

    public sealed record ColorAdjustEffect(
        double Brightness = 0,   // [-1; 1]
        double Contrast = 1,     // [0; 2]
        double Saturation = 1    // [0; 3]
    ) : ClipEffect;

    public sealed record FadeInEffect(TimeSpan Duration) : ClipEffect;

    public sealed record FadeOutEffect(TimeSpan Duration) : ClipEffect;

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
