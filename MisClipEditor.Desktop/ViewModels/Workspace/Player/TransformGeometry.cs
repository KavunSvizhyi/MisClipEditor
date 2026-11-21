using MisClipEditor.Domain.Projects;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.ViewModels.Workspace.Player
{
    internal static class TransformGeometry
    {
        public static (double Width, double Height) BoxSize(
            int sourceWidth, int sourceHeight, int frameWidth, int frameHeight, double scale)
        {
            if (sourceWidth <= 0 || sourceHeight <= 0) return (scale, scale);

            var fit = Math.Min((double)frameWidth / sourceWidth, (double)frameHeight / sourceHeight);
            return (sourceWidth * fit * scale / frameWidth, sourceHeight * fit * scale / frameHeight);
        }

        public static (double Width, double Height) VisibleSize(
            int sourceWidth, int sourceHeight, int frameWidth, int frameHeight, ClipTransform t)
        {
            var (width, height) = BoxSize(sourceWidth, sourceHeight, frameWidth, frameHeight, t.Scale);
            return (width * (1 - t.CropLeft - t.CropRight), height * (1 - t.CropTop - t.CropBottom));
        }

        public static double CoverScale(
            int sourceWidth, int sourceHeight, int frameWidth, int frameHeight, ClipTransform t)
        {
            var (width, height) = VisibleSize(sourceWidth, sourceHeight, frameWidth, frameHeight, t with { Scale = 1 });
            if (width <= 1e-6 || height <= 1e-6) return 1;

            return Math.Max(1 / width, 1 / height);
        }

        public static bool Contains(
            double fx, double fy, double x, double y, double boxWidth, double boxHeight,
            double rotationDegrees, int frameWidth, int frameHeight)
        {
            var dx = (fx - 0.5 - x) * frameWidth;
            var dy = (fy - 0.5 - y) * frameHeight;

            var (sin, cos) = Math.SinCos(rotationDegrees * Math.PI / 180);
            var localX = dx * cos + dy * sin;
            var localY = -dx * sin + dy * cos;

            return Math.Abs(localX) <= boxWidth * frameWidth / 2
                   && Math.Abs(localY) <= boxHeight * frameHeight / 2;
        }

        public static (double Dx, double Dy) CropShift(
            int frameWidth, int frameHeight, double fullWidth, double fullHeight, ClipTransform from, ClipTransform to)
        {
            var width = fullWidth * frameWidth * from.Scale;  
            var height = fullHeight * frameHeight * from.Scale;

            var localX = ((to.CropLeft - from.CropLeft) - (to.CropRight - from.CropRight)) * width / 2;
            var localY = ((to.CropTop - from.CropTop) - (to.CropBottom - from.CropBottom)) * height / 2;

            var (sin, cos) = Math.SinCos(from.Rotation * Math.PI / 180);
            return ((localX * cos - localY * sin) / frameWidth, (localX * sin + localY * cos) / frameHeight);
        }
    }
}
