namespace MisClipEditor.Domain.Projects
{
    public enum Easing { Linear, EaseIn, EaseOut, EaseInOut, Hold }

    public sealed record ClipTransform(
        double X = 0, double Y = 0, 
        double Scale = 1, 
        double Rotation = 0, 
        double Opacity = 1,
        double CropLeft = 0, double CropTop = 0, double CropRight = 0, double CropBottom = 0,
        bool FlipHorizontal = false, bool FlipVertical = false)
    {
        public static ClipTransform Identity { get; } = new();

        public bool HasCrop =>
            CropLeft > 1e-9 || CropTop > 1e-9 || CropRight > 1e-9 || CropBottom > 1e-9;

        public bool IsIdentity =>
            Math.Abs(X) < 1e-9 && Math.Abs(Y) < 1e-9 
            && Math.Abs(Scale - 1) < 1e-9
            && Math.Abs(Rotation) < 1e-9 
            && Math.Abs(Opacity - 1) < 1e-9 
            && !HasCrop
            && !FlipHorizontal 
            && !FlipVertical;
    }

    public static class TransformLimits
    {
        public const double MaxOffset = 1;
        public const double MinScale = 0.1;
        public const double MaxScale = 4;
        public const double MaxRotation = 180;
        public const double MinOpacity = 0;
        public const double MaxOpacity = 1;
        public const double MaxCrop = 0.9;
        public const int MaxKeyframes = 30;
        public static readonly TimeSpan MaxKeyframeTime = TimeSpan.FromHours(24);
    }
}
