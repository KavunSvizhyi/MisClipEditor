using MisClipEditor.Application.Abstractions;
using MisClipEditor.Domain.Media;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Application.Tests.Data
{
    internal static class TestData
    {
        public static TimeSpan S(double seconds) => TimeSpan.FromSeconds(seconds);

        public static MediaAsset VideoAsset(double seconds = 10, string path = @"C:\v.mp4") =>
            new(path, MediaKind.Video, S(seconds), 1920, 1080, 30, hasAudio: true);

        public static MediaInfo VideoInfo(double seconds = 10) =>
            new(MediaKind.Video, S(seconds), 1920, 1080, 30, HasAudio: true);
    }
}
