using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop
{
    public static class AppPaths
    {
        public static string? BundledFfmpegFolder
        {
            get
            {
                var folder = Path.Combine(AppContext.BaseDirectory, "ffmpeg");
                return Directory.Exists(folder) ? folder : null;
            }
        }
    }
}
