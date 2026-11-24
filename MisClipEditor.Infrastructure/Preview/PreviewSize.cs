using MisClipEditor.Domain.Projects;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Infrastructure.Preview
{
    internal readonly record struct PreviewSize(int Width, int Height)
    {
        public int FrameBytes => Width * Height * 4;

        public static PreviewSize For(ProjectSettings settings, int width)
        {
            var w = Math.Max(2, Math.Min(width, settings.Width) & ~1);
            var h = Math.Max(2, (int)Math.Round(w * (double)settings.Height / settings.Width) & ~1);
            return new PreviewSize(w, h);
        }
    }
}
