using AvaloniaApplication = Avalonia.Application;

namespace MisClipEditor.Desktop.Views
{
    internal static class ThemeResources
    {
        public static double Metric(string key, double fallback) =>
            AvaloniaApplication.Current is { } app &&
            app.TryGetResource(key, null, out var value) &&
            value is double number
                ? number
                : fallback;
    }
}
