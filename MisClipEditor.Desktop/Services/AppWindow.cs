using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using AvaloniaApplication = Avalonia.Application;

namespace MisClipEditor.Desktop.Services
{
    internal static class AppWindow
    {
        public static Window? Main =>
            (AvaloniaApplication.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;
    }
}
