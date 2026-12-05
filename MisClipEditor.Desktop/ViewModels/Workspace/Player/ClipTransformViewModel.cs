using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MisClipEditor.Application.Projects;
using MisClipEditor.Application.Services;
using MisClipEditor.Desktop.Services.Contracts;
using MisClipEditor.Desktop.ViewModels.Workspace.Timeline;
using MisClipEditor.Domain.Common;
using MisClipEditor.Domain.Projects;

namespace MisClipEditor.Desktop.ViewModels.Workspace.Player
{
    public enum CropSide { Left, Top, Right, Bottom }

    public sealed record EasingOption(Easing Easing, string Title)
    {
        public override string ToString() => Title;
    }

    public sealed partial class ClipTransformViewModel : ViewModelBase
    {
        private readonly record struct Shown(
            Guid ClipId, ClipTransform Pose, int Keyframes, bool Editable, bool Inside, bool OnKeyframe,
            int SourceWidth, int SourceHeight, ProjectSettings Settings,
            int KeyframeStamp, Easing EasingHere, bool OnLastKeyframe);

        private readonly TimelineViewModel _timeline;
        private readonly ClipService _clips;
        private readonly ProjectSession _session;
        private readonly IDialogService _dialogs;

        private Shown? _lastShown;

        public ClipTransformViewModel(
            TimelineViewModel timeline, ClipService clips, ProjectSession session, IDialogService dialogs)
        {
            _timeline = timeline;
            _clips = clips;
            _session = session;
            _dialogs = dialogs;

            _timeline.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName is nameof(TimelineViewModel.SelectedClip) or nameof(TimelineViewModel.Playhead))
                    Refresh();
            };
            _timeline.Synced += Refresh;
            Refresh();
        }

        public event Action? Corrected;

        public event Action? PoseChanged;

        [ObservableProperty]
        private bool _isAvailable;

        [ObservableProperty]
        private bool _isVisible;

        [ObservableProperty]
        private bool _isEditable;

        [ObservableProperty]
        private bool _canEditPose;

        [ObservableProperty]
        private bool _showOutsideHint;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(KeyframeText))]
        private bool _isAnimated;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(KeyframeText))]
        private int _keyframeCount;

        [ObservableProperty]
        private bool _onKeyframe;

        [ObservableProperty]
        private double _frameAspect = 16.0 / 9;

        [ObservableProperty]
        private double _x;

        [ObservableProperty]
        private double _y;

        [ObservableProperty]
        private double _scale = 1;

        [ObservableProperty]
        private double _rotation;

        [ObservableProperty]
        private double _opacity = 1;

        [ObservableProperty]
        private double _fullWidth;

        [ObservableProperty]
        private double _fullHeight;

        [ObservableProperty]
        private double _cropLeft;

        [ObservableProperty]
        private double _cropTop;

        [ObservableProperty]
        private double _cropRight;

        [ObservableProperty]
        private double _cropBottom;

        private bool _syncingEasing;

        public IReadOnlyList<EasingOption> EasingOptions { get; } =
        [
            new(Easing.Linear, "Linear"),
            new(Easing.EaseIn, "Ease in (slow start)"),
            new(Easing.EaseOut, "Ease out (slow end)"),
            new(Easing.EaseInOut, "Ease in-out"),
            new(Easing.Hold, "Hold (jump at the next keyframe)")
        ];

        [ObservableProperty]
        private EasingOption? _selectedEasing;

        [ObservableProperty]
        private bool _canSetEasing;

        partial void OnSelectedEasingChanged(EasingOption? value)
        {
            if (_syncingEasing || value is null) return;
            SetEasing(value.Easing);
        }

        private void SetEasing(Easing easing)
        {
            if (_timeline.SelectedClip is not { IsVisual: true } clip) return;

            var index = KeyframeIndexAt(clip, LocalTime(clip));
            if (index < 0 || index >= clip.Keyframes.Count - 1) return;
            if (clip.Keyframes[index].Easing == easing) return;

            var updated = clip.Keyframes.ToList();
            updated[index] = updated[index] with { Easing = easing };

            Execute(() => _clips.SetAnimation(clip.TrackId, clip.Id, clip.Transform, updated, "Change easing"));
        }

        private bool CanApplyEasingToAll() => CanSetEasing && SelectedEasing is not null;

        [RelayCommand(CanExecute = nameof(CanApplyEasingToAll))]
        private void ApplyEasingToAll()
        {
            if (_timeline.SelectedClip is not { IsVisual: true } clip || SelectedEasing is not { } option) return;

            var updated = clip.Keyframes.Select(k => k with { Easing = option.Easing }).ToList();

            Execute(() => _clips.SetAnimation(
                clip.TrackId, clip.Id, clip.Transform, updated, "Change easing for all keyframes"));
        }

        private static int KeyframeStamp(IReadOnlyList<Keyframe> keys)
        {
            var hash = new HashCode();

            foreach (var key in keys)
            {
                hash.Add(key.Time);
                hash.Add(key.Easing);
            }

            return hash.ToHashCode();
        }

        public string KeyframeText => IsAnimated
            ? $"Keyframes: {KeyframeCount}"
            : "No animation. Add a keyframe to animate values over time.";

        private TimeSpan Tolerance =>
            TimeSpan.FromSeconds(0.5 / Math.Max(1, _session.Current?.Settings.FrameRate ?? 30));

        private TimeSpan LocalTime(ClipViewModel clip) => _timeline.Playhead - clip.Start;

        private bool IsInside(ClipViewModel clip) => _timeline.Playhead >= clip.Start && _timeline.Playhead < clip.End;

        private ClipTransform PoseOf(ClipViewModel clip) =>
            KeyframeMath.Evaluate(clip.Transform, clip.Keyframes, LocalTime(clip));

        private ClipTransform? Pose => _timeline.SelectedClip is { IsVisual: true } clip ? PoseOf(clip) : null;

        private int KeyframeIndexAt(ClipViewModel clip, TimeSpan local)
        {
            var tolerance = Tolerance;

            for (var i = 0; i < clip.Keyframes.Count; i++)
            {
                if ((clip.Keyframes[i].Time - local).Duration() <= tolerance) return i;
            }

            return -1;
        }

        private static TimeSpan RoundTime(TimeSpan time) => TimeSpan.FromMilliseconds(Math.Round(time.TotalMilliseconds));

        private void Execute(Action action)
        {
            try
            {
                action();  
            }
            catch (DomainException e)
            {
                _ = _dialogs.ShowErrorAsync("Could Not Change Object", e.Message);
                _lastShown = null;
                Refresh();
            }
        }

        public void Apply(
            double x, double y, double scale, double rotation,
            double cropLeft, double cropTop, double cropRight, double cropBottom)
        {
            if (Pose is not { } pose) return;

            var cropChanged = Math.Abs(cropLeft - pose.CropLeft) > 1e-9 || Math.Abs(cropTop - pose.CropTop) > 1e-9
                              || Math.Abs(cropRight - pose.CropRight) > 1e-9 || Math.Abs(cropBottom - pose.CropBottom) > 1e-9;

            var withCrop = pose with { CropLeft = cropLeft, CropTop = cropTop, CropRight = cropRight, CropBottom = cropBottom };

            if (cropChanged && IsAnimated)
                Commit(withCrop);
            else
                Commit(withCrop with { X = x, Y = y, Scale = scale, Rotation = rotation });
        }

        public void SetX(double value)
        {
            if (Pose is { } p) Commit(p with { X = value });
        }

        public void SetY(double value)
        {
            if (Pose is { } p) Commit(p with { Y = value });
        }

        public void SetScale(double value)
        {
            if (Pose is { } p) Commit(p with { Scale = value });
        }

        public void SetRotation(double value)
        {
            if (Pose is { } p) Commit(p with { Rotation = value });
        }

        public void SetOpacity(double value)
        {
            if (Pose is { } p) Commit(p with { Opacity = value });
        }

        public void SetCrop(CropSide side, double value)
        {
            if (Pose is not { } t) return;

            value = Math.Clamp(value, 0, TransformLimits.MaxCrop);

            var to = side switch
            {
                CropSide.Left => t with { CropLeft = Math.Min(value, TransformLimits.MaxCrop - t.CropRight) },
                CropSide.Right => t with { CropRight = Math.Min(value, TransformLimits.MaxCrop - t.CropLeft) },
                CropSide.Top => t with { CropTop = Math.Min(value, TransformLimits.MaxCrop - t.CropBottom) },
                _ => t with { CropBottom = Math.Min(value, TransformLimits.MaxCrop - t.CropTop) }
            };

            CommitCrop(t, to);
        }

        [RelayCommand]
        private void ResetCrop()
        {
            if (Pose is { } t)
                CommitCrop(t, t with { CropLeft = 0, CropTop = 0, CropRight = 0, CropBottom = 0 });
        }

        [RelayCommand]
        private void Reset()
        {
            if (_timeline.SelectedClip is not { IsVisual: true } clip) return;

            if (clip.Keyframes.Count == 0)
            {
                Commit(ClipTransform.Identity);
                return;
            }

            Execute(() => _clips.SetAnimation(
                clip.TrackId, clip.Id, ClipTransform.Identity, [], "Reset position and appearance"));
        }

        [RelayCommand]
        private void FillFrame()
        {
            if (_timeline.SelectedClip is not { IsVisual: true } clip || _session.Current is not { } project) return;

            var settings = project.Settings;
            var pose = PoseOf(clip);
            var cover = TransformGeometry.CoverScale(
                clip.SourceWidth, clip.SourceHeight, settings.Width, settings.Height, pose);

            Commit(pose with { X = 0, Y = 0, Scale = cover, Rotation = 0 });
        }

        private bool CanToggleKeyframe() =>
            _timeline.SelectedClip is { IsVisual: true } clip && _timeline.CanEdit(clip) && IsInside(clip);

        [RelayCommand(CanExecute = nameof(CanToggleKeyframe))]
        private void ToggleKeyframe()
        {
            if (_timeline.SelectedClip is not { IsVisual: true } clip || !IsInside(clip)) return;

            var local = LocalTime(clip);
            var index = KeyframeIndexAt(clip, local);

            if (index >= 0)
            {
                RemoveKeyframe(clip, index);
                return;
            }

            var updated = clip.Keyframes.ToList();
            updated.Add(Keyframe.From(RoundTime(local), Normalize(PoseOf(clip))));
            updated.Sort((a, b) => a.Time.CompareTo(b.Time));

            Execute(() => _clips.SetAnimation(clip.TrackId, clip.Id, clip.Transform, updated, "Add keyframe"));
        }

        private void RemoveKeyframe(ClipViewModel clip, int index)
        {
            var removed = clip.Keyframes[index];
            var updated = clip.Keyframes.ToList();
            updated.RemoveAt(index);

            var fixedPart = updated.Count == 0 ? removed.ApplyTo(clip.Transform) : clip.Transform;

            Execute(() => _clips.SetAnimation(clip.TrackId, clip.Id, fixedPart, updated, "Remove keyframe"));
        }

        private bool CanNavigateKeyframes() => _timeline.SelectedClip is { IsVisual: true, HasKeyframes: true };

        [RelayCommand(CanExecute = nameof(CanNavigateKeyframes))]
        private void PreviousKeyframe() => GoToKeyframe(forward: false);

        [RelayCommand(CanExecute = nameof(CanNavigateKeyframes))]
        private void NextKeyframe() => GoToKeyframe(forward: true);

        private void GoToKeyframe(bool forward)
        {
            if (_timeline.SelectedClip is not { IsVisual: true } clip || clip.Keyframes.Count == 0) return;

            var local = LocalTime(clip);
            var tolerance = Tolerance;

            var inside = clip.Keyframes
                .Select(k => k.Time)
                .Where(t => t >= TimeSpan.Zero && t < clip.Duration)
                .Cast<TimeSpan?>();

            var target = forward
                ? inside.Where(t => t > local + tolerance).Min()
                : inside.Where(t => t < local - tolerance).Max();

            if (target is { } time)
                _timeline.Playhead = clip.Start + time;
        }

        private bool CanClearKeyframes() =>
            _timeline.SelectedClip is { IsVisual: true, HasKeyframes: true } clip && _timeline.CanEdit(clip);

        [RelayCommand(CanExecute = nameof(CanClearKeyframes))]
        private void ClearKeyframes()
        {
            if (_timeline.SelectedClip is not { IsVisual: true } clip) return;

            var pose = Normalize(PoseOf(clip));
            Execute(() => _clips.SetAnimation(clip.TrackId, clip.Id, pose, [], "Clear animation"));
        }

        private ClipViewModel? HitTest(double fx, double fy)
        {
            if (_session.Current is not { } project) return null;

            var settings = project.Settings;
            var playhead = _timeline.Playhead;

            foreach (var track in _timeline.Tracks)
            {
                if (track.Kind == TrackKind.Audio) continue;

                foreach (var clip in track.Clips)
                {
                    if (playhead < clip.Start || playhead >= clip.End) continue;

                    var t = PoseOf(clip);
                    var (width, height) = TransformGeometry.VisibleSize(
                        clip.SourceWidth, clip.SourceHeight, settings.Width, settings.Height, t);

                    if (TransformGeometry.Contains(
                            fx, fy, t.X, t.Y, width, height, t.Rotation, settings.Width, settings.Height))
                        return clip;
                }
            }

            return null;
        }

        public void PickAt(double fx, double fy) => _timeline.SelectClip(HitTest(fx, fy));

        public bool IsCoveredByOtherObject(double fx, double fy)
        {
            if (_timeline.SelectedClip is not { } selected) return false;
            if (HitTest(fx, fy) is not { } top || top.Id == selected.Id) return false;

            return TrackIndexOf(top.TrackId) < TrackIndexOf(selected.TrackId);
        }

        private int TrackIndexOf(Guid trackId)
        {
            for (var i = 0; i < _timeline.Tracks.Count; i++)
            {
                if (_timeline.Tracks[i].Id == trackId) return i;
            }

            return int.MaxValue;
        }

        private void CommitCrop(ClipTransform from, ClipTransform to)
        {
            if (_timeline.SelectedClip is not { IsVisual: true } clip || _session.Current is not { } project) return;

            if (clip.Keyframes.Count > 0)
            {
                Commit(to);
                return;
            }

            var settings = project.Settings;
            var (fullWidth, fullHeight) = TransformGeometry.BoxSize(
                clip.SourceWidth, clip.SourceHeight, settings.Width, settings.Height, 1);
            var (dx, dy) = TransformGeometry.CropShift(
                settings.Width, settings.Height, fullWidth, fullHeight, from, to);

            Commit(to with { X = from.X + dx, Y = from.Y + dy });
        }

        private static ClipTransform Normalize(ClipTransform value)
        {
            var left = Math.Round(Math.Clamp(value.CropLeft, 0, TransformLimits.MaxCrop), 3);
            var top = Math.Round(Math.Clamp(value.CropTop, 0, TransformLimits.MaxCrop), 3);
            var right = Math.Round(Math.Min(Math.Clamp(value.CropRight, 0, TransformLimits.MaxCrop), TransformLimits.MaxCrop - left), 3);
            var bottom = Math.Round(Math.Min(Math.Clamp(value.CropBottom, 0, TransformLimits.MaxCrop), TransformLimits.MaxCrop - top), 3);

            return new ClipTransform(
                Math.Round(Math.Clamp(value.X, -TransformLimits.MaxOffset, TransformLimits.MaxOffset), 4),
                Math.Round(Math.Clamp(value.Y, -TransformLimits.MaxOffset, TransformLimits.MaxOffset), 4),
                Math.Round(Math.Clamp(value.Scale, TransformLimits.MinScale, TransformLimits.MaxScale), 3),
                Math.Round(Math.Clamp(value.Rotation, -TransformLimits.MaxRotation, TransformLimits.MaxRotation), 1),
                Math.Round(Math.Clamp(value.Opacity, TransformLimits.MinOpacity, TransformLimits.MaxOpacity), 3),
                left, top, right, bottom,
                value.FlipHorizontal, value.FlipVertical);
        }

        private static bool SamePose(ClipTransform a, ClipTransform b) =>
            Math.Abs(a.X - b.X) < 1e-9
            && Math.Abs(a.Y - b.Y) < 1e-9
            && Math.Abs(a.Scale - b.Scale) < 1e-9
            && Math.Abs(a.Rotation - b.Rotation) < 1e-9
            && Math.Abs(a.Opacity - b.Opacity) < 1e-9;

        private void Commit(ClipTransform value)
        {
            if (_timeline.SelectedClip is not { IsVisual: true } clip) return;

            var next = Normalize(value);

            if (clip.Keyframes.Count == 0)
            {
                if (next == clip.Transform)
                {
                    Corrected?.Invoke();
                    return;
                }

                Execute(() => _clips.SetTransform(clip.TrackId, clip.Id, next));
                return;
            }

            var local = LocalTime(clip);
            var poseChanged = !SamePose(Normalize(PoseOf(clip)), next);
            var fixedPart = clip.Transform with
            {
                CropLeft = next.CropLeft,
                CropTop = next.CropTop,
                CropRight = next.CropRight,
                CropBottom = next.CropBottom
            };

            var keyframes = clip.Keyframes;

            if (poseChanged)
            {
                if (!IsInside(clip))
                {
                    Corrected?.Invoke();
                    return;
                }

                var index = KeyframeIndexAt(clip, local);
                var frame = Keyframe.From(
                    index >= 0 ? clip.Keyframes[index].Time : RoundTime(local),
                    next,
                    index >= 0 ? clip.Keyframes[index].Easing : Easing.Linear);

                var updated = clip.Keyframes.ToList();
                if (index >= 0)
                {
                    updated[index] = frame;
                }
                else
                {
                    updated.Add(frame);
                    updated.Sort((a, b) => a.Time.CompareTo(b.Time));
                }

                keyframes = updated;
            }
            else if (fixedPart == clip.Transform)
            {
                Corrected?.Invoke();
                return;
            }

            Execute(() => _clips.SetTransform(clip.TrackId, clip.Id, fixedPart, keyframes));
        }

        private void NotifyKeyframeCommands()
        {
            ToggleKeyframeCommand.NotifyCanExecuteChanged();
            PreviousKeyframeCommand.NotifyCanExecuteChanged();
            NextKeyframeCommand.NotifyCanExecuteChanged();
            ClearKeyframesCommand.NotifyCanExecuteChanged();
            ApplyEasingToAllCommand.NotifyCanExecuteChanged();
        }

        private void Refresh()
        {
            var clip = _timeline.SelectedClip;
            var project = _session.Current;

            if (clip is not { IsVisual: true } || project is null)
            {
                var wasShown = _lastShown is not null;
                _lastShown = null;

                IsAvailable = false;
                IsVisible = false;
                IsEditable = false;
                CanEditPose = false;
                ShowOutsideHint = false;
                IsAnimated = false;
                KeyframeCount = 0;
                OnKeyframe = false;
                CanSetEasing = false;

                NotifyKeyframeCommands();
                if (wasShown) PoseChanged?.Invoke();
                return;
            }

            var settings = project.Settings;
            var local = LocalTime(clip);
            var pose = KeyframeMath.Evaluate(clip.Transform, clip.Keyframes, local);
            var inside = IsInside(clip);
            var editable = _timeline.CanEdit(clip);
            var keyIndex = KeyframeIndexAt(clip, local);
            var onKeyframe = keyIndex >= 0;
            var easingHere = onKeyframe ? clip.Keyframes[keyIndex].Easing : Easing.Linear;
            var onLast = onKeyframe && keyIndex == clip.Keyframes.Count - 1;

            var shown = new Shown(
                clip.Id, pose, clip.Keyframes.Count, editable, inside, onKeyframe,
                clip.SourceWidth, clip.SourceHeight, settings,
                KeyframeStamp(clip.Keyframes), easingHere, onLast);

            if (shown == _lastShown) return;
            _lastShown = shown;

            var animated = clip.Keyframes.Count > 0;

            FrameAspect = (double)settings.Width / settings.Height;
            X = pose.X;
            Y = pose.Y;
            Scale = pose.Scale;
            Rotation = pose.Rotation;
            Opacity = pose.Opacity;
            CropLeft = pose.CropLeft;
            CropTop = pose.CropTop;
            CropRight = pose.CropRight;
            CropBottom = pose.CropBottom;
            (FullWidth, FullHeight) = TransformGeometry.BoxSize(
                clip.SourceWidth, clip.SourceHeight, settings.Width, settings.Height, 1);

            IsAvailable = true;
            IsEditable = editable;
            IsVisible = inside;
            IsAnimated = animated;
            KeyframeCount = clip.Keyframes.Count;
            OnKeyframe = onKeyframe;
            CanEditPose = editable && (!animated || inside);
            ShowOutsideHint = animated && !inside;

            _syncingEasing = true;
            try
            {
                SelectedEasing = EasingOptions.First(o => o.Easing == easingHere);
            }
            finally
            {
                _syncingEasing = false;
            }

            CanSetEasing = onKeyframe && !onLast && editable;

            NotifyKeyframeCommands();
            PoseChanged?.Invoke();
        }
    }
}
