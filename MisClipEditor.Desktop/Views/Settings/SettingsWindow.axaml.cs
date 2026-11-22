using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace MisClipEditor.Desktop.Views.Settings
{
    public partial class SettingsWindow : Window
    {
        public SettingsWindow()
        {
            InitializeComponent();

            Opened += (_, _) =>
            {
                if (Screens.ScreenFromWindow(this) is { } screen)
                    MaxHeight = Math.Max(400, screen.WorkingArea.Height / screen.Scaling - 40);
            };

            KeyDown += (_, e) =>
            {
                if (e.Key == Key.Escape) Close();
            };
        }

        private void OnCloseClick(object? sender, RoutedEventArgs e) => Close();
    }
}