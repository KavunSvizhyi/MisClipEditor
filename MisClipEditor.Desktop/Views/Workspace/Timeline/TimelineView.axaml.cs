using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using MisClipEditor.Desktop.ViewModels.Workspace.Timeline;
using System.Diagnostics;
using TrackKind = MisClipEditor.Domain.Projects.TrackKind;
using TransitionJoint = MisClipEditor.Domain.Projects.TransitionJoint;

namespace MisClipEditor.Desktop.Views.Workspace.Timeline
{
    public partial class TimelineView : UserControl
    {
        private enum DragMode { None, Move, TrimStart, TrimEnd, Marquee, Keyframe }

        private const double WheelStep = 48;

        private DragMode _mode;
        private ClipViewModel? _clip;
        private ClipPreview? _preview;
        private Point _pressPoint;
        private double _grabSeconds;  
        private bool _dragging;
        private bool _marqueeAdditive;
        private List<ClipViewModel> _marqueeBase = [];
        private List<ClipViewModel>? _group;    
        private GroupPreview? _groupPreview;
        private readonly List<Border> _groupGhosts = [];
        private int _keyframeIndex = -1;
        private TimeSpan? _keyframeTime;
        private TransitionJoint? _transitionTarget;
        private ClipPreview? _dropPreview;

        public TimelineView()
        {
            InitializeComponent();

            TracksScroll.ScrollChanged += (_, _) => SyncScroll();

            TracksScroll.AddHandler(PointerPressedEvent, OnTracksPointerPressed, RoutingStrategies.Tunnel);

            TracksScroll.AddHandler(
                PointerMovedEvent, OnTracksPointerMoved, RoutingStrategies.Bubble, handledEventsToo: true);
            TracksScroll.AddHandler(
                PointerReleasedEvent, OnTracksPointerReleased, RoutingStrategies.Bubble, handledEventsToo: true);
            TracksScroll.AddHandler(
                PointerCaptureLostEvent, OnTracksCaptureLost, RoutingStrategies.Bubble, handledEventsToo: true);

            TracksScroll.AddHandler(PointerWheelChangedEvent, OnTracksWheel, RoutingStrategies.Tunnel);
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

            if (_mode != DragMode.None || AssetDragHub.Item is not null) return;

            if (e.KeyModifiers.HasFlag(KeyModifiers.Control))
            {
                var viewportX = e.GetPosition(TracksScroll).X;
                var seconds = (TracksScroll.Offset.X + viewportX) / timeline.PixelsPerSecond;

                if (!timeline.ZoomBySteps(Math.Clamp(e.Delta.Y, -3, 3))) return;

                TracksScroll.UpdateLayout();

                var offsetX = Math.Max(0, seconds * timeline.PixelsPerSecond - viewportX);
                TracksScroll.Offset = new Vector(offsetX, TracksScroll.Offset.Y);
                return;
            }

            if (e.KeyModifiers.HasFlag(KeyModifiers.Shift) || Math.Abs(e.Delta.X) > Math.Abs(e.Delta.Y))
            {
                var delta = e.Delta.X != 0 ? e.Delta.X : e.Delta.Y;
                ScrollBy(-delta * WheelStep, 0);
                return;
            }

            if (e.Delta.Y == 0) return;

            ScrollBy(0, -e.Delta.Y * WheelStep);
        }

