using MisClipEditor.Domain.Media;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Domain.Tests.Data
{
    internal static class TestData
    {
        public static TimeSpan S(double seconds) => TimeSpan.FromSeconds(seconds);

        public static MediaAsset VideoAsset(
            double seconds = 10, bool hasAudio = true, string path = @"C:\v.mp4") =>
            new(path, MediaKind.Video, S(seconds), 1920, 1080, 30, hasAudio);

        public static MediaAsset AudioAsset(double seconds = 10, string path = @"C:\a.mp3") =>
            new(path, MediaKind.Audio, S(seconds), 0, 0, 0, hasAudio: true);
    }
}
