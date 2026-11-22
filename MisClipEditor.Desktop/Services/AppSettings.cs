using MisClipEditor.Application.Abstractions;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.Services
{
    public enum ThemeMode { Dark, Light, System }

    public sealed record AppSettings
    {
        public ThemeMode Theme { get; init; } = ThemeMode.Dark;

        public string? AccentColor { get; init; }

        public string? FfmpegFolder { get; init; }

        public string? ExportFolder { get; init; }

        public ProxyMode ProxyMode { get; init; } = ProxyMode.Auto;
    }
}
