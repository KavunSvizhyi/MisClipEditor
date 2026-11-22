using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Avalonia.VisualTree;
using MisClipEditor.Desktop.ViewModels.Workspace.Timeline;

namespace MisClipEditor.Desktop.Views.Workspace.Timeline
{
    public partial class TrackHeaderView : UserControl
    {
        public TrackHeaderView()
        {
            InitializeComponent();

            DoubleTapped += OnDoubleTapped;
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

        private TrackViewModel? ViewModel => DataContext as TrackViewModel;

        private void OnDoubleTapped(object? sender, TappedEventArgs e)
        {
            if (e.Source is Visual source
                && (source.FindAncestorOfType<Button>(includeSelf: true) is not null
                    || source.FindAncestorOfType<TextBox>(includeSelf: true) is not null))
                return;

            ViewModel?.BeginRenameCommand.Execute(null);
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