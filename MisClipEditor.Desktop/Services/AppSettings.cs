using MisClipEditor.Application.Abstractions;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.Services
{
    public enum ThemeMode { Dark, Light, System }

    public enum PreviewQuality { Standard, High, Maximum }

    public static class PreviewQualityExtensions
    {
        public static int StillWidth(this PreviewQuality quality) => quality switch
        {
            PreviewQuality.Standard => 640,
            PreviewQuality.Maximum => 1920,
            _ => 1280
        };

        public static int PlaybackWidth(this PreviewQuality quality) => quality switch
        {
            PreviewQuality.Standard => 640,
            PreviewQuality.Maximum => 1280,
            _ => 960
        };
    }

    public sealed record AppSettings
    {
        public ThemeMode Theme { get; init; } = ThemeMode.Dark;

        public string? AccentColor { get; init; }

        public string? FfmpegFolder { get; init; }

        public string? ExportFolder { get; init; }

        public ProxyMode ProxyMode { get; init; } = ProxyMode.Auto;

        public PreviewQuality PreviewQuality { get; init; } = PreviewQuality.High;

        public bool AutosaveEnabled { get; init; } = true;

        public int AutosaveIntervalSeconds { get; init; } = 15;
    }
}
