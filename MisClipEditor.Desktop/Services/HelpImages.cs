using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.Services
{
    internal static class HelpImages
    {
        public static IImage? TryLoad(string? fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName)) return null;

            try
            {
                var uri = new Uri($"avares://MisClipEditor.Desktop/Assets/Help/{fileName}");
                if (!AssetLoader.Exists(uri)) return null;

                using var stream = AssetLoader.Open(uri);
                return new Bitmap(stream);
            }
            catch
            {
                return null; 
            }
        }
    }
}
