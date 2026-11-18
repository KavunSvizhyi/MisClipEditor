using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using MisClipEditor.Desktop.ViewModels.Workspace.Timeline;

namespace MisClipEditor.Desktop.Views.Workspace.Timeline
{
    public partial class TimelineView : UserControl
    {
        private enum DragMode { None, Move, TrimStart, TrimEnd }

        private const double WheelStep = 48;

        private DragMode _mode;
        private ClipViewModel? _clip;
        private ClipPreview? _preview;
        private Point _pressPoint;
        private double _grabSeconds;   
        private bool _dragging;

        private ClipPreview? _dropPreview;

        public TimelineView()
        {
            InitializeComponent();

            TracksScroll.ScrollChanged += (_, _) => SyncScroll();
            
            TracksScroll.AddHandler(PointerPressedEvent, OnTracksPointerPressed, RoutingStrategies.Tunnel);
            TracksScroll.AddHandler(PointerWheelChangedEvent, OnTracksWheel, RoutingStrategies.Tunnel);
            TracksScroll.PointerMoved += OnTracksPointerMoved;
            TracksScroll.PointerReleased += OnTracksPointerReleased;
            TracksScroll.PointerCaptureLost += (_, _) =>
            {
                if (_mode != DragMode.None) EndDrag();
            };

            HeadersScroll.AddHandler(PointerWheelChangedEvent, OnHeadersWheel, RoutingStrategies.Tunnel);
            RulerScroll.AddHandler(PointerWheelChangedEvent, OnRulerWheel, RoutingStrategies.Tunnel);
        }

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            AssetDragHub.Moved += OnAssetMoved;
            AssetDragHub.Dropped += OnAssetDropped;
            AssetDragHub.Cancelled += OnAssetCancelled;
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            AssetDragHub.Moved -= OnAssetMoved;
            AssetDragHub.Dropped -= OnAssetDropped;
            AssetDragHub.Cancelled -= OnAssetCancelled;
            base.OnDetachedFromVisualTree(e);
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

        private void OnTracksWheel(object? sender, PointerWheelEventArgs e)
        {
            if ((e.Source as Visual)?.FindAncestorOfType<ScrollBar>(includeSelf: true) is not null) return;
            if (DataContext is not TimelineViewModel timeline) return;

            e.Handled = true;

            if (_mode != DragMode.None || AssetDragHub.Asset is not null) return;

            if (e.KeyModifiers.HasFlag(KeyModifiers.Shift) || Math.Abs(e.Delta.X) > Math.Abs(e.Delta.Y))
            {
                var delta = e.Delta.X != 0 ? e.Delta.X : e.Delta.Y;
                ScrollBy(-delta * WheelStep, 0);
                return;
            }

            if (e.Delta.Y == 0) return;

            var viewportX = e.GetPosition(TracksScroll).X;
            var seconds = (TracksScroll.Offset.X + viewportX) / timeline.PixelsPerSecond;

            if (!timeline.ZoomBySteps(Math.Clamp(e.Delta.Y, -3, 3))) return;

            TracksScroll.UpdateLayout();

            var offsetX = Math.Max(0, seconds * timeline.PixelsPerSecond - viewportX);
            TracksScroll.Offset = new Vector(offsetX, TracksScroll.Offset.Y);
        }

        private void OnTracksPointerPressed(object? sender, PointerPressedEventArgs e)
        {
            var source = e.Source as Visual;

            if (source?.FindAncestorOfType<ScrollBar>(includeSelf: true) is not null) return;
            if (!e.GetCurrentPoint(TracksContent).Properties.IsLeftButtonPressed) return;
            if (DataContext is not TimelineViewModel timeline) return;

            Focus();

            var clipView = source?.FindAncestorOfType<ClipView>(includeSelf: true);
            if (clipView?.DataContext is not ClipViewModel clip)
            {
                timeline.ClearSelectionCommand.Execute(null);
                return;
            }

            timeline.SelectClip(clip);
            e.Handled = true;

            if (!timeline.CanEdit(clip)) return;

            _mode = ModeFor(e);
            _clip = clip;
            _preview = null;
            _dragging = false;
            _pressPoint = e.GetPosition(TracksContent);
            _grabSeconds = _pressPoint.X / timeline.PixelsPerSecond - clip.Start.TotalSeconds;

            e.Pointer.Capture(TracksScroll);
        }

        private static DragMode ModeFor(PointerPressedEventArgs e)
        {
            if (e.Source is StyledElement element)
            {
                if (element.Classes.Contains("trim-left")) return DragMode.TrimStart;
                if (element.Classes.Contains("trim-right")) return DragMode.TrimEnd;
            }

            return DragMode.Move;
        }

