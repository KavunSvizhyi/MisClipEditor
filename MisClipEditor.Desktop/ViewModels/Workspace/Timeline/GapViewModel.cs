using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace MisClipEditor.Desktop.ViewModels.Workspace.Timeline
{
    public sealed partial class GapViewModel : ViewModelBase
    {
        private const double MinButtonWidth = 24;

        private readonly Func<GapViewModel, Task> _remove;

        public GapViewModel(
            Guid trackId, TimeSpan start, TimeSpan end, bool canRemove, double pixelsPerSecond,
            Func<GapViewModel, Task> remove)
        {
            TrackId = trackId;
            Start = start;
            End = end;
            CanRemove = canRemove;
            _pixelsPerSecond = pixelsPerSecond;
            _remove = remove;
        }

        public Guid TrackId { get; }
        public TimeSpan Start { get; }
        public TimeSpan End { get; }
        public bool CanRemove { get; }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(Left))]
        [NotifyPropertyChangedFor(nameof(Width))]
        [NotifyPropertyChangedFor(nameof(FitsButton))]
        private double _pixelsPerSecond;

        public double Left => Start.TotalSeconds * PixelsPerSecond;
        public double Width => (End - Start).TotalSeconds * PixelsPerSecond;
        public bool FitsButton => Width >= MinButtonWidth;

        [RelayCommand]
        private Task Remove() => _remove(this);
    }
}
