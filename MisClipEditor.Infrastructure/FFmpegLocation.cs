using FFMpegCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Infrastructure
{
    internal static class FFmpegLocation
    {
        public static string? Folder { get; private set; }

        public static void Apply(string? folder)
        {
            Folder = string.IsNullOrWhiteSpace(folder) ? null : folder;
            GlobalFFOptions.Configure(new FFOptions { BinaryFolder = Folder ?? string.Empty });
        }

        public static string Executable(string tool) => Executable(tool, Folder);

        public static string Executable(string tool, string? folder)
        {
            var name = OperatingSystem.IsWindows() ? tool + ".exe" : tool;
            return string.IsNullOrWhiteSpace(folder) ? name : Path.Combine(folder, name);
        }
    }
}
