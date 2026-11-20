using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Domain.Projects
{
    public sealed record ClipTransform(double X = 0, double Y = 0, double Scale = 1)
    {
        public static ClipTransform Identity { get; } = new();

        public bool IsIdentity =>
            Math.Abs(X) < 1e-9 && Math.Abs(Y) < 1e-9 && Math.Abs(Scale - 1) < 1e-9;
    }

    public static class TransformLimits
    {
        public const double MaxOffset = 1;
        public const double MinScale = 0.1;
        public const double MaxScale = 4;
    }
}
