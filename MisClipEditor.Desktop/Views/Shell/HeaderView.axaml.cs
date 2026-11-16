using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Markup.Xaml;

namespace MisClipEditor.Desktop.Views.Shell
{
    public partial class HeaderView : UserControl
    {
        public HeaderView()
        {
            InitializeComponent();
            DragZone.PointerPressed += OnDragZonePointerPressed;
            DragZone.DoubleTapped += OnDragZoneDoubleTapped;
        }

        private void OnDragZonePointerPressed(object? sender, PointerPressedEventArgs e)
        {
            if (TopLevel.GetTopLevel(this) is Window window &&
                e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            {
                window.BeginMoveDrag(e);
            }
        }

        private void OnDragZoneDoubleTapped(object? sender, TappedEventArgs e)
        {
            if (TopLevel.GetTopLevel(this) is not Window window) return;

            window.WindowState = window.WindowState == WindowState.Maximized
                ? WindowState.Normal
                : WindowState.Maximized;
        }
    }
}