        private void OnTracksPointerPressed(object? sender, PointerPressedEventArgs e)
        {
            var source = e.Source as Visual;

            if (source?.FindAncestorOfType<ScrollBar>(includeSelf: true) is not null) return;
            if (!e.GetCurrentPoint(TracksContent).Properties.IsLeftButtonPressed) return;
            if (DataContext is not TimelineViewModel timeline) return;

            Focus();   

            if (source?.FindAncestorOfType<Button>(includeSelf: true) is not null) return;

            var clipView = source?.FindAncestorOfType<ClipView>(includeSelf: true);
            if (clipView?.DataContext is not ClipViewModel clip)
            {
                BeginMarquee(e, timeline);
                return;
            }

            if (e.KeyModifiers.HasFlag(KeyModifiers.Control))
            {
                timeline.ToggleClipSelection(clip);
                e.Handled = true;
                return;
            }

            if (e.KeyModifiers.HasFlag(KeyModifiers.Shift))
            {
                timeline.SelectRangeTo(clip);
                e.Handled = true;
                return;
            }

            if (ModeFor(e) == DragMode.Move && clip.HasKeyframes)
            {
                var keyIndex = clipView!.KeyframeIndexAt(e);
                if (keyIndex >= 0)
                {
                    BeginKeyframeDrag(e, timeline, clip, keyIndex);
                    return;
                }
            }

            var selected = timeline.SelectedClips;
            if (selected.Count > 1 && selected.Contains(clip) && ModeFor(e) == DragMode.Move && selected.All(timeline.CanEdit))
            {
                e.Handled = true;

                _mode = DragMode.Move;
                _clip = clip;
                _group = selected.ToList();
                _groupPreview = null;
                _preview = null;
                _dragging = false;
                _pressPoint = e.GetPosition(TracksContent);

                e.Pointer.Capture(TracksScroll);
                return;
            }

            timeline.SelectClip(clip);
            e.Handled = true;

            if (ModeFor(e) == DragMode.Move)
                MovePlayheadInto(timeline, clip, e.GetPosition(TracksContent).X);

            if (!timeline.CanEdit(clip)) return;

            _mode = ModeFor(e);
            _clip = clip;
            _preview = null;
            _dragging = false;
            _pressPoint = e.GetPosition(TracksContent);
            _grabSeconds = _pressPoint.X / timeline.PixelsPerSecond - clip.Start.TotalSeconds;

            e.Pointer.Capture(TracksScroll);
        }

        private void BeginKeyframeDrag(PointerPressedEventArgs e, TimelineViewModel timeline, ClipViewModel clip, int index)
        {
            timeline.SelectClip(clip);
            e.Handled = true;

            _mode = DragMode.Keyframe;
            _clip = clip;
            _keyframeIndex = index;
            _keyframeTime = null;
            _dragging = false;
            _pressPoint = e.GetPosition(TracksContent);

            _grabSeconds = _pressPoint.X / timeline.PixelsPerSecond
                           - clip.Start.TotalSeconds - clip.Keyframes[index].Time.TotalSeconds;

            e.Pointer.Capture(TracksScroll);
        }

        private void UpdateKeyframeDrag(PointerEventArgs e, TimelineViewModel timeline)
        {
            var clip = _clip!;

            if (!timeline.CanEdit(clip)) return;

            var point = e.GetPosition(TracksContent);

            if (!_dragging)
            {
                var threshold = ThemeResources.Metric("DragThreshold", 4);
                if (Math.Abs(point.X - _pressPoint.X) < threshold) return;

                _dragging = true;
            }

            var snap = !e.KeyModifiers.HasFlag(KeyModifiers.Alt);
            var proposed = Time(point.X / timeline.PixelsPerSecond - clip.Start.TotalSeconds - _grabSeconds);

            _keyframeTime = timeline.PreviewKeyframeTime(clip, _keyframeIndex, proposed, snap);
            ShowKeyframeGuide(timeline, clip, _keyframeTime.Value);
        }

        private void ShowKeyframeGuide(TimelineViewModel timeline, ClipViewModel clip, TimeSpan time)
        {
            var tracks = timeline.Tracks;
            var top = TopOf(tracks, RowOf(tracks, clip.TrackId)) + ThemeResources.Metric("ClipTop", 4);

            KeyframeGuide.Height = ClipHeightOf(clip.Kind);
            KeyframeGuide.Margin = new Thickness((clip.Start + time).TotalSeconds * timeline.PixelsPerSecond - 1, top, 0, 0);
            KeyframeGuide.IsVisible = true;
        }

