using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MisClipEditor.Application.Projects;
using MisClipEditor.Application.Services;
using MisClipEditor.Desktop.Services.Contracts;
using MisClipEditor.Domain.Common;
using MisClipEditor.Domain.Projects;
using System.Collections.ObjectModel;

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
        private readonly ClipClipboard _clipboard;
        private readonly AudioExtractionService _extraction;

        public TimelineViewModel(
            ProjectSession session, TrackService trackService, ClipService clips, IDialogService dialogs, ClipClipboard clipboard, AudioExtractionService extraction)
        {
            _session = session;
            _trackService = trackService;
            _clips = clips;
            _dialogs = dialogs;
            _clipboard = clipboard;
            _extraction = extraction;
            _clipboard.Changed += RefreshCommands;

            _session.Changed += Sync;
            Sync();
        }

        public ObservableCollection<TrackViewModel> Tracks { get; } = [];

        private static readonly TimeSpan DefaultTransitionLength = TimeSpan.FromSeconds(1);
        private const double JointReachPixels = 40;

        private (Guid? TrackId, TimeSpan Center, TimeSpan Duration) _panelHighlight;
        private (Guid? TrackId, TimeSpan Center, TimeSpan Duration)? _dropHighlight;

        public TransitionJoint? FindTransitionJoint(int trackIndex, TimeSpan time)
        {
            if (_session.Current is not { } project || trackIndex < 0 || trackIndex >= Tracks.Count) return null;

            var trackId = Tracks[trackIndex].Id;
            var reach = TimeSpan.FromSeconds(JointReachPixels / PixelsPerSecond);

            return project.GetTransitionJoints()
                .Where(j => j.TrackId == trackId && (j.Center - time).Duration() <= reach)
                .OrderBy(j => (j.Center - time).Duration())
                .FirstOrDefault();
        }

        public void ShowTransitionDrop(TransitionJoint? joint)
        {
            Guid? trackId = joint?.TrackId;
            var center = joint?.Center ?? TimeSpan.Zero;
            var duration = joint is null
                ? TimeSpan.Zero
                : (joint.Max < DefaultTransitionLength ? joint.Max : DefaultTransitionLength);

            _dropHighlight = (trackId, center, duration);
            ApplyHighlights();
        }

        public void ClearTransitionDrop()
        {
            _dropHighlight = null;
            ApplyHighlights();
        }

        public async Task CommitTransitionDropAsync(TransitionJoint joint, TransitionType type)
        {
            var ok = await TryAsync("Could not add the transition",
                () => _clips.AddTransition(joint.TrackId, joint.ToClipId, type));

            if (ok) SelectByIds([joint.ToClipId]);
        }

        private void ApplyHighlights()
        {
            var highlight = _dropHighlight ?? _panelHighlight;

            foreach (var track in Tracks)
                track.SetHighlight(highlight.TrackId == track.Id ? highlight.Center : null, highlight.Duration);
        }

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

        private readonly List<ClipViewModel> _selection = [];
        private Guid? _anchorId;

        public event Action? SelectionChanged;

        public IReadOnlyList<ClipViewModel> SelectedClips => _selection;

        public ClipViewModel? SelectedClip => _selection.Count == 1 ? _selection[0] : null;

        public int SelectionCount => _selection.Count;
        public string SelectionText => _selection.Count > 1 ? $"{_selection.Count} clips selected" : string.Empty;

        public void SetTransitionPreview(Guid? trackId, TimeSpan center, TimeSpan duration)
        {
            _panelHighlight = (trackId, center, duration);
            ApplyHighlights();
        }

        public void SelectClip(ClipViewModel? clip)
        {
            _anchorId = clip?.Id;

            if (clip is null) SetSelection([]);
            else SetSelection([clip]);
        }

        public void SelectClipById(Guid id) => SelectByIds([id]);

        public void SelectClips(IReadOnlyList<ClipViewModel> clips) => SetSelection(clips);

        public void ToggleClipSelection(ClipViewModel clip)
        {
            var next = _selection.ToList();

            if (!next.Remove(clip))
            {
                next.Add(clip);
                _anchorId = clip.Id;
            }

            SetSelection(next);
        }

        public void SelectRangeTo(ClipViewModel clip)
        {
            var track = Tracks.FirstOrDefault(t => t.Id == clip.TrackId);
            if (track is null) return;

            var row = track.Clips.OrderBy(c => c.Start).ToList();
            var clicked = row.IndexOf(clip);

            var anchor = row.FindIndex(c => c.Id == _anchorId);
            if (anchor < 0)
            {
                anchor = row.Select((c, i) => (Clip: c, Index: i))
                    .Where(x => _selection.Contains(x.Clip))
                    .OrderBy(x => Math.Abs(x.Index - clicked))
                    .Select(x => x.Index)
                    .DefaultIfEmpty(-1)
                    .First();
            }

            var next = _selection.ToList();

            if (anchor < 0)
            {
                if (!next.Contains(clip)) next.Add(clip);
                _anchorId = clip.Id;
            }
            else
            {
                var from = Math.Min(anchor, clicked);
                var to = Math.Max(anchor, clicked);

                foreach (var c in row.Skip(from).Take(to - from + 1))
                {
                    if (!next.Contains(c)) next.Add(c);
                }
            }

            SetSelection(next);
        }

        [RelayCommand]
        private void SelectAll()
        {
            var all = Tracks.SelectMany(t => t.Clips).ToList();
            _anchorId = all.FirstOrDefault()?.Id;
            SetSelection(all);
        }

        [RelayCommand]
        private void ClearSelection()
        {
            _anchorId = null;
            SetSelection([]);
        }

        private void SelectByIds(IEnumerable<Guid> ids)
        {
            var clips = ids.Select(FindClip).OfType<ClipViewModel>().ToList();
            _anchorId = clips.FirstOrDefault()?.Id;
            SetSelection(clips);
        }

        private void SetSelection(IReadOnlyList<ClipViewModel> clips)
        {
            var distinct = clips.Distinct().ToList();
            if (distinct.Count == _selection.Count && distinct.All(_selection.Contains)) return;

            var previousSingle = SelectedClip;

            foreach (var clip in _selection) clip.IsSelected = false;
            _selection.Clear();
            _selection.AddRange(distinct);
            foreach (var clip in _selection) clip.IsSelected = true;

            OnPropertyChanged(nameof(SelectedClips));
            OnPropertyChanged(nameof(SelectionCount));
            OnPropertyChanged(nameof(SelectionText));

            RefreshCommands();

            if (!ReferenceEquals(previousSingle, SelectedClip))
                OnPropertyChanged(nameof(SelectedClip));

            SelectionChanged?.Invoke();
        }

        private void RemapSelection()
        {
            if (_selection.Count == 0) return;

            var mapped = _selection.Select(c => FindClip(c.Id)).OfType<ClipViewModel>().ToList();

            if (mapped.Count == _selection.Count && mapped.Zip(_selection).All(p => ReferenceEquals(p.First, p.Second)))
                return;

            SetSelection(mapped);
        }

        private List<ClipRef> SelectedRefs() => _selection.Select(c => new ClipRef(c.TrackId, c.Id)).ToList();

        private bool AllEditable() => _selection.Count > 0 && _selection.All(CanEdit);

        private bool CanSplit() =>
            AllEditable() && _selection.Any(c => Playhead > c.Start && Playhead < c.End);

        [RelayCommand(CanExecute = nameof(CanSplit))]
        private async Task SplitAsync()
        {
            var position = Playhead;
            var targets = _selection
                .Where(c => position > c.Start && position < c.End)
                .Select(c => new ClipRef(c.TrackId, c.Id))
                .ToList();

            IReadOnlyList<Clip> rights = [];
            var ok = await TryAsync("Could not split the clips", () => rights = _clips.SplitMany(targets, position));

            if (ok) SelectByIds(rights.Select(c => c.Id));
        }

        private bool CanDelete() => AllEditable();

        [RelayCommand(CanExecute = nameof(CanDelete))]
        private Task DeleteAsync()
        {
            var targets = SelectedRefs();
            return TryAsync("Could not delete the clips", () => _clips.RemoveMany(targets));
        }

        private bool CanDuplicate() => AllEditable();

        [RelayCommand(CanExecute = nameof(CanDuplicate))]
        private async Task DuplicateAsync()
        {
            var targets = SelectedRefs();

            IReadOnlyList<Clip> copies = [];
            var ok = await TryAsync("Could not duplicate the clips", () => copies = _clips.DuplicateMany(targets));

            if (ok) SelectByIds(copies.Select(c => c.Id));
        }

        private bool CanCopy() => _selection.Count > 0;

        [RelayCommand(CanExecute = nameof(CanCopy))]
        private Task CopyAsync()
        {
            var targets = SelectedRefs();
            return TryAsync("Could not copy the clips", () => _clips.Copy(targets));
        }

        private bool CanFlip() => AllEditable() && _selection.All(c => c.IsVisual);

        [RelayCommand(CanExecute = nameof(CanFlip))]
        private Task FlipHorizontalAsync()
        {
            var targets = SelectedRefs();
            return TryAsync("Could not flip the clips", () => _clips.FlipMany(targets, horizontal: true));
        }

        [RelayCommand(CanExecute = nameof(CanFlip))]
        private Task FlipVerticalAsync()
        {
            var targets = SelectedRefs();
            return TryAsync("Could not flip the clips", () => _clips.FlipMany(targets, horizontal: false));
        }

        private bool CanExtractAudio() =>
            AllEditable() && _selection.All(c => c.IsVideo && !c.IsObject && !c.IsStill && c.HasAudio);

        [RelayCommand(CanExecute = nameof(CanExtractAudio))]
        private async Task ExtractAudioAsync()
        {
            var targets = SelectedRefs();

            try
            {
                await _extraction.ExtractAsync(targets);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                await _dialogs.ShowErrorAsync("Could not extract the audio", e.Message);
            }
        }

        private bool CanCut() => AllEditable();

        [RelayCommand(CanExecute = nameof(CanCut))]
        private Task CutAsync()
        {
            var targets = SelectedRefs();
            return TryAsync("Could not cut the clips", () => _clips.Cut(targets));
        }

        private bool CanPaste() => _session.Current is { } project && _clipboard.HasItemsFor(project.Id);

        [RelayCommand(CanExecute = nameof(CanPaste))]
        private async Task PasteAsync()
        {
            var at = Playhead;

            IReadOnlyList<Clip> pasted = [];
            var ok = await TryAsync("Could not paste the clips", () => pasted = _clips.Paste(at));

            if (ok) SelectByIds(pasted.Select(c => c.Id));
        }

        private bool CanRemoveAllGaps() => Tracks.Any(t => !t.IsLocked && t.Gaps.Count > 0);

        [RelayCommand(CanExecute = nameof(CanRemoveAllGaps))]
        private Task RemoveAllGapsAsync() =>
            TryAsync("Could not remove the gaps", () => _clips.RemoveAllGaps());

        private Task RemoveGapAsync(GapViewModel gap) =>
            TryAsync("Could not remove the gap", () => _clips.RemoveGap(gap.TrackId, gap.Start, gap.End));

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

        public GroupPreview PreviewMoveGroup(IReadOnlyList<ClipViewModel> group, TimeSpan proposedDelta, int rowDelta, bool snap)
        {
            var ids = group.Select(c => c.Id).ToHashSet();
            var minStart = group.Min(c => c.Start);

            var delta = Later(proposedDelta, -minStart);
            if (snap) delta = SnapGroupDelta(group, delta, ids);

            var rows = TargetRows(group, rowDelta) ?? TargetRows(group, 0);
            if (rows is null) return new GroupPreview([], false);

            var items = new List<GroupItemPreview>();
            var valid = true;

            for (var i = 0; i < group.Count; i++)
            {
                var start = group[i].Start + delta;
                items.Add(new GroupItemPreview(group[i], rows[i], start));
                valid &= IsFreeIgnoring(Tracks[rows[i]], start, group[i].Duration, ids);
            }

            return new GroupPreview(items, valid);
        }

        public async Task CommitGroupMoveAsync(GroupPreview preview)
        {
            if (!preview.IsValid || preview.Items.Count == 0) return;

            var unchanged = preview.Items.All(i =>
                i.TargetTrackIndex == IndexOfTrack(i.Clip.TrackId) && i.Start == i.Clip.Start);
            if (unchanged) return;

            var moves = preview.Items
                .Select(i => new ClipMove(i.Clip.TrackId, i.Clip.Id, Tracks[i.TargetTrackIndex].Id, i.Start))
                .ToList();

            await TryAsync("Could not move the clips", () => _clips.MoveMany(moves));
        }

        private int[]? TargetRows(IReadOnlyList<ClipViewModel> group, int rowDelta)
        {
            var result = new int[group.Count];

            for (var i = 0; i < group.Count; i++)
            {
                var own = IndexOfTrack(group[i].TrackId);
                var targetIndex = own + rowDelta;

                if (own < 0 || targetIndex < 0 || targetIndex >= Tracks.Count) return null;

                var target = Tracks[targetIndex];
                if (target.Kind != Tracks[own].Kind || (rowDelta != 0 && target.IsLocked)) return null;

                result[i] = targetIndex;
            }

            return result;
        }

        private static bool IsFreeIgnoring(TrackViewModel track, TimeSpan start, TimeSpan duration, HashSet<Guid> ignore)
        {
            return start >= TimeSpan.Zero
                && track.Clips.All(c => ignore.Contains(c.Id) || start >= c.End || start + duration <= c.Start);
        }

        private TimeSpan SnapGroupDelta(IReadOnlyList<ClipViewModel> group, TimeSpan delta, HashSet<Guid> ignore)
        {
            var points = SnapPointsExcept(ignore).ToList();
            var best = delta;
            var bestDistance = SnapPixels / PixelsPerSecond;   

            foreach (var clip in group)
            {
                foreach (var edge in new[] { clip.Start + delta, clip.End + delta })
                {
                    foreach (var point in points)
                    {
                        var distance = Math.Abs((point - edge).TotalSeconds);
                        if (distance >= bestDistance) continue;

                        bestDistance = distance;
                        best = delta + (point - edge);
                    }
                }
            }

            return Later(best, -group.Min(c => c.Start));
        }

        private IEnumerable<TimeSpan> SnapPointsExcept(HashSet<Guid> ignore)
        {
            yield return TimeSpan.Zero;
            yield return Playhead;

            foreach (var track in Tracks)
            {
                foreach (var clip in track.Clips)
                {
                    if (ignore.Contains(clip.Id)) continue;
                    yield return clip.Start;
                    yield return clip.End;
                }
            }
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
                : Later(previousEnd, Later(TimeSpan.Zero, clip.Start - clip.ToTimeline(clip.SourceIn)));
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

            var sourceLimit = clip.Start + clip.ToTimeline(clip.AssetDuration - clip.SourceIn);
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

        public ClipPreview PreviewDrop(TimelineDragItem item, TimeSpan proposedStart, TrackSlot slot, bool snap)
        {
            var start = Later(proposedStart, TimeSpan.Zero);
            if (snap) start = SnapMove(start, item.Length, null);

            var kind = item.TargetTrack;

            if (slot.IsNewTrack)
                return new ClipPreview(-1, start, item.Length, IsGapAllowed(kind, slot.Gap), slot.Gap, kind);

            var target = Tracks.ElementAtOrDefault(slot.TrackIndex);
            if (target is null)
                return new ClipPreview(-1, start, item.Length, false);

            var valid = target.Kind == kind
                        && !target.IsLocked
                        && IsFree(target, start, item.Length, null);

            return new ClipPreview(slot.TrackIndex, start, item.Length, valid);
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

            var sourceIn = clip.IsStill ? TimeSpan.Zero : clip.SourceIn + clip.ToSource(preview.Start - clip.Start);
            var sourceOut = clip.IsStill ? clip.End - preview.Start : clip.SourceOut;

            return TryAsync("Could not trim clip", () =>
                _clips.Trim(clip.TrackId, clip.Id, preview.Start, sourceIn, sourceOut));
        }

        public Task CommitTrimEndAsync(ClipViewModel clip, ClipPreview preview)
        {
            if (preview.Duration == clip.Duration) return Task.CompletedTask;

            var sourceOut = clip.SourceIn + clip.ToSource(preview.Duration);
            return TryAsync("Could not trim clip", () =>
                _clips.Trim(clip.TrackId, clip.Id, clip.SourceIn, sourceOut));
        }

        public async Task CommitDropAsync(TimelineDragItem item, ClipPreview preview)
        {
            if (!preview.IsValid) return;

            TrackViewModel? target = null;
            if (!preview.IsNewTrack)
            {
                target = Tracks.ElementAtOrDefault(preview.TrackIndex);
                if (target is null) return;
            }

            Clip? added = null;

            var ok = await TryAsync("Could not add the clip", () =>
            {
                added = item switch
                {
                    AssetDragItem a when target is null =>
                        _clips.AddOnNewTrack(a.Asset.Id, preview.NewTrackGap, preview.Start),
                    AssetDragItem a =>
                        _clips.Add(target!.Id, a.Asset.Id, preview.Start),
                    ObjectDragItem o when target is null =>
                        _clips.AddObjectOnNewTrack(o.Card.Content, preview.NewTrackGap, preview.Start, o.Length, o.Card.Transform),
                    ObjectDragItem o =>
                        _clips.AddObject(target!.Id, o.Card.Content, preview.Start, o.Length, o.Card.Transform),
                    _ => throw new InvalidOperationException("Unknown drag item.")
                };
            });

            if (ok && added is not null)
                SelectByIds([added.Id]);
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

        public TimeSpan PreviewKeyframeTime(ClipViewModel clip, int index, TimeSpan proposed, bool snap)
        {
            var keys = clip.Keyframes;
            if (index < 0 || index >= keys.Count) return proposed;

            var fps = _session.Current?.Settings.FrameRate ?? 30;
            var gap = TimeSpan.FromSeconds(1.0 / Math.Max(1, fps));

            var low = index > 0 ? Later(keys[index - 1].Time + gap, TimeSpan.Zero) : TimeSpan.Zero;
            var high = index < keys.Count - 1 ? Earlier(keys[index + 1].Time - gap, clip.Duration) : clip.Duration;
            if (low > high) return keys[index].Time;

            var time = proposed;

            if (snap)
            {
                var tolerance = TimeSpan.FromSeconds(SnapPixels / PixelsPerSecond);
                TimeSpan[] points = [TimeSpan.Zero, clip.Duration, Playhead - clip.Start];

                foreach (var point in points)
                {
                    if ((point - time).Duration() >= tolerance) continue;

                    time = point;
                    break;
                }
            }

            time = Clamp(time, low, high);
            return TimeSpan.FromMilliseconds(Math.Round(time.TotalMilliseconds));
        }

        public Task CommitKeyframeMoveAsync(ClipViewModel clip, int index, TimeSpan time)
        {
            if (index < 0 || index >= clip.Keyframes.Count || clip.Keyframes[index].Time == time)
                return Task.CompletedTask;

            var updated = clip.Keyframes.ToList();
            updated[index] = updated[index] with { Time = time };

            return TryAsync("Could not move the keyframe", () =>
                _clips.SetAnimation(clip.TrackId, clip.Id, clip.Transform, updated, "Move keyframe"));
        }

        public void SeekToKeyframe(ClipViewModel clip, int index)
        {
            if (index < 0 || index >= clip.Keyframes.Count) return;

            var position = clip.Start + clip.Keyframes[index].Time;
            var last = clip.End - TimeSpan.FromMilliseconds(1);

            Playhead = Clamp(position, clip.Start, last);
        }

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

        public Task ReportErrorAsync(string title, Exception e)
        {
            return _dialogs.ShowErrorAsync(title, $"{e.GetType().Name}: {e.Message}");
        }

        private ClipViewModel? FindClip(Guid id)
        {
            return Tracks.SelectMany(t => t.Clips).FirstOrDefault(c => c.Id == id);
        }

        private static bool IsFree(TrackViewModel track, TimeSpan start, TimeSpan duration, Guid? ignoreId)
        {
            return start >= TimeSpan.Zero &&
                track.Clips.All(c => c.Id == ignoreId || start >= c.End || start + duration <= c.Start);
        }

        private TimeSpan SnapMove(TimeSpan start, TimeSpan duration, Guid? ignoreId)
        {
            var best = start;
            var bestDistance = SnapPixels / PixelsPerSecond;  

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
                SetSelection([]);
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
                SetSelection([]);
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
                    vm = new TrackViewModel(track, _trackService, SelectClip, RemoveTrackAsync, RemoveGapAsync);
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

            RemapSelection();

            RefreshCommands();
            Synced?.Invoke();
        }

        private void RefreshCommands()
        {
            SplitCommand.NotifyCanExecuteChanged();
            DeleteCommand.NotifyCanExecuteChanged();
            DuplicateCommand.NotifyCanExecuteChanged();
            CopyCommand.NotifyCanExecuteChanged();
            CutCommand.NotifyCanExecuteChanged();
            PasteCommand.NotifyCanExecuteChanged();
            RemoveAllGapsCommand.NotifyCanExecuteChanged();
            FlipHorizontalCommand.NotifyCanExecuteChanged();
            FlipVerticalCommand.NotifyCanExecuteChanged();
            ExtractAudioCommand.NotifyCanExecuteChanged();
        }
    }
}
