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
        private double _boxWidth;

        [ObservableProperty]
        private double _boxHeight;

        private ClipTransform? Current => _timeline.SelectedClip is { IsVideo: true } clip ? clip.Transform : null;

        public void Apply(double x, double y, double scale, double rotation)
        {
            if (Current is { } t)
                Commit(t with { X = x, Y = y, Scale = scale, Rotation = rotation });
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

        [RelayCommand]
        private void Reset() => Commit(ClipTransform.Identity);

        [RelayCommand]
        private void FillFrame()
        {
            if (_timeline.SelectedClip is not { IsVideo: true } clip || _session.Current is not { } project) return;

            var settings = project.Settings;
            var cover = TransformGeometry.CoverScale(clip.SourceWidth, clip.SourceHeight, settings.Width, settings.Height);

            Commit(new ClipTransform(0, 0, cover, 0, clip.Transform.Opacity));
        }

        public void PickAt(double fx, double fy)
        {
            if (_session.Current is not { } project) return;

            var settings = project.Settings;
            var playhead = _timeline.Playhead;

            // Tracks[0] це верхня доріжка, тож перший збіг і є верхнім об'єктом
            foreach (var track in _timeline.Tracks)
            {
                if (track.Kind != TrackKind.Video) continue;

                foreach (var clip in track.Clips)
                {
                    if (playhead < clip.Start || playhead >= clip.End) continue;

                    var t = clip.Transform;
                    var (width, height) = TransformGeometry.BoxSize(
                        clip.SourceWidth, clip.SourceHeight, settings.Width, settings.Height, t.Scale);

                    if (!TransformGeometry.Contains(
                            fx, fy, t.X, t.Y, width, height, t.Rotation, settings.Width, settings.Height))
                        continue;

                    _timeline.SelectClip(clip);
                    return;
                }
            }

            _timeline.SelectClip(null);
        }

        private void Commit(ClipTransform value)
        {
            if (_timeline.SelectedClip is not { IsVideo: true } clip) return;

            var next = new ClipTransform(
                Math.Round(Math.Clamp(value.X, -TransformLimits.MaxOffset, TransformLimits.MaxOffset), 3),
                Math.Round(Math.Clamp(value.Y, -TransformLimits.MaxOffset, TransformLimits.MaxOffset), 3),
                Math.Round(Math.Clamp(value.Scale, TransformLimits.MinScale, TransformLimits.MaxScale), 3),
                Math.Round(Math.Clamp(value.Rotation, -TransformLimits.MaxRotation, TransformLimits.MaxRotation), 1),
                Math.Round(Math.Clamp(value.Opacity, TransformLimits.MinOpacity, TransformLimits.MaxOpacity), 3));

            if (next == clip.Transform) return;

            try
            {
                _clips.SetTransform(clip.TrackId, clip.Id, next);  
            }
            catch (DomainException e)
            {
                _ = _dialogs.ShowErrorAsync("Не вдалося змінити об'єкт", e.Message);
                Refresh();
            }
        }

        private void Refresh()
        {
            var clip = _timeline.SelectedClip;
            var project = _session.Current;

            if (clip is not { IsVideo: true } || project is null)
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
            (BoxWidth, BoxHeight) = TransformGeometry.BoxSize(
                clip.SourceWidth, clip.SourceHeight, settings.Width, settings.Height, t.Scale);

            IsAvailable = true;
            IsEditable = _timeline.CanEdit(clip);
            IsVisible = _timeline.Playhead >= clip.Start && _timeline.Playhead < clip.End;
        }
    }
}