        private void BeginMarquee(PointerPressedEventArgs e, TimelineViewModel timeline)
        {
            _mode = DragMode.Marquee;
            _clip = null;
            _dragging = false;
            _pressPoint = e.GetPosition(TracksContent);

            _marqueeAdditive = e.KeyModifiers.HasFlag(KeyModifiers.Control) || e.KeyModifiers.HasFlag(KeyModifiers.Shift);
            _marqueeBase = _marqueeAdditive ? timeline.SelectedClips.ToList() : [];

            e.Pointer.Capture(TracksScroll);
        }

        private static void MovePlayheadInto(TimelineViewModel timeline, ClipViewModel clip, double x)
        {
            var position = Time(x / timeline.PixelsPerSecond);
            var last = clip.End - TimeSpan.FromMilliseconds(1);

            if (position > last) position = last;
            if (position < clip.Start) position = clip.Start;

            timeline.Playhead = position;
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
            if (_mode == DragMode.None || DataContext is not TimelineViewModel timeline) return;

            try
            {
                if (_mode == DragMode.Marquee) UpdateMarquee(e, timeline);
                else if (_clip is not null) UpdateDrag(e, timeline);
            }
            catch (Exception ex)
            {
                EndDrag();
                e.Pointer.Capture(null);
                _ = timeline.ReportErrorAsync("Could not drag the clip", ex);
            }
        }

        private void UpdateMarquee(PointerEventArgs e, TimelineViewModel timeline)
        {
            var point = e.GetPosition(TracksContent);

            if (!_dragging)
            {
                var threshold = ThemeResources.Metric("DragThreshold", 4);
                if (Math.Abs(point.X - _pressPoint.X) < threshold && Math.Abs(point.Y - _pressPoint.Y) < threshold)
                    return;

                _dragging = true;
            }

            var rect = new Rect(
                new Point(Math.Min(_pressPoint.X, point.X), Math.Min(_pressPoint.Y, point.Y)),
                new Point(Math.Max(_pressPoint.X, point.X), Math.Max(_pressPoint.Y, point.Y)));

            SelectionBox.Margin = new Thickness(rect.X, rect.Y, 0, 0);
            SelectionBox.Width = rect.Width;
            SelectionBox.Height = rect.Height;
            SelectionBox.IsVisible = true;

            var pixelsPerSecond = timeline.PixelsPerSecond;
            var hits = new List<ClipViewModel>(_marqueeBase);
            var top = 0.0;

            foreach (var track in timeline.Tracks)
            {
                var clipTop = top + ThemeResources.Metric("ClipTop", 4);
                var clipBottom = clipTop + ClipHeightOf(track.Kind);

                if (rect.Bottom >= clipTop && rect.Top <= clipBottom)
                {
                    foreach (var clip in track.Clips)
                    {
                        var intersects = rect.Right >= clip.Start.TotalSeconds * pixelsPerSecond
                                         && rect.Left <= clip.End.TotalSeconds * pixelsPerSecond;

                        if (intersects && !hits.Contains(clip))
                            hits.Add(clip);
                    }
                }

                top += HeightOf(track);
            }

            timeline.SelectClips(hits);
        }