        private void OnTracksPointerMoved(object? sender, PointerEventArgs e)
        {
            if (_mode == DragMode.None || _clip is null || DataContext is not TimelineViewModel timeline)
                return;

            var point = e.GetPosition(TracksContent);

            if (!_dragging)
            {
                var threshold = ThemeResources.Metric("DragThreshold", 4);
                if (Math.Abs(point.X - _pressPoint.X) < threshold &&
                    Math.Abs(point.Y - _pressPoint.Y) < threshold)
                    return;

                _dragging = true;
                _clip.IsDragging = true;
            }

            var snap = !e.KeyModifiers.HasFlag(KeyModifiers.Alt);
            var pointerTime = Time(point.X / timeline.PixelsPerSecond);

            _preview = _mode switch
            {
                DragMode.Move => timeline.PreviewMove(
                    _clip, Time(point.X / timeline.PixelsPerSecond - _grabSeconds), TrackIndexAt(point.Y), snap),
                DragMode.TrimStart => timeline.PreviewTrimStart(_clip, pointerTime, snap),
                _ => timeline.PreviewTrimEnd(_clip, pointerTime, snap)
            };

            ShowGhost(_preview, timeline.PixelsPerSecond);
        }

        private async void OnTracksPointerReleased(object? sender, PointerReleasedEventArgs e)
        {
            if (_mode == DragMode.None || _clip is null) return;

            var (mode, clip, preview, wasDragging) = (_mode, _clip, _preview, _dragging);
            EndDrag();
            e.Pointer.Capture(null);

            if (!wasDragging || preview is null || DataContext is not TimelineViewModel timeline) return;

            switch (mode)
            {
                case DragMode.Move:
                    await timeline.CommitMoveAsync(clip, preview);
                    break;
                case DragMode.TrimStart:
                    await timeline.CommitTrimStartAsync(clip, preview);
                    break;
                case DragMode.TrimEnd:
                    await timeline.CommitTrimEndAsync(clip, preview);
                    break;
            }
        }

        private void EndDrag()
        {
            if (_clip is not null) _clip.IsDragging = false;

            _mode = DragMode.None;
            _clip = null;
            _preview = null;
            _dragging = false;
            DragGhost.IsVisible = false;
        }

        private void OnAssetMoved(Point windowPoint, bool snap)
        {
            if (AssetDragHub.Asset is not { } asset || DataContext is not TimelineViewModel timeline) return;

            if (!TryGetContentPoint(windowPoint, out var point))
            {
                _dropPreview = null;
                DragGhost.IsVisible = false;
                return;
            }

            _dropPreview = timeline.PreviewDrop(
                asset, Time(point.X / timeline.PixelsPerSecond), TrackIndexAt(point.Y), snap);
            ShowGhost(_dropPreview, timeline.PixelsPerSecond);
        }

        private async void OnAssetDropped()
        {
            var asset = AssetDragHub.Asset;
            var preview = _dropPreview;

            _dropPreview = null;
            DragGhost.IsVisible = false;

            if (asset is null || preview is not { IsValid: true } || DataContext is not TimelineViewModel timeline)
                return;

            await timeline.CommitDropAsync(asset, preview);
        }

        private void OnAssetCancelled()
        {
            _dropPreview = null;
            DragGhost.IsVisible = false;
        }

        private bool TryGetContentPoint(Point windowPoint, out Point contentPoint)
        {
            contentPoint = default;

            if (TopLevel.GetTopLevel(this) is not { } top) return false;
            if (top.TranslatePoint(windowPoint, TracksScroll) is not { } inScroll) return false;
            if (!new Rect(TracksScroll.Bounds.Size).Contains(inScroll)) return false;
            if (top.TranslatePoint(windowPoint, TracksContent) is not { } inContent) return false;

            contentPoint = inContent;
            return true;
        }

        private void ShowGhost(ClipPreview preview, double pixelsPerSecond)
        {
            if (preview.TrackIndex < 0)
            {
                DragGhost.IsVisible = false;
                return;
            }

            var top = preview.TrackIndex * ThemeResources.Metric("TrackHeight", 56)
                      + ThemeResources.Metric("ClipTop", 4);

            DragGhost.Margin = new Thickness(preview.Start.TotalSeconds * pixelsPerSecond, top, 0, 0);
            DragGhost.Width = Math.Max(preview.Duration.TotalSeconds * pixelsPerSecond, 2);
            DragGhost.Classes.Set("invalid", !preview.IsValid);
            DragGhost.IsVisible = true;
        }

        private static int TrackIndexAt(double y) =>
            (int)Math.Floor(y / ThemeResources.Metric("TrackHeight", 56));

        private static TimeSpan Time(double seconds) =>
            TimeSpan.FromMilliseconds(Math.Round(seconds * 1000));
    }
}