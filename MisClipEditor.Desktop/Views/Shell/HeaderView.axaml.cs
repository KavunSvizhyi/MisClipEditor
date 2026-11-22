using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using MisClipEditor.Desktop.ViewModels.Shell;

namespace MisClipEditor.Desktop.Views.Shell
{
    public partial class HeaderView : UserControl
    {
        public HeaderView()
        {
            InitializeComponent();

            DragZone.PointerPressed += OnDragZonePointerPressed;
            DragZone.DoubleTapped += OnDragZoneDoubleTapped;

            RenameBox.KeyDown += OnRenameKeyDown;
            RenameBox.LostFocus += (_, _) => ViewModel?.CommitRenameCommand.Execute(null);
            RenameBox.PropertyChanged += (_, e) =>
            {
                if (e.Property != IsVisibleProperty || !RenameBox.IsVisible) return;

                Dispatcher.UIThread.Post(() =>
                {
                    RenameBox.Focus();
                    RenameBox.SelectAll();
                }, DispatcherPriority.Loaded);
            };
        }

        private HeaderViewModel? ViewModel => DataContext as HeaderViewModel;

        private bool IsOverName(object? source) =>
            source is Visual visual
            && (ReferenceEquals(visual, ProjectNameHost) || ProjectNameHost.IsVisualAncestorOf(visual));

        private void OnDragZonePointerPressed(object? sender, PointerPressedEventArgs e)
        {
            if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
            if (TopLevel.GetTopLevel(this) is not Window window) return;

            if (e.ClickCount >= 2 && IsOverName(e.Source))
            {
                ViewModel?.BeginRenameCommand.Execute(null);
                e.Handled = true;
                return;
            }

            window.BeginMoveDrag(e);
        }

        private void OnDragZoneDoubleTapped(object? sender, TappedEventArgs e)
        {
            if (IsOverName(e.Source)) return;
            if (TopLevel.GetTopLevel(this) is not Window window) return;

            window.WindowState = window.WindowState == WindowState.Maximized
                ? WindowState.Normal
                : WindowState.Maximized;
        }

        private void OnRenameKeyDown(object? sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                ViewModel?.CommitRenameCommand.Execute(null);
                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                ViewModel?.CancelRenameCommand.Execute(null);
                e.Handled = true;
            }
        }
    }
}