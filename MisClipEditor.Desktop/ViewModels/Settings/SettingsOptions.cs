using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using MisClipEditor.Application.Abstractions;
using MisClipEditor.Desktop.Services;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.ViewModels.Settings
{
    public sealed record AutosaveIntervalOption(int Seconds, string Title)
    {
        public override string ToString() => Title;
    }

    public sealed record ProxyModeOption(ProxyMode Mode, string Title)
    {
        public override string ToString() => Title;
    }

    public sealed record PreviewQualityOption(PreviewQuality Quality, string Title)
    {
        public override string ToString() => Title;
    }

    public sealed record ThemeOption(ThemeMode Mode, string Title)
    {
        public override string ToString() => Title;
    }

    public sealed partial class AccentOption(string title, string? hex, Color color) : ViewModelBase
    {
        public string Title { get; } = title;
        public string? Hex { get; } = hex;
        public IBrush Brush { get; } = new SolidColorBrush(color);

        [ObservableProperty]
        private bool _isSelected;
    }
}
