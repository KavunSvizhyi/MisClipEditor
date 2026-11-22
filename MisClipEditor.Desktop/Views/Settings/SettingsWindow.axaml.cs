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

            KeyDown += (_, e) =>
            {
                if (e.Key == Key.Escape) Close();
            };
        }

        private void OnCloseClick(object? sender, RoutedEventArgs e) => Close();
    }
}