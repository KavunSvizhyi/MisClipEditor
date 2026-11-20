using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MisClipEditor.Desktop.Formatting;
using MisClipEditor.Domain.Effects;
using MisClipEditor.Domain.Projects;

namespace MisClipEditor.Desktop.ViewModels.Workspace.Timeline
{
    public sealed partial class ClipViewModel : ViewModelBase
    {
        private const double MinWidth = 2;
        private const double MinWidthForGrips = 16;

        private readonly Action<ClipViewModel> _select;

        public ClipViewModel(
            Clip clip, Guid trackId, TrackKind kind, 
            string name, TimeSpan assetDuration, bool hasAudio,
            int sourceWidth, int sourceHeight,
            double pixelsPerSecond, Action<ClipViewModel> select)
        {
            Id = clip.Id;
            TrackId = trackId;
            IsVideo = kind == TrackKind.Video;
            Name = name;
            AssetDuration = assetDuration;
            HasAudio = hasAudio;
            _pixelsPerSecond = pixelsPerSecond;
            _select = select;
            SourceWidth = sourceWidth;
            SourceHeight = sourceHeight;

            Refresh(clip);
        }

        public Guid Id { get; }
        public Guid TrackId { get; }
        public bool IsVideo { get; }
        public bool IsAudio => !IsVideo;
        public string Name { get; }

        public TimeSpan AssetDuration { get; }

        public bool HasAudio { get; }

        public int SourceWidth { get; }
        public int SourceHeight { get; }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(Left))]
        [NotifyPropertyChangedFor(nameof(End))]
        private TimeSpan _start;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(Width))]
        [NotifyPropertyChangedFor(nameof(ShowGrips))]
        [NotifyPropertyChangedFor(nameof(DurationText))]
        [NotifyPropertyChangedFor(nameof(End))]
        private TimeSpan _duration;

        [ObservableProperty]
        private TimeSpan _sourceIn;

        [ObservableProperty]
        private TimeSpan _sourceOut;

        [ObservableProperty]
        private double _volume = 1;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasEffects))]
        private IReadOnlyList<ClipEffect> _effects = [];

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(Left))]
        [NotifyPropertyChangedFor(nameof(Width))]
        [NotifyPropertyChangedFor(nameof(ShowGrips))]
        private double _pixelsPerSecond;

        [ObservableProperty]
        private bool _isSelected;

        [ObservableProperty]
        private bool _isDragging;

        [ObservableProperty]
        private ClipTransform _transform = ClipTransform.Identity;

        public TimeSpan End => Start + Duration;
        public double Left => Start.TotalSeconds * PixelsPerSecond;
        public double Width => Math.Max(Duration.TotalSeconds * PixelsPerSecond, MinWidth);
        public bool HasEffects => Effects.Count > 0;

        public bool ShowGrips => Width >= MinWidthForGrips;

        public string DurationText => TimeFormat.Short(Duration);

        public void Refresh(Clip clip)
        {
            Start = clip.TimelineStart;
            Duration = clip.Duration;
            SourceIn = clip.SourceIn;
            SourceOut = clip.SourceOut;
            Volume = clip.Volume;
            Transform = clip.Transform;

            if (!Effects.SequenceEqual(clip.Effects))
                Effects = clip.Effects.ToArray();
        }

        [RelayCommand]
        private void Select() => _select(this);
    }
}
