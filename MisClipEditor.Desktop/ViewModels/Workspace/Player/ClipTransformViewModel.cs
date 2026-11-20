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
        private double _boxWidth;

        [ObservableProperty]
        private double _boxHeight;

        private ClipTransform? Current => _timeline.SelectedClip is { IsVideo: true } clip ? clip.Transform : null;

        public void Apply(double x, double y, double scale)
        {
            if (_timeline.SelectedClip is not { IsVideo: true } clip) return;

            var next = new ClipTransform(
                Math.Round(Math.Clamp(x, -TransformLimits.MaxOffset, TransformLimits.MaxOffset), 3),
                Math.Round(Math.Clamp(y, -TransformLimits.MaxOffset, TransformLimits.MaxOffset), 3),
                Math.Round(Math.Clamp(scale, TransformLimits.MinScale, TransformLimits.MaxScale), 3));

            if (next == clip.Transform) return;

            try
            {
                _clips.SetTransform(clip.TrackId, clip.Id, next);   
            }
            catch (DomainException e)
            {
                _ = _dialogs.ShowErrorAsync("Не вдалося змінити положення", e.Message);
                Refresh();
            }
        }

        public void SetX(double value)
        {
            if (Current is { } t) Apply(value, t.Y, t.Scale);
        }

        public void SetY(double value)
        {
            if (Current is { } t) Apply(t.X, value, t.Scale);
        }

        public void SetScale(double value)
        {
            if (Current is { } t) Apply(t.X, t.Y, value);
        }

        [RelayCommand]
        private void Reset() => Apply(0, 0, 1);

        [RelayCommand]
        private void FillFrame()
        {
            if (_timeline.SelectedClip is not { IsVideo: true } clip || _session.Current is not { } project) return;

            var settings = project.Settings;
            Apply(0, 0, TransformGeometry.CoverScale(clip.SourceWidth, clip.SourceHeight, settings.Width, settings.Height));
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

            FrameAspect = (double)settings.Width / settings.Height;
            X = clip.Transform.X;
            Y = clip.Transform.Y;
            Scale = clip.Transform.Scale;
            (BoxWidth, BoxHeight) = TransformGeometry.BoxSize(
                clip.SourceWidth, clip.SourceHeight, settings.Width, settings.Height, clip.Transform.Scale);

            IsAvailable = true;
            IsEditable = _timeline.CanEdit(clip);
            IsVisible = _timeline.Playhead >= clip.Start && _timeline.Playhead < clip.End;
        }
    }
}
