using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;

namespace MisClipEditor.Desktop.Views.Shell
{
    public partial class WindowControlButtons : UserControl
    {
        private Window? _window;

        public WindowControlButtons() => InitializeComponent();

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);

            _window = TopLevel.GetTopLevel(this) as Window;
            if (_window is null) return;

            _window.PropertyChanged += OnWindowPropertyChanged;
            UpdateMaximizeIcon();
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            if (_window is not null)
                _window.PropertyChanged -= OnWindowPropertyChanged;

            _window = null;
            base.OnDetachedFromVisualTree(e);
        }

        private void OnWindowPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == Window.WindowStateProperty)
                UpdateMaximizeIcon();
        }

        private void UpdateMaximizeIcon()
        {
            var maximized = _window?.WindowState == WindowState.Maximized;
            MaximizeIcon.IsVisible = !maximized;
            RestoreIcon.IsVisible = maximized;
            ToolTip.SetTip(MaximizeButton, maximized ? "Recover" : "Maximize");
        }

        private void OnMinimizeClick(object? sender, RoutedEventArgs e)
        {
            if (_window is not null) _window.WindowState = WindowState.Minimized;
        }

        private void OnMaximizeClick(object? sender, RoutedEventArgs e)
        {
            if (_window is null) return;
            _window.WindowState = _window.WindowState == WindowState.Maximized
                ? WindowState.Normal
                : WindowState.Maximized;
        }

        private void OnCloseClick(object? sender, RoutedEventArgs e) => _window?.Close();
    }
}