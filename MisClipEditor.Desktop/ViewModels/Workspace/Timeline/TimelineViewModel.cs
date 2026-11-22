using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MisClipEditor.Application.Projects;
using MisClipEditor.Application.Services;
using MisClipEditor.Desktop.Services.Contracts;
using MisClipEditor.Desktop.ViewModels.Workspace.Panels;
using MisClipEditor.Domain.Common;
using MisClipEditor.Domain.Projects;
using System.Collections.ObjectModel;
using System.Diagnostics;

namespace MisClipEditor.Desktop.ViewModels.Workspace.Timeline
{
    public sealed partial class TimelineViewModel : ViewModelBase
    {
        public event Action? Synced;

        public const double MinPixelsPerSecond = 10;
        public const double MaxPixelsPerSecond = 300;
        public const double DefaultPixelsPerSecond = 50;

        private const double ZoomFactor = 1.25;
        private const double MinContentSeconds = 300;  
        private const double TrailingSeconds = 30;     
        private const double SnapPixels = 8;         

        private static readonly TimeSpan MinClipDuration = TimeSpan.FromMilliseconds(100);

        private readonly ProjectSession _session;
        private readonly TrackService _trackService;
        private readonly ClipService _clips;
        private readonly IDialogService _dialogs;
        private Guid? _projectId;

        public TimelineViewModel(
            ProjectSession session, TrackService trackService, ClipService clips, IDialogService dialogs)
        {
            _session = session;
            _trackService = trackService;
            _clips = clips;
            _dialogs = dialogs;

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
        [NotifyCanExecuteChangedFor(nameof(SplitCommand))]
        private TimeSpan _playhead;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(ContentWidth))]
        private TimeSpan _duration;

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(SplitCommand))]
        [NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
        [NotifyCanExecuteChangedFor(nameof(DuplicateCommand))]
        private ClipViewModel? _selectedClip;

        public double ContentWidth =>
            Math.Max(Duration.TotalSeconds + TrailingSeconds, MinContentSeconds) * PixelsPerSecond;

        public string ZoomText => $"{PixelsPerSecond:0} px/s";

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
        
        public void SelectClip(ClipViewModel? clip) => SelectedClip = clip;

        [RelayCommand]
        private void ClearSelection() => SelectedClip = null;

        partial void OnSelectedClipChanged(ClipViewModel? oldValue, ClipViewModel? newValue)
        {
            if (oldValue is not null) oldValue.IsSelected = false;
            if (newValue is not null) newValue.IsSelected = true;
        }

        private bool CanSplit() =>
            SelectedClip is { } clip && Playhead > clip.Start && Playhead < clip.End && CanEdit(clip);

        [RelayCommand(CanExecute = nameof(CanSplit))]
        private async Task SplitAsync()
        {
            if (SelectedClip is not { } clip) return;

            Clip? right = null;
            var ok = await TryAsync("Could not split clip",
                () => right = _clips.Split(clip.TrackId, clip.Id, Playhead));

            if (ok && right is not null)
                SelectedClip = FindClip(right.Id);
        }

        private bool CanDelete() => SelectedClip is { } clip && CanEdit(clip);

        [RelayCommand(CanExecute = nameof(CanDelete))]
        private Task DeleteAsync() =>
            SelectedClip is { } clip
                ? TryAsync("Could not delete clip", () => _clips.Remove(clip.TrackId, clip.Id))
                : Task.CompletedTask;

        private bool CanDuplicate() => SelectedClip is { } clip && CanEdit(clip);

        [RelayCommand(CanExecute = nameof(CanDuplicate))]
        private async Task DuplicateAsync()
        {
            if (SelectedClip is not { } clip) return;

            Clip? copy = null;
            var ok = await TryAsync("Could not duplicate clip",
                () => copy = _clips.Duplicate(clip.TrackId, clip.Id));

            if (ok && copy is not null)
                SelectedClip = FindClip(copy.Id);
        }

        public bool CanEdit(ClipViewModel clip) =>
            Tracks.FirstOrDefault(t => t.Id == clip.TrackId) is { IsLocked: false };

        public ClipPreview PreviewMove(ClipViewModel clip, TimeSpan proposedStart, TrackSlot slot, bool snap)
        {
            var ownIndex = IndexOfTrack(clip.TrackId);
            if (ownIndex < 0)
                return new ClipPreview(-1, proposedStart, clip.Duration, false);

            var own = Tracks[ownIndex];

            var start = Later(proposedStart, TimeSpan.Zero);
            if (snap) start = SnapMove(start, clip.Duration, clip.Id);

            if (slot.IsNewTrack)
                return new ClipPreview(-1, start, clip.Duration, IsGapAllowed(own.Kind, slot.Gap), slot.Gap, own.Kind);

            var targetIndex = slot.TrackIndex;
            var target = targetIndex >= 0 && targetIndex < Tracks.Count ? Tracks[targetIndex] : own;

            if (target.Kind != own.Kind || (target.Id != own.Id && target.IsLocked))
            {
                target = own;
                targetIndex = ownIndex;
            }

            return new ClipPreview(targetIndex, start, clip.Duration, IsFree(target, start, clip.Duration, clip.Id));
        }

        private int IndexOfTrack(Guid id)
        {
            for (var i = 0; i < Tracks.Count; i++)
            {
                if (Tracks[i].Id == id) return i;
            }

            return -1;
        }

        public ClipPreview PreviewTrimStart(ClipViewModel clip, TimeSpan proposedStart, bool snap)
        {
            var track = Tracks.First(t => t.Id == clip.TrackId);

            var previousEnd = track.Clips
                .Where(c => c.Id != clip.Id && c.Start < clip.Start)
                .Select(c => c.End)
                .DefaultIfEmpty(TimeSpan.Zero)
                .Max();

            var min = clip.IsStill
                ? previousEnd
                : Later(previousEnd, Later(TimeSpan.Zero, clip.Start - clip.SourceIn));
            var max = Later(min, clip.End - MinClipDuration);

            var start = snap ? SnapMove(proposedStart, TimeSpan.Zero, clip.Id) : proposedStart;
            start = Clamp(start, min, max);

            return new ClipPreview(Tracks.IndexOf(track), start, clip.End - start, true);
        }

        public ClipPreview PreviewTrimEnd(ClipViewModel clip, TimeSpan proposedEnd, bool snap)
        {
            var track = Tracks.First(t => t.Id == clip.TrackId);

            var nextStart = track.Clips
                .Where(c => c.Id != clip.Id && c.Start > clip.Start)
                .Select(c => c.Start)
                .DefaultIfEmpty(TimeSpan.MaxValue)
                .Min();

            var sourceLimit = clip.Start + (clip.AssetDuration - clip.SourceIn);
            var max = Earlier(nextStart, sourceLimit);
            var min = Earlier(clip.Start + MinClipDuration, max);

            var end = snap ? SnapMove(proposedEnd, TimeSpan.Zero, clip.Id) : proposedEnd;
            end = Clamp(end, min, max);

            return new ClipPreview(Tracks.IndexOf(track), clip.Start, end - clip.Start, true);
        }

        private static int Rank(TrackKind kind) => kind switch
        {
            TrackKind.Text => 0,
            TrackKind.Video => 1,
            _ => 2
        };

        private bool IsGapAllowed(TrackKind kind, int gap)
        {
            var min = Tracks.Count(t => Rank(t.Kind) < Rank(kind));
            var max = min + Tracks.Count(t => t.Kind == kind);
            return gap >= min && gap <= max;
        }

        private async Task RemoveTrackAsync(TrackViewModel track)
        {
            const string title = "Could not delete track";

            if (track.IsLocked)
            {
                await _dialogs.ShowErrorAsync(title, "The track is locked. Unlock it first.");
                return;
            }

            if (track.Clips.Count > 0)
            {
                await _dialogs.ShowErrorAsync(title,
                    "The track contains clips. Delete them or move them to another track.");
                return;
            }

            await TryAsync(title, () => _trackService.Remove(track.Id));
        }

        public ClipPreview PreviewDrop(MediaAssetViewModel asset, TimeSpan proposedStart, TrackSlot slot, bool snap)
        {
            var start = Later(proposedStart, TimeSpan.Zero);
            if (snap) start = SnapMove(start, asset.Length, null);

            var kind = asset.TargetTrack;

            if (slot.IsNewTrack)
                return new ClipPreview(-1, start, asset.Length, IsGapAllowed(kind, slot.Gap), slot.Gap, kind);

            var target = Tracks.ElementAtOrDefault(slot.TrackIndex);
            if (target is null)
                return new ClipPreview(-1, start, asset.Length, false);

            var valid = target.Kind == kind
                        && !target.IsLocked
                        && IsFree(target, start, asset.Length, null);

            return new ClipPreview(slot.TrackIndex, start, asset.Length, valid);
        }

        public async Task CommitMoveAsync(ClipViewModel clip, ClipPreview preview)
        {
            if (!preview.IsValid) return;

            if (preview.IsNewTrack)
            {
                await TryAsync("Could not move clip", () =>
                    _clips.MoveToNewTrack(clip.TrackId, clip.Id, preview.NewTrackGap, preview.Start));
                return;
            }

            if (Tracks.ElementAtOrDefault(preview.TrackIndex) is not { } target) return;
            if (target.Id == clip.TrackId && preview.Start == clip.Start) return;

            await TryAsync("Could not move clip", () =>
            {
                if (target.Id == clip.TrackId)
                    _clips.Move(clip.TrackId, clip.Id, preview.Start);
                else
                    _clips.MoveToTrack(clip.TrackId, clip.Id, target.Id, preview.Start);
            });
        }

        public Task CommitTrimStartAsync(ClipViewModel clip, ClipPreview preview)
        {
            if (preview.Start == clip.Start) return Task.CompletedTask;

            var sourceIn = clip.IsStill ? TimeSpan.Zero : clip.SourceIn + (preview.Start - clip.Start);
            var sourceOut = clip.IsStill ? clip.End - preview.Start : clip.SourceOut;

            return TryAsync("Could not trim clip", () =>
                _clips.Trim(clip.TrackId, clip.Id, preview.Start, sourceIn, sourceOut));
        }

        public Task CommitTrimEndAsync(ClipViewModel clip, ClipPreview preview)
        {
            if (preview.Duration == clip.Duration) return Task.CompletedTask;

            var sourceOut = clip.SourceIn + preview.Duration;
            return TryAsync("Could not trim clip", () =>
                _clips.Trim(clip.TrackId, clip.Id, clip.SourceIn, sourceOut));
        }

        public async Task CommitDropAsync(MediaAssetViewModel asset, ClipPreview preview)
        {
            if (!preview.IsValid) return;

            Clip? added = null;
            bool ok;

            if (preview.IsNewTrack)
            {
                ok = await TryAsync("Could not add clip", () =>
                    added = _clips.AddOnNewTrack(asset.Id, preview.NewTrackGap, preview.Start));
            }
            else
            {
                if (Tracks.ElementAtOrDefault(preview.TrackIndex) is not { } target) return;

                ok = await TryAsync("Could not add clip", () =>
                    added = _clips.Add(target.Id, asset.Id, preview.Start));
            }

            if (ok && added is not null)
                SelectedClip = FindClip(added.Id);
        }

        public bool ZoomBySteps(double steps)
        {
            var target = Math.Clamp(
                PixelsPerSecond * Math.Pow(ZoomFactor, steps),
                MinPixelsPerSecond,
                MaxPixelsPerSecond);

            if (Math.Abs(target - PixelsPerSecond) < 1e-9) return false;

            PixelsPerSecond = target;
            return true;
        }

        public void SelectClipById(Guid id) => SelectedClip = FindClip(id);

        private async Task<bool> TryAsync(string title, Action action)
        {
            try
            {
                action();
                return true;
            }
            catch (DomainException e)
            {
                await _dialogs.ShowErrorAsync(title, e.Message);
                return false;
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                await _dialogs.ShowErrorAsync(title, $"Unexpected error: {e.Message}");
                return false;
            }
        }

        public Task ReportErrorAsync(string title, Exception e) =>
            _dialogs.ShowErrorAsync(title, $"{e.GetType().Name}: {e.Message}");

        private ClipViewModel? FindClip(Guid id) =>
            Tracks.SelectMany(t => t.Clips).FirstOrDefault(c => c.Id == id);

        private static bool IsFree(TrackViewModel track, TimeSpan start, TimeSpan duration, Guid? ignoreId) =>
            start >= TimeSpan.Zero &&
            track.Clips.All(c => c.Id == ignoreId || start >= c.End || start + duration <= c.Start);

        private TimeSpan SnapMove(TimeSpan start, TimeSpan duration, Guid? ignoreId)
        {
            var best = start;
            var bestDistance = SnapPixels / PixelsPerSecond;   // у секундах

            foreach (var point in SnapPoints(ignoreId))
            {
                var d = Math.Abs((point - start).TotalSeconds);
                if (d < bestDistance) { best = point; bestDistance = d; }

                if (duration <= TimeSpan.Zero) continue;

                d = Math.Abs((point - (start + duration)).TotalSeconds);
                if (d < bestDistance) { best = point - duration; bestDistance = d; }
            }

            return Later(best, TimeSpan.Zero);
        }

        private IEnumerable<TimeSpan> SnapPoints(Guid? ignoreId)
        {
            yield return TimeSpan.Zero;
            yield return Playhead;

            foreach (var track in Tracks)
            {
                foreach (var clip in track.Clips)
                {
                    if (clip.Id == ignoreId) continue;
                    yield return clip.Start;
                    yield return clip.End;
                }
            }
        }

        private static TimeSpan Later(TimeSpan a, TimeSpan b) => a > b ? a : b;
        private static TimeSpan Earlier(TimeSpan a, TimeSpan b) => a < b ? a : b;
        private static TimeSpan Clamp(TimeSpan value, TimeSpan min, TimeSpan max) =>
            value < min ? min : value > max ? max : value;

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
                RefreshCommands();
                Synced?.Invoke();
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

            for (var i = 0; i < domainTracks.Count; i++)
            {
                var track = domainTracks[i];
                var vm = Tracks.FirstOrDefault(t => t.Id == track.Id);

                if (vm is null)
                {
                    vm = new TrackViewModel(track, _trackService, SelectClip, RemoveTrackAsync);
                    Tracks.Insert(i, vm);
                }
                else
                {
                    var current = Tracks.IndexOf(vm);
                    if (current != i) Tracks.Move(current, i);
                }

                vm.Sync(track, project, PixelsPerSecond);
            }

            Duration = project.Timeline.Duration;

            if (SelectedClip is not null)
                SelectedClip = FindClip(SelectedClip.Id);

            RefreshCommands();
            Synced?.Invoke();
        }

        private void RefreshCommands()
        {
            SplitCommand.NotifyCanExecuteChanged();
            DeleteCommand.NotifyCanExecuteChanged();
            DuplicateCommand.NotifyCanExecuteChanged();
        }
    }
}
