using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.Services
{
    internal static class HelpVideos
    {
        public static string? PathFor(string? name)
        {
            if (string.IsNullOrWhiteSpace(name)) return null;

            var file = Path.Combine(
                AppContext.BaseDirectory, "HelpVideos", Path.GetFileNameWithoutExtension(name) + ".mp4");

            return File.Exists(file) ? file : null;
        }
    }
}
