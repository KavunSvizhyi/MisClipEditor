using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Domain.Projects
{
    public enum Easing { Linear, EaseIn, EaseOut, EaseInOut, Hold }

    public sealed record ClipTransform(
        double X = 0, double Y = 0, double Scale = 1, double Rotation = 0, double Opacity = 1,
        double CropLeft = 0, double CropTop = 0, double CropRight = 0, double CropBottom = 0,
        bool FlipHorizontal = false, bool FlipVertical = false)
    {
        public static ClipTransform Identity { get; } = new();

        public bool HasCrop =>
            CropLeft > 1e-9 || CropTop > 1e-9 || CropRight > 1e-9 || CropBottom > 1e-9;

        public bool IsIdentity =>
            Math.Abs(X) < 1e-9 && Math.Abs(Y) < 1e-9 && Math.Abs(Scale - 1) < 1e-9
            && Math.Abs(Rotation) < 1e-9 && Math.Abs(Opacity - 1) < 1e-9 && !HasCrop
            && !FlipHorizontal && !FlipVertical;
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

    public sealed record Keyframe(
    TimeSpan Time, double X, double Y, double Scale, double Rotation, double Opacity,
    Easing Easing = Easing.Linear)
    {
        public static Keyframe From(TimeSpan time, ClipTransform pose, Easing easing = Easing.Linear) =>
            new(time, pose.X, pose.Y, pose.Scale, pose.Rotation, pose.Opacity, easing);

        public ClipTransform ApplyTo(ClipTransform fixedPart) =>
            fixedPart with { X = X, Y = Y, Scale = Scale, Rotation = Rotation, Opacity = Opacity };
    }

    public static class KeyframeMath
    {
        public static ClipTransform Evaluate(ClipTransform fixedPart, IReadOnlyList<Keyframe> keys, TimeSpan time)
        {
            if (keys.Count == 0) return fixedPart;
            if (time <= keys[0].Time) return keys[0].ApplyTo(fixedPart);

            for (var i = 0; i + 1 < keys.Count; i++)
            {
                var a = keys[i];
                var b = keys[i + 1];
                if (time >= b.Time) continue;

                var linear = (time - a.Time).TotalSeconds / (b.Time - a.Time).TotalSeconds;
                var p = Ease(a.Easing, linear);

                return fixedPart with
                {
                    X = Lerp(a.X, b.X, p),
                    Y = Lerp(a.Y, b.Y, p),
                    Scale = Lerp(a.Scale, b.Scale, p),
                    Rotation = Lerp(a.Rotation, b.Rotation, p),
                    Opacity = Lerp(a.Opacity, b.Opacity, p)
                };
            }

            return keys[^1].ApplyTo(fixedPart);
        }

        public static double Ease(Easing easing, double p) => easing switch
        {
            Easing.EaseIn => 1 - Math.Cos(Math.PI / 2 * p),
            Easing.EaseOut => Math.Sin(Math.PI / 2 * p),
            Easing.EaseInOut => 0.5 - 0.5 * Math.Cos(Math.PI * p),
            Easing.Hold => 0,
            _ => p
        };

        private static double Lerp(double a, double b, double p) => a + (b - a) * p;
    }
}
