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

        public static double CoverScale(int sourceWidth, int sourceHeight, int frameWidth, int frameHeight)
        {
            if (sourceWidth <= 0 || sourceHeight <= 0) return 1;

            var byWidth = (double)frameWidth / sourceWidth;
            var byHeight = (double)frameHeight / sourceHeight;
            return Math.Max(byWidth, byHeight) / Math.Min(byWidth, byHeight);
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
    }
}