        private void UpdateDrag(PointerEventArgs e, TimelineViewModel timeline)
        {
            if (_mode == DragMode.Keyframe)
            {
                UpdateKeyframeDrag(e, timeline);
                return;
            }

            var clip = _clip!;
            var point = e.GetPosition(TracksContent);

            if (!_dragging)
            {
                var threshold = ThemeResources.Metric("DragThreshold", 4);
                if (Math.Abs(point.X - _pressPoint.X) < threshold &&
                    Math.Abs(point.Y - _pressPoint.Y) < threshold)
                    return;

                _dragging = true;

                if (_group is null) clip.IsDragging = true;
                else foreach (var member in _group) member.IsDragging = true;
            }

            var snap = !e.KeyModifiers.HasFlag(KeyModifiers.Alt);

            if (_group is not null)
            {
                UpdateGroupDrag(point, snap, timeline);
                return;
            }

            var pointerTime = Time(point.X / timeline.PixelsPerSecond);

            if (_mode == DragMode.Move)
            {
                var movedVertically = Math.Abs(point.Y - _pressPoint.Y)
                                      >= ThemeResources.Metric("NewTrackVerticalThreshold", 12);

                var slot = SlotAt(point.Y, timeline.Tracks, allowNewTrack: movedVertically);
                _preview = timeline.PreviewMove(
                    clip, Time(point.X / timeline.PixelsPerSecond - _grabSeconds), slot, snap);
            }
            else if (_mode == DragMode.TrimStart)
            {
                _preview = timeline.PreviewTrimStart(clip, pointerTime, snap);
            }
            else
            {
                _preview = timeline.PreviewTrimEnd(clip, pointerTime, snap);
            }

            ShowGhost(_preview, timeline.PixelsPerSecond);
        }

        private void UpdateGroupDrag(Point point, bool snap, TimelineViewModel timeline)
        {
            var reference = RowOf(timeline.Tracks, _clip!.TrackId);
            var slot = SlotAt(point.Y, timeline.Tracks, allowNewTrack: false);
            var delta = Time((point.X - _pressPoint.X) / timeline.PixelsPerSecond);

            _groupPreview = timeline.PreviewMoveGroup(_group!, delta, slot.TrackIndex - reference, snap);
            ShowGroupGhosts(_groupPreview, timeline);
        }

        private static int RowOf(IReadOnlyList<TrackViewModel> tracks, Guid id)
        {
            for (var i = 0; i < tracks.Count; i++)
            {
                if (tracks[i].Id == id) return i;
            }

            return 0;
        }

        private void ShowGroupGhosts(GroupPreview preview, TimelineViewModel timeline)
        {
            var tracks = timeline.Tracks;
            var clipTop = ThemeResources.Metric("ClipTop", 4);
            var pixelsPerSecond = timeline.PixelsPerSecond;

            while (_groupGhosts.Count < preview.Items.Count)
            {
                var ghost = new Border { IsHitTestVisible = false, IsVisible = false };
                ghost.Classes.Add("drag-ghost");
                GhostLayer.Children.Add(ghost);
                _groupGhosts.Add(ghost);
            }

            for (var i = 0; i < _groupGhosts.Count; i++)
            {
                var ghost = _groupGhosts[i];

                if (i >= preview.Items.Count || preview.Items[i].TargetTrackIndex >= tracks.Count)
                {
                    ghost.IsVisible = false;
                    continue;
                }

                var item = preview.Items[i];

                ghost.Width = Math.Max(item.Clip.Duration.TotalSeconds * pixelsPerSecond, 2);
                ghost.Height = ClipHeightOf(tracks[item.TargetTrackIndex].Kind);
                Canvas.SetLeft(ghost, item.Start.TotalSeconds * pixelsPerSecond);
                Canvas.SetTop(ghost, TopOf(tracks, item.TargetTrackIndex) + clipTop);
                ghost.Classes.Set("invalid", !preview.IsValid);
                ghost.IsVisible = true;
            }
        }

        private void HideGroupGhosts()
        {
            foreach (var ghost in _groupGhosts)
                ghost.IsVisible = false;
        }

