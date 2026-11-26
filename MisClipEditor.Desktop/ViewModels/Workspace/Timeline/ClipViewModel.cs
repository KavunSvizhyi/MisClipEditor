using Avalonia.Animation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MisClipEditor.Desktop.Formatting;
using MisClipEditor.Domain.Effects;
using MisClipEditor.Domain.Media;
using MisClipEditor.Domain.Objects;
using MisClipEditor.Domain.Projects;
using System.Reflection.Metadata;
using System.Transactions;
using System.Xml.Linq;

namespace MisClipEditor.Desktop.ViewModels.Workspace.Timeline
{
    public sealed record ClipSource(
        string Name, TimeSpan Limit, bool HasAudio, bool IsStill, int Width, int Height)
    {
        public static ClipSource Describe(Clip clip, VideoProject project)
        {
            if (clip.Content is { } content)
            {
                return new ClipSource(
                    ObjectFormat.Name(content), MediaAsset.MaxStillDuration, false, true, content.Width, content.Height);
            }

            var asset = project.GetAsset(clip.AssetId);
            return new ClipSource(asset.FileName, asset.SourceLimit, asset.HasAudio && !clip.AudioRemoved, asset.IsStill, asset.Width, asset.Height);
        }
    }

    public sealed partial class ClipViewModel : ViewModelBase
    {
        private const double MinWidth = 2;
        private const double MinWidthForGrips = 16;

        private readonly Action<ClipViewModel> _select;

        public ClipViewModel(
            Clip clip, Guid trackId, TrackKind kind, ClipSource source,
            double pixelsPerSecond, Action<ClipViewModel> select, TransitionState? transition = null,
            TimeSpan transitionIn = default, TimeSpan transitionOut = default)
        {
            Id = clip.Id;
            TrackId = trackId;
            Kind = kind;
            _pixelsPerSecond = pixelsPerSecond;
            _select = select;

            Refresh(clip, source, transition, transitionIn, transitionOut);
        }

        public Guid Id { get; }
        public Guid TrackId { get; }
        public TrackKind Kind { get; }

        public bool IsVideo => Kind == TrackKind.Video;
        public bool IsAudio => Kind == TrackKind.Audio;
        public bool IsText => Kind == TrackKind.Text;

        public bool IsVisual => Kind != TrackKind.Audio;

        public bool IsObject => Content is not null;

        public string KindText => Content switch
        {
            TextContent => "Text",
            ShapeContent => "Shape",
            _ => IsStill ? "Image" : IsVideo ? "Video" : "Audio"
        };

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(TransitionInWidth))]
        [NotifyPropertyChangedFor(nameof(HasTransitionIn))]
        private TimeSpan _transitionInDuration;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(TransitionOutWidth))]
        [NotifyPropertyChangedFor(nameof(HasTransitionOut))]
        private TimeSpan _transitionOutDuration;

        public bool HasTransitionIn => TransitionInDuration > TimeSpan.Zero;
        public bool HasTransitionOut => TransitionOutDuration > TimeSpan.Zero;

        public double TransitionInWidth => Math.Min(TransitionInDuration.TotalSeconds / 2 * PixelsPerSecond, Width);
        public double TransitionOutWidth => Math.Min(TransitionOutDuration.TotalSeconds / 2 * PixelsPerSecond, Width);

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasTransition))]
        private TransitionState? _transition;

        public bool HasTransition => Transition is not null;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasSpeed))]
        [NotifyPropertyChangedFor(nameof(SpeedText))]
        private double _speed = 1;

        public bool HasSpeed => Math.Abs(Speed - 1) > 1e-9;
        public string SpeedText => $"{Speed:0.##}x";

        public TimeSpan ToTimeline(TimeSpan source) => TimeSpan.FromTicks((long)Math.Round(source.Ticks / Speed));
        public TimeSpan ToSource(TimeSpan timeline) => TimeSpan.FromTicks((long)Math.Round(timeline.Ticks * Speed));

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasKeyframes))]
        private IReadOnlyList<Keyframe> _keyframes = [];

        public bool HasKeyframes => Keyframes.Count > 0;

        [ObservableProperty]
        private string _name = string.Empty;

        [ObservableProperty]
        private TimeSpan _assetDuration;

        [ObservableProperty]
        private bool _hasAudio;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(KindText))]
        private bool _isStill;

        [ObservableProperty]
        private int _sourceWidth;

        [ObservableProperty]
        private int _sourceHeight;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsObject))]
        [NotifyPropertyChangedFor(nameof(KindText))]
        private ObjectContent? _content;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(Left))]
        [NotifyPropertyChangedFor(nameof(End))]
        private TimeSpan _start;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(Width))]
        [NotifyPropertyChangedFor(nameof(ShowGrips))]
        [NotifyPropertyChangedFor(nameof(DurationText))]
        [NotifyPropertyChangedFor(nameof(End))]
        [NotifyPropertyChangedFor(nameof(TransitionInWidth))]
        [NotifyPropertyChangedFor(nameof(TransitionOutWidth))]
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
        private ClipTransform _transform = ClipTransform.Identity;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(Left))]
        [NotifyPropertyChangedFor(nameof(Width))]
        [NotifyPropertyChangedFor(nameof(ShowGrips))]
        [NotifyPropertyChangedFor(nameof(TransitionInWidth))]
        [NotifyPropertyChangedFor(nameof(TransitionOutWidth))]
        private double _pixelsPerSecond;

        [ObservableProperty]
        private bool _isSelected;

        [ObservableProperty]
        private bool _isDragging;

        public TimeSpan End => Start + Duration;
        public double Left => Start.TotalSeconds * PixelsPerSecond;
        public double Width => Math.Max(Duration.TotalSeconds * PixelsPerSecond, MinWidth);
        public bool HasEffects => Effects.Count > 0;

        public bool ShowGrips => Width >= MinWidthForGrips;

        public string DurationText => TimeFormat.Short(Duration);

        public void Refresh(Clip clip, ClipSource source, TransitionState? transition, TimeSpan transitionIn, TimeSpan transitionOut)
        {
            Name = source.Name;
            AssetDuration = source.Limit;
            HasAudio = source.HasAudio;
            IsStill = source.IsStill;
            SourceWidth = source.Width;
            SourceHeight = source.Height;
            Content = clip.Content;

            Start = clip.TimelineStart;
            Duration = clip.Duration;
            SourceIn = clip.SourceIn;
            SourceOut = clip.SourceOut;
            Volume = clip.Volume;
            Transform = clip.Transform;
            Speed = clip.Speed;
            Transition = transition;
            TransitionInDuration = transitionIn;
            TransitionOutDuration = transitionOut;

            if (!Effects.SequenceEqual(clip.Effects))
                Effects = clip.Effects.ToArray();
            if (!Keyframes.SequenceEqual(clip.Keyframes))
                Keyframes = clip.Keyframes.ToArray();
        }

        [RelayCommand]
        private void Select() => _select(this);
    }
}
