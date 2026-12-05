using MisClipEditor.Desktop.Services.Contracts;
using Avalonia.Media;
using Avalonia.Styling;
using AvaloniaApplication = Avalonia.Application;

namespace MisClipEditor.Desktop.Services
{
    public sealed class ThemeService(ISettingsService settings) : IThemeService
    {
        private static readonly string[] AccentKeys =
        [
            "ColorAccent", "ColorAccentHover", "ColorAccentPressed",
            "SystemAccentColor",
            "SystemAccentColorLight1", "SystemAccentColorLight2", "SystemAccentColorLight3",
            "SystemAccentColorDark1", "SystemAccentColorDark2", "SystemAccentColorDark3"
        ];

        private bool _subscribed;

        public void Apply()
        {
            if (!_subscribed)
            {
                _subscribed = true;
                settings.Changed += Apply;
            }

            if (AvaloniaApplication.Current is not { } app) return;

            var current = settings.Current;

            app.RequestedThemeVariant = current.Theme switch
            {
                ThemeMode.Light => ThemeVariant.Light,
                ThemeMode.System => ThemeVariant.Default,
                _ => ThemeVariant.Dark
            };

            ApplyAccent(app, current.AccentColor);
        }

        private static void ApplyAccent(AvaloniaApplication app, string? hex)
        {
            if (hex is null || !Color.TryParse(hex, out var accent))
            {
                foreach (var key in AccentKeys)
                    app.Resources.Remove(key);

                return;
            }

            void Set(string key, Color color) => app.Resources[key] = color;

            Set("ColorAccent", accent);
            Set("ColorAccentHover", Mix(accent, Colors.White, 0.18));
            Set("ColorAccentPressed", Mix(accent, Colors.Black, 0.18));

            Set("SystemAccentColor", accent);
            Set("SystemAccentColorLight1", Mix(accent, Colors.White, 0.2));
            Set("SystemAccentColorLight2", Mix(accent, Colors.White, 0.4));
            Set("SystemAccentColorLight3", Mix(accent, Colors.White, 0.6));
            Set("SystemAccentColorDark1", Mix(accent, Colors.Black, 0.15));
            Set("SystemAccentColorDark2", Mix(accent, Colors.Black, 0.3));
            Set("SystemAccentColorDark3", Mix(accent, Colors.Black, 0.45));
        }

        private static Color Mix(Color from, Color to, double amount)
        {
            return Color.FromRgb(
                (byte)Math.Round(from.R + (to.R - from.R) * amount),
                (byte)Math.Round(from.G + (to.G - from.G) * amount),
                (byte)Math.Round(from.B + (to.B - from.B) * amount));
        } 
    }
}