        private async void OnTracksPointerReleased(object? sender, PointerReleasedEventArgs e)
        {
            if (_mode == DragMode.Marquee)
            {
                var moved = _dragging;
                var additive = _marqueeAdditive;

                EndDrag();
                e.Pointer.Capture(null);

                if (!moved && !additive && DataContext is TimelineViewModel selectionOwner)
                    selectionOwner.ClearSelectionCommand.Execute(null);

                return;
            }

            if (_mode == DragMode.Keyframe && _clip is not null)
            {
                var (keyClip, keyIndex, keyTime, keyMoved) = (_clip, _keyframeIndex, _keyframeTime, _dragging);

                EndDrag();
                e.Pointer.Capture(null);

                if (DataContext is not TimelineViewModel owner) return;

                try
                {
                    if (keyMoved && keyTime is { } newTime)
                        await owner.CommitKeyframeMoveAsync(keyClip, keyIndex, newTime);
                    else if (!keyMoved)
                        owner.SeekToKeyframe(keyClip, keyIndex);
                }
                catch (Exception ex)
                {
                    await owner.ReportErrorAsync("Could not move the keyframe", ex);
                }

                return;
            }

            if (_mode == DragMode.None || _clip is null) return;

            var (mode, clip, preview, wasDragging) = (_mode, _clip, _preview, _dragging);
            var (group, groupPreview, pressX) = (_group, _groupPreview, _pressPoint.X);

            EndDrag();
            e.Pointer.Capture(null);

            if (DataContext is not TimelineViewModel timeline) return;

            try
            {
                if (group is not null)
                {
                    if (wasDragging)
                    {
                        if (groupPreview is not null)
                            await timeline.CommitGroupMoveAsync(groupPreview);
                    }
                    else
                    {
                        timeline.SelectClip(clip);
                        MovePlayheadInto(timeline, clip, pressX);
                    }

                    return;
                }

                if (!wasDragging || preview is null) return;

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
            catch (Exception ex)
            {
                await timeline.ReportErrorAsync("Could not apply the change", ex);
            }
        }

        private void OnTracksCaptureLost(object? sender, PointerCaptureLostEventArgs e)
        {
            if (_mode == DragMode.None) return;
            EndDrag();
        }

        private void EndDrag()
        {
            if (_group is not null)
            {
                foreach (var member in _group) member.IsDragging = false;
            }
            else if (_clip is not null)
            {
                _clip.IsDragging = false;
            }

            _mode = DragMode.None;
            _clip = null;
            _group = null;
            _preview = null;
            _groupPreview = null;
            _dragging = false;
            _marqueeBase = [];
            SelectionBox.IsVisible = false;
            _keyframeIndex = -1;
            _keyframeTime = null;
            KeyframeGuide.IsVisible = false;
            HideGhost();
            HideGroupGhosts();
        }

        private void OnAssetMoved(Point windowPoint, bool snap)
        {
            if (AssetDragHub.Item is not { } item || DataContext is not TimelineViewModel timeline) return;

            var inside = TryGetContentPoint(windowPoint, out var point);

            if (item is TransitionDragItem)
            {
                _dropPreview = null;
                HideGhost();

                if (inside)
                {
                    var row = SlotAt(point.Y, timeline.Tracks, allowNewTrack: false).TrackIndex;
                    _transitionTarget = timeline.FindTransitionJoint(row, Time(point.X / timeline.PixelsPerSecond));
                }
                else
                {
                    _transitionTarget = null;
                }

                timeline.ShowTransitionDrop(_transitionTarget);
                return;
            }

            if (!inside)
            {
                _dropPreview = null;
                HideGhost();
                return;
            }

            var slot = SlotAt(point.Y, timeline.Tracks, allowNewTrack: true);

            _dropPreview = timeline.PreviewDrop(item, Time(point.X / timeline.PixelsPerSecond), slot, snap);
            ShowGhost(_dropPreview, timeline.PixelsPerSecond);
        }

        private async void OnAssetDropped()
        {
            var item = AssetDragHub.Item; 
            var preview = _dropPreview;
            var joint = _transitionTarget;

            _dropPreview = null;
            _transitionTarget = null;
            HideGhost();

            if (DataContext is not TimelineViewModel timeline) return;

            try
            {
                if (item is TransitionDragItem transition)
                {
                    timeline.ClearTransitionDrop();

                    if (joint is not null)
                        await timeline.CommitTransitionDropAsync(joint, transition.Card.Type);

                    return;
                }

                if (item is null || preview is not { IsValid: true }) return;

                await timeline.CommitDropAsync(item, preview);
            }
            catch (Exception ex)
            {
                await timeline.ReportErrorAsync("Could not add the clip", ex);
            }
        }

        private void OnAssetCancelled()
        {
            _dropPreview = null;
            _transitionTarget = null;
            HideGhost();

            if (DataContext is TimelineViewModel timeline)
                timeline.ClearTransitionDrop();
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
            if (DataContext is not TimelineViewModel timeline) return;

            var tracks = timeline.Tracks;
            var clipTop = ThemeResources.Metric("ClipTop", 4);

            TrackKind kind;
            double rowTop;

            if (preview.IsNewTrack)
            {
                kind = preview.NewTrackKind;
                rowTop = TopOf(tracks, preview.NewTrackGap);

                var thickness = ThemeResources.Metric("NewTrackLineThickness", 3);
                NewTrackLine.Margin = new Thickness(0, Math.Max(0, rowTop - thickness / 2), 0, 0);
                NewTrackLine.Classes.Set("invalid", !preview.IsValid);
                NewTrackLine.IsVisible = true;
            }
            else if (preview.TrackIndex < 0 || preview.TrackIndex >= tracks.Count)
            {
                HideGhost();
                return;
            }
            else
            {
                kind = tracks[preview.TrackIndex].Kind;
                rowTop = TopOf(tracks, preview.TrackIndex);
                NewTrackLine.IsVisible = false;
            }

            DragGhost.Height = ClipHeightOf(kind);
            DragGhost.Margin = new Thickness(preview.Start.TotalSeconds * pixelsPerSecond, rowTop + clipTop, 0, 0);
            DragGhost.Width = Math.Max(preview.Duration.TotalSeconds * pixelsPerSecond, 2);
            DragGhost.Classes.Set("invalid", !preview.IsValid);
            DragGhost.IsVisible = true;
        }

        private void HideGhost()
        {
            DragGhost.IsVisible = false;
            NewTrackLine.IsVisible = false;
        }

        private static TrackSlot SlotAt(double y, IReadOnlyList<TrackViewModel> tracks, bool allowNewTrack)
        {
            if (tracks.Count == 0)
                return allowNewTrack ? TrackSlot.NewTrackAt(0) : TrackSlot.OnTrack(0);

            var edgeSetting = ThemeResources.Metric("NewTrackEdgeZone", 10);
            var top = 0.0;

            for (var i = 0; i < tracks.Count; i++)
            {
                var height = HeightOf(tracks[i]);
                if (y < top + height)
                {
                    if (!allowNewTrack) return TrackSlot.OnTrack(i);

                    var edge = Math.Min(edgeSetting, height / 3);
                    var local = y - top;

                    if (local < edge) return TrackSlot.NewTrackAt(i);
                    if (local > height - edge) return TrackSlot.NewTrackAt(i + 1);
                    return TrackSlot.OnTrack(i);
                }

                top += height;
            }

            return allowNewTrack ? TrackSlot.NewTrackAt(tracks.Count) : TrackSlot.OnTrack(tracks.Count - 1);
        }

        private static double HeightOf(TrackViewModel track) => track.Kind == TrackKind.Text
            ? ThemeResources.Metric("TextTrackHeight", 32)
            : ThemeResources.Metric("TrackHeight", 56);

        private static double ClipHeightOf(TrackKind kind) => kind == TrackKind.Text
            ? ThemeResources.Metric("TextClipHeight", 24)
            : ThemeResources.Metric("ClipHeight", 48);

        private static double TopOf(IReadOnlyList<TrackViewModel> tracks, int index)
        {
            var top = 0.0;
            for (var i = 0; i < Math.Min(index, tracks.Count); i++)
                top += HeightOf(tracks[i]);

            return top;
        }

        private static TimeSpan Time(double seconds) =>
            TimeSpan.FromMilliseconds(Math.Round(seconds * 1000));
    }
}