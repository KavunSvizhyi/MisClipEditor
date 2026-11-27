using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MisClipEditor.Application.Services;
using MisClipEditor.Domain.Projects;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;
using System.Xml.Linq;

namespace MisClipEditor.Desktop.ViewModels.Workspace.Timeline
{
    public sealed partial class TrackViewModel : ViewModelBase
    {
        private readonly TrackService _tracks;
        private readonly Action<ClipViewModel> _selectClip;
        private readonly Func<TrackViewModel, Task> _remove;
        private static readonly TimeSpan MinGap = TimeSpan.FromMilliseconds(1);

        private readonly Func<GapViewModel, Task> _removeGap;

        public TrackViewModel(
            Track track, TrackService tracks, 
            Action<ClipViewModel> selectClip,
            Func<TrackViewModel, Task> remove, 
            Func<GapViewModel, Task> removeGap)
        {
            Id = track.Id;
            Kind = track.Kind;
            _tracks = tracks;
            _selectClip = selectClip;
            _remove = remove;
            _removeGap = removeGap;
        }

        private double _scale = 50;
        private TimeSpan? _highlightCenter;
        private TimeSpan _highlightDuration;

        public bool HasHighlight => _highlightCenter is not null;
        public double HighlightLeft => _highlightCenter is { } c ? (c - _highlightDuration / 2).TotalSeconds * _scale : 0;
        public double HighlightWidth => Math.Max(_highlightDuration.TotalSeconds * _scale, 2);

        public void SetHighlight(TimeSpan? center, TimeSpan duration)
        {
            if (_highlightCenter == center && _highlightDuration == duration) return;

            _highlightCenter = center;
            _highlightDuration = duration;
            NotifyHighlight();
        }

        private void SetScale(double pixelsPerSecond)
        {
            if (Math.Abs(_scale - pixelsPerSecond) < 1e-9) return;

            _scale = pixelsPerSecond;
            NotifyHighlight();
        }

        private void NotifyHighlight()
        {
            OnPropertyChanged(nameof(HasHighlight));
            OnPropertyChanged(nameof(HighlightLeft));
            OnPropertyChanged(nameof(HighlightWidth));
        }

        public Guid Id { get; }
        public TrackKind Kind { get; }
        public bool IsText => Kind == TrackKind.Text;
        public string KindText => Kind switch
        {
            TrackKind.Video => "Video",
            TrackKind.Text => "Text",
            _ => "Audio"
        };
        public ObservableCollection<GapViewModel> Gaps { get; } = [];
        public bool HasGaps => Gaps.Count > 0;

        [ObservableProperty]
        private string _name = string.Empty;

        [ObservableProperty]
        private bool _isMuted;

        [ObservableProperty]
        private bool _isLocked;

        [ObservableProperty]
        private bool _isRenaming;

        [ObservableProperty]
        private string _renameText = string.Empty;

        [RelayCommand]
        private void BeginRename()
        {
            RenameText = Name;
            IsRenaming = true;
        }

        [RelayCommand]
        private void CommitRename()
        {
            if (!IsRenaming) return;
            IsRenaming = false;

            var name = RenameText.Trim();
            if (name.Length == 0 || name == Name) return;

            _tracks.Update(Id, name: name);   
        }

        [RelayCommand]
        private void CancelRename() => IsRenaming = false;

        public ObservableCollection<ClipViewModel> Clips { get; } = [];

        [RelayCommand]
        private void ToggleMute() => _tracks.Update(Id, isMuted: !IsMuted);

        [RelayCommand]
        private void ToggleLock() => _tracks.Update(Id, isLocked: !IsLocked);

        [RelayCommand]
        private Task Remove() => _remove(this);

        private void RebuildGaps(double pixelsPerSecond)
        {
            var found = new List<(TimeSpan Start, TimeSpan End)>();
            var cursor = TimeSpan.Zero;

            foreach (var clip in Clips.OrderBy(c => c.Start))
            {
                if (clip.Start - cursor > MinGap)
                    found.Add((cursor, clip.Start));

                if (clip.End > cursor)
                    cursor = clip.End;
            }

            var canRemove = !IsLocked;
            var unchanged = found.Count == Gaps.Count
                            && found.Select((g, i) =>
                                g.Start == Gaps[i].Start && g.End == Gaps[i].End && Gaps[i].CanRemove == canRemove)
                                .All(same => same);

            if (unchanged) return;

            Gaps.Clear();
            foreach (var (start, end) in found)
                Gaps.Add(new GapViewModel(Id, start, end, canRemove, pixelsPerSecond, _removeGap));
        }

        public void Sync(Track track, VideoProject project, double pixelsPerSecond)
        {
            SetScale(pixelsPerSecond);

            Name = track.Name;
            IsMuted = track.IsMuted;
            IsLocked = track.IsLocked;

            for (var i = Clips.Count - 1; i >= 0; i--)
            {
                var id = Clips[i].Id;
                if (track.Clips.All(c => c.Id != id))
                    Clips.RemoveAt(i);
            }

            var links = project.GetTransitionLinks(track);
            var incoming = links.ToDictionary(l => l.To.Id);
            var outgoing = links.ToDictionary(l => l.From.Id);

            foreach (var clip in track.Clips)
            {
                var source = ClipSource.Describe(clip, project);

                incoming.TryGetValue(clip.Id, out var inLink);
                outgoing.TryGetValue(clip.Id, out var outLink);

                var state = inLink is null
                    ? null
                    : new TransitionState(inLink.Type, inLink.Duration, project.MaxTransitionDuration(track.Id, clip.Id));

                var existing = Clips.FirstOrDefault(c => c.Id == clip.Id);
                if (existing is not null)
                {
                    existing.Refresh(clip, source, state, inLink?.Duration ?? default, outLink?.Duration ?? default);
                    continue;
                }

                Clips.Add(new ClipViewModel(
                    clip, Id, Kind, source, pixelsPerSecond, _selectClip,
                    state, inLink?.Duration ?? default, outLink?.Duration ?? default));
            }
            RebuildGaps(pixelsPerSecond);
        }

        public void SetPixelsPerSecond(double pixelsPerSecond)
        {
            SetScale(pixelsPerSecond);

            foreach (var clip in Clips)
                clip.PixelsPerSecond = pixelsPerSecond;

            foreach (var gap in Gaps)
                gap.PixelsPerSecond = pixelsPerSecond;
        }
    }
}
