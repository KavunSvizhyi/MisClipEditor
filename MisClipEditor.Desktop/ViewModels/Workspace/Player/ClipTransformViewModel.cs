using Avalonia.Controls;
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

    public sealed partial class ClipTransformViewModel : ViewModelBase
    {
        private readonly TimelineViewModel _timeline;
        private readonly ClipService _clips;
        private readonly ProjectSession _session;
        private readonly IDialogService _dialogs;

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

        [ObservableProperty]
        private bool _isAvailable;

        [ObservableProperty]
        private bool _isVisible;

        [ObservableProperty]
        private bool _isEditable;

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

        private ClipTransform? Current => _timeline.SelectedClip is { IsVisual: true } clip ? clip.Transform : null;

        public void Apply(
            double x, double y, double scale, double rotation,
            double cropLeft, double cropTop, double cropRight, double cropBottom)
        {
            if (Current is { } t)
            {
                Commit(t with
                {
                    X = x,
                    Y = y,
                    Scale = scale,
                    Rotation = rotation,
                    CropLeft = cropLeft,
                    CropTop = cropTop,
                    CropRight = cropRight,
                    CropBottom = cropBottom
                });
            }
        }

        public void SetX(double value)
        {
            if (Current is { } t) Commit(t with { X = value });
        }

        public void SetY(double value)
        {
            if (Current is { } t) Commit(t with { Y = value });
        }

        public void SetScale(double value)
        {
            if (Current is { } t) Commit(t with { Scale = value });
        }

        public void SetRotation(double value)
        {
            if (Current is { } t) Commit(t with { Rotation = value });
        }

        public void SetOpacity(double value)
        {
            if (Current is { } t) Commit(t with { Opacity = value });
        }

        public void SetCrop(CropSide side, double value)
        {
            if (Current is not { } t) return;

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
            if (Current is { } t)
                CommitCrop(t, t with { CropLeft = 0, CropTop = 0, CropRight = 0, CropBottom = 0 });
        }

        [RelayCommand]
        private void Reset() => Commit(ClipTransform.Identity);

        [RelayCommand]
        private void FillFrame()
        {
            if (_timeline.SelectedClip is not { IsVisual: true } clip || _session.Current is not { } project) return;

            var settings = project.Settings;
            var cover = TransformGeometry.CoverScale(
                clip.SourceWidth, clip.SourceHeight, settings.Width, settings.Height, clip.Transform);

            Commit(clip.Transform with { X = 0, Y = 0, Scale = cover, Rotation = 0 });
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

                    var t = clip.Transform;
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

            var settings = project.Settings;
            var (fullWidth, fullHeight) = TransformGeometry.BoxSize(
                clip.SourceWidth, clip.SourceHeight, settings.Width, settings.Height, 1);
            var (dx, dy) = TransformGeometry.CropShift(
                settings.Width, settings.Height, fullWidth, fullHeight, from, to);

            Commit(to with { X = from.X + dx, Y = from.Y + dy });
        }

        private void Commit(ClipTransform value)
        {
            if (_timeline.SelectedClip is not { IsVisual: true } clip) return;

            var left = Math.Round(Math.Clamp(value.CropLeft, 0, TransformLimits.MaxCrop), 3);
            var top = Math.Round(Math.Clamp(value.CropTop, 0, TransformLimits.MaxCrop), 3);
            var right = Math.Round(Math.Min(Math.Clamp(value.CropRight, 0, TransformLimits.MaxCrop), TransformLimits.MaxCrop - left), 3);
            var bottom = Math.Round(Math.Min(Math.Clamp(value.CropBottom, 0, TransformLimits.MaxCrop), TransformLimits.MaxCrop - top), 3);

            var next = new ClipTransform(
                Math.Round(Math.Clamp(value.X, -TransformLimits.MaxOffset, TransformLimits.MaxOffset), 4),
                Math.Round(Math.Clamp(value.Y, -TransformLimits.MaxOffset, TransformLimits.MaxOffset), 4),
                Math.Round(Math.Clamp(value.Scale, TransformLimits.MinScale, TransformLimits.MaxScale), 3),
                Math.Round(Math.Clamp(value.Rotation, -TransformLimits.MaxRotation, TransformLimits.MaxRotation), 1),
                Math.Round(Math.Clamp(value.Opacity, TransformLimits.MinOpacity, TransformLimits.MaxOpacity), 3),
                left, top, right, bottom);

            if (next == clip.Transform)
            {
                Corrected?.Invoke();
                return;
            }

            try
            {
                _clips.SetTransform(clip.TrackId, clip.Id, next);   // Changed → усе оновиться з проєкту
            }
            catch (DomainException e)
            {
                _ = _dialogs.ShowErrorAsync("Could not change object", e.Message);
                Refresh();
            }
        }

        private void Refresh()
        {
            var clip = _timeline.SelectedClip;
            var project = _session.Current;

            if (clip is not { IsVisual: true } || project is null)
            {
                IsAvailable = false;
                IsVisible = false;
                IsEditable = false;
                return;
            }

            var settings = project.Settings;
            var t = clip.Transform;

            FrameAspect = (double)settings.Width / settings.Height;
            X = t.X;
            Y = t.Y;
            Scale = t.Scale;
            Rotation = t.Rotation;
            Opacity = t.Opacity;
            CropLeft = t.CropLeft;
            CropTop = t.CropTop;
            CropRight = t.CropRight;
            CropBottom = t.CropBottom;
            (FullWidth, FullHeight) = TransformGeometry.BoxSize(
                clip.SourceWidth, clip.SourceHeight, settings.Width, settings.Height, 1);

            IsAvailable = true;
            IsEditable = _timeline.CanEdit(clip);
            IsVisible = _timeline.Playhead >= clip.Start && _timeline.Playhead < clip.End;
        }
    }
}
