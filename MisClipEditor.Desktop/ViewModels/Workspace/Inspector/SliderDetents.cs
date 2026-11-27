using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.ViewModels.Workspace.Inspector
{
    internal static class SliderDetents
    {
        public static readonly double[] Offset = [-100, -50, 0, 50, 100];
        public static readonly double[] Scale = [25, 50, 100, 150, 200, 300, 400];
        public static readonly double[] Speed = [25, 50, 100, 150, 200, 300, 400];
        public static readonly double[] Rotation = [-180, -135, -90, -45, 0, 45, 90, 135, 180];
        public static readonly double[] Opacity = [0, 25, 50, 75, 100];
        public static readonly double[] Crop = [0, 25, 50, 75];
        public static readonly double[] Volume = [0, 50, 100, 200, 300, 400];
        public static readonly double[] Seconds = [0.5, 1, 2, 3, 4];
        public static readonly double[] Brightness = [-100, -50, 0, 50, 100];
        public static readonly double[] Contrast = [0, 50, 100, 150, 200];
        public static readonly double[] Saturation = [0, 100, 200, 300];
        public static readonly double[] CanvasWidth = [320, 640, 1280, 1920, 2560, 3840];
        public static readonly double[] CanvasHeight = [180, 360, 720, 1080, 1440, 2160];
        public static readonly double[] FontSize = [24, 48, 96, 180, 300, 600];
        public static readonly double[] StrokeWidth = [0, 4, 8, 16, 32, 64];
        public static readonly double[] CornerRadius = [0, 16, 32, 64, 128, 256, 512];
    }
}
