using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MisClipEditor.Application.Projects;
using MisClipEditor.Application.Services;
using MisClipEditor.Desktop.Formatting;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;

namespace MisClipEditor.Desktop.ViewModels.Workspace.Timeline
{
    public sealed partial class TimelineViewModel : ViewModelBase
    {
        public const double MinPixelsPerSecond = 10;
        public const double MaxPixelsPerSecond = 300;
        public const double DefaultPixelsPerSecond = 50;

        private const double ZoomFactor = 1.25;
        private const double MinContentSeconds = 300;  
        private const double TrailingSeconds = 30; 

        private readonly ProjectSession _session;
        private readonly TrackService _trackService;
        private Guid? _projectId;

        public TimelineViewModel(ProjectSession session, TrackService trackService)
        {
            _session = session;
            _trackService = trackService;

            _session.Changed += Sync;
            Sync();
        }

        public ObservableCollection<TrackViewModel> Tracks { get; } = [];

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(ContentWidth))]
        [NotifyPropertyChangedFor(nameof(ZoomText))]
        [NotifyCanExecuteChangedFor(nameof(ZoomInCommand))]
        [NotifyCanExecuteChangedFor(nameof(ZoomOutCommand))]
        private double _pixelsPerSecond = DefaultPixelsPerSecond;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(PlayheadText))]
        private TimeSpan _playhead;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(ContentWidth))]
        private TimeSpan _duration;

        [ObservableProperty]
        private ClipViewModel? _selectedClip;

        public double ContentWidth =>
            Math.Max(Duration.TotalSeconds + TrailingSeconds, MinContentSeconds) * PixelsPerSecond;

        public string ZoomText => $"{PixelsPerSecond:0} px/с";
        public string PlayheadText => TimeFormat.Precise(Playhead);

        // Масштаб

        private bool CanZoomIn() => PixelsPerSecond < MaxPixelsPerSecond;
        private bool CanZoomOut() => PixelsPerSecond > MinPixelsPerSecond;

        [RelayCommand(CanExecute = nameof(CanZoomIn))]
        private void ZoomIn() =>
            PixelsPerSecond = Math.Min(MaxPixelsPerSecond, PixelsPerSecond * ZoomFactor);

        [RelayCommand(CanExecute = nameof(CanZoomOut))]
        private void ZoomOut() =>
            PixelsPerSecond = Math.Max(MinPixelsPerSecond, PixelsPerSecond / ZoomFactor);

        partial void OnPixelsPerSecondChanged(double value)
        {
            foreach (var track in Tracks)
                track.SetPixelsPerSecond(value);
        }

        // Виділення 

        public void SelectClip(ClipViewModel? clip) => SelectedClip = clip;

        [RelayCommand]
        private void ClearSelection() => SelectedClip = null;

        partial void OnSelectedClipChanged(ClipViewModel? oldValue, ClipViewModel? newValue)
        {
            if (oldValue is not null) oldValue.IsSelected = false;
            if (newValue is not null) newValue.IsSelected = true;
        }

        // Синхронізація з проєктом

        private void Sync()
        {
            var project = _session.Current;

            if (project is null)
            {
                Tracks.Clear();
                SelectedClip = null;
                Playhead = TimeSpan.Zero;
                Duration = TimeSpan.Zero;
                _projectId = null;
                return;
            }

            if (_projectId != project.Id)
            {
                Tracks.Clear();
                SelectedClip = null;
                Playhead = TimeSpan.Zero;
                _projectId = project.Id;
            }

            var domainTracks = project.Timeline.Tracks;

            for (var i = Tracks.Count - 1; i >= 0; i--)
            {
                var id = Tracks[i].Id;
                if (domainTracks.All(t => t.Id != id))
                    Tracks.RemoveAt(i);
            }

            foreach (var track in domainTracks)
            {
                var vm = Tracks.FirstOrDefault(t => t.Id == track.Id);
                if (vm is null)
                {
                    vm = new TrackViewModel(track, _trackService, SelectClip);
                    Tracks.Add(vm);
                }

                vm.Sync(track, project, PixelsPerSecond);
            }

            Duration = project.Timeline.Duration;

            if (SelectedClip is not null && !Tracks.Any(t => t.Clips.Contains(SelectedClip)))
                SelectedClip = null;
        }
    }
}
