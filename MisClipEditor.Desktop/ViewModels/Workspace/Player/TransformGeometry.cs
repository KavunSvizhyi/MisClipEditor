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
    }
}
