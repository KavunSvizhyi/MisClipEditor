using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MisClipEditor.Desktop.Formatting;
using MisClipEditor.Domain.Projects;

namespace MisClipEditor.Desktop.ViewModels.Workspace.Timeline
{
    public sealed partial class ClipViewModel : ViewModelBase
    {
        private const double MinWidth = 2;

        private readonly Action<ClipViewModel> _select;

        public ClipViewModel(
            Clip clip, Guid trackId, TrackKind kind, string name, double pixelsPerSecond,
            Action<ClipViewModel> select)
        {
            Id = clip.Id;
            TrackId = trackId;
            IsVideo = kind == TrackKind.Video;
            Name = name;
            _pixelsPerSecond = pixelsPerSecond;
            _select = select;

            Refresh(clip);
        }

        public Guid Id { get; }
        public Guid TrackId { get; }
        public bool IsVideo { get; }
        public bool IsAudio => !IsVideo;
        public string Name { get; }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(Left))]
        private TimeSpan _start;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(Width))]
        [NotifyPropertyChangedFor(nameof(DurationText))]
        private TimeSpan _duration;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(Left))]
        [NotifyPropertyChangedFor(nameof(Width))]
        private double _pixelsPerSecond;

        [ObservableProperty]
        private bool _isSelected;

        public double Left => Start.TotalSeconds * PixelsPerSecond;
        public double Width => Math.Max(Duration.TotalSeconds * PixelsPerSecond, MinWidth);
        public string DurationText => TimeFormat.Short(Duration);

        public void Refresh(Clip clip)
        {
            Start = clip.TimelineStart;
            Duration = clip.Duration;
        }

        [RelayCommand]
        private void Select() => _select(this);
    }
}
