using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.VisualTree;
using MisClipEditor.Desktop.ViewModels.Workspace.Timeline;

namespace MisClipEditor.Desktop.Views.Workspace.Timeline
{
    public partial class TimelineView : UserControl
    {
        private const double WheelStep = 48;

        public TimelineView()
        {
            InitializeComponent();

            TracksScroll.ScrollChanged += (_, _) => SyncScroll();
            TracksScroll.PointerPressed += OnTracksPointerPressed;

            HeadersScroll.AddHandler(PointerWheelChangedEvent, OnHeadersWheel, RoutingStrategies.Tunnel);
            RulerScroll.AddHandler(PointerWheelChangedEvent, OnRulerWheel, RoutingStrategies.Tunnel);
        }

        private void SyncScroll()
        {
            var offset = TracksScroll.Offset;
            RulerScroll.Offset = new Vector(offset.X, 0);
            HeadersScroll.Offset = new Vector(0, offset.Y);
        }

        private void ScrollBy(double dx, double dy)
        {
            var offset = TracksScroll.Offset;
            TracksScroll.Offset = new Vector(Math.Max(0, offset.X + dx), Math.Max(0, offset.Y + dy));
        }

        private void OnHeadersWheel(object? sender, PointerWheelEventArgs e)
        {
            ScrollBy(0, -e.Delta.Y * WheelStep);
            e.Handled = true;
        }

        private void OnRulerWheel(object? sender, PointerWheelEventArgs e)
        {
            ScrollBy(-e.Delta.Y * WheelStep, 0);
            e.Handled = true;
        }

        private void OnTracksPointerPressed(object? sender, PointerPressedEventArgs e)
        {
            if (e.Source is Visual source && source.FindAncestorOfType<ScrollBar>() is not null)
                return;

            if (DataContext is TimelineViewModel timeline)
                timeline.ClearSelectionCommand.Execute(null);
        }
    }
}