using MisClipEditor.Domain.Common;
using MisClipEditor.Domain.Effects;
using MisClipEditor.Domain.Media;
using MisClipEditor.Domain.Objects;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Domain.Projects
{
    public sealed class VideoProject : Entity
    {
        private readonly List<MediaAsset> _assets = [];

        public VideoProject(string name, ProjectSettings settings) 
            : this(Guid.NewGuid(), name, settings, addDefaultTracks: true) { }

        private VideoProject(Guid id, string name, ProjectSettings settings, bool addDefaultTracks)
            : base(id)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new DomainException("The name of the projects cannot be empty.");

            Name = name;
            Settings = settings;

            if (addDefaultTracks)
            {
                Timeline.AddTrack(TrackKind.Video);
                Timeline.AddTrack(TrackKind.Audio);
            }
        }

        public string Name { get; private set; }
        public ProjectSettings Settings { get; private set; }
        public Timeline Timeline { get; } = new();
        public IReadOnlyList<MediaAsset> Assets => _assets;

        private static readonly TimeSpan JointTolerance = TimeSpan.FromMilliseconds(2);

        private static Clip? PreviousAdjacent(Track track, Clip clip)
        {
            Clip? previous = null;

            foreach (var c in track.Clips)
            {
                if (c == clip) break;
                previous = c;
            }

            return previous is not null && (clip.TimelineStart - previous.TimelineEnd).Duration() <= JointTolerance
                ? previous
                : null;
        }

        private TimeSpan HandleAfter(Clip clip)
        {
            if (clip.IsObject) return MediaAsset.MaxStillDuration;

            var asset = GetAsset(clip.AssetId);
            if (asset.IsStill) return MediaAsset.MaxStillDuration;

            var left = clip.ToTimelineLength(asset.SourceLimit - clip.SourceOut);
            return left < TimeSpan.Zero ? TimeSpan.Zero : left;
        }

        private TimeSpan HandleBefore(Clip clip)
        {
            if (clip.IsObject || GetAsset(clip.AssetId).IsStill) return MediaAsset.MaxStillDuration;

            return clip.ToTimelineLength(clip.SourceIn);
        }

        private TimeSpan MaxDuration(Clip from, Clip to)
        {
            var limit = Math.Min(Math.Min(from.Duration.Ticks, to.Duration.Ticks), TransitionLimits.MaxDuration.Ticks);
            var handles = Math.Min(HandleAfter(from).Ticks, HandleBefore(to).Ticks) * 2;

            return TimeSpan.FromTicks(Math.Max(0, Math.Min(limit, handles)));
        }

        public TimeSpan MaxTransitionDuration(Guid trackId, Guid toClipId)
        {
            var track = Timeline.GetTrack(trackId);
            var to = track.GetClip(toClipId);
            var from = PreviousAdjacent(track, to);

            return from is null ? TimeSpan.Zero : MaxDuration(from, to);
        }

        public IReadOnlyList<TransitionLink> GetTransitionLinks(Track track)
        {
            var links = new List<TransitionLink>();

            for (var i = 1; i < track.Clips.Count; i++)
            {
                var from = track.Clips[i - 1];
                var to = track.Clips[i];

                if (to.TransitionIn is not { } stored) continue;
                if ((to.TimelineStart - from.TimelineEnd).Duration() > JointTolerance) continue;

                var duration = stored.Duration < MaxDuration(from, to) ? stored.Duration : MaxDuration(from, to);
                if (duration < TransitionLimits.MinDuration) continue;

                links.Add(new TransitionLink(from, to, stored.Type, duration));
            }

            return links;
        }

        public Dictionary<Guid, (TimeSpan In, TimeSpan Out)> GetTransitionDurations(Track track)
        {
            var result = new Dictionary<Guid, (TimeSpan In, TimeSpan Out)>();

            foreach (var link in GetTransitionLinks(track))
            {
                result[link.From.Id] = (result.GetValueOrDefault(link.From.Id).In, link.Duration);
                result[link.To.Id] = (link.Duration, result.GetValueOrDefault(link.To.Id).Out);
            }

            return result;
        }

        public IReadOnlyList<TransitionJoint> GetTransitionJoints()
        {
            var joints = new List<TransitionJoint>();

            foreach (var track in Timeline.Tracks)
            {
                if (track.IsLocked) continue;

                for (var i = 1; i < track.Clips.Count; i++)
                {
                    var from = track.Clips[i - 1];
                    var to = track.Clips[i];

                    if ((to.TimelineStart - from.TimelineEnd).Duration() > JointTolerance) continue;

                    var max = MaxDuration(from, to);
                    if (max >= TransitionLimits.MinDuration)
                        joints.Add(new TransitionJoint(track.Id, from.Id, to.Id, to.TimelineStart, max));
                }
            }

            return joints;
        }

        private (Track Track, Clip To, Clip From) ResolveJoint(Guid trackId, Guid toClipId)
        {
            var track = Timeline.GetTrack(trackId);
            var to = track.GetClip(toClipId);
            var from = PreviousAdjacent(track, to) ?? throw new DomainException("There is no clip right before this one.");

            return (track, to, from);
        }

        private static TransitionType Coerce(Track track, TransitionType type) =>
            track.Kind == TrackKind.Audio ? TransitionType.CrossDissolve : type;

        public void AddTransition(Guid trackId, Guid toClipId, TransitionType type)
        {
            var (track, _, _) = ResolveJoint(trackId, toClipId);
            var (_, to, from) = ResolveJoint(trackId, toClipId);

            var max = MaxDuration(from, to);
            if (max < TransitionLimits.MinDuration)
                throw new DomainException("There is not enough source material around this joint. Trim the clips shorter first.");

            var duration = max < TimeSpan.FromSeconds(1) ? max : TimeSpan.FromSeconds(1);
            track.SetClipTransitionIn(toClipId, new ClipTransition(Coerce(track, type), duration));
        }

        public void UpdateTransition(Guid trackId, Guid toClipId, TransitionType type, TimeSpan duration)
        {
            var (track, to, from) = ResolveJoint(trackId, toClipId);

            if (to.TransitionIn is null)
                throw new DomainException("There is no transition here.");

            var max = MaxDuration(from, to);
            if (max < TransitionLimits.MinDuration)
                throw new DomainException("There is not enough source material around this joint.");

            var clamped = duration < TransitionLimits.MinDuration ? TransitionLimits.MinDuration
                : duration > max ? max
                : duration;

            track.SetClipTransitionIn(toClipId, new ClipTransition(Coerce(track, type), clamped));
        }

        public void RemoveTransition(Guid trackId, Guid toClipId) =>
            Timeline.GetTrack(trackId).SetClipTransitionIn(toClipId, null);

        public void SetClipSpeed(Guid trackId, Guid clipId, double speed)
        {
            var track = Timeline.GetTrack(trackId);
            var clip = track.GetClip(clipId);

            if (clip.IsObject || track.Kind == TrackKind.Text || GetAsset(clip.AssetId).IsStill)
                throw new DomainException("Speed can only be changed for video and audio clips.");

            track.SetClipSpeed(clipId, speed);
        }
        public MediaAsset CheckAudioExtraction(Guid trackId, Guid clipId)
        {
            var track = Timeline.GetTrack(trackId);
            var clip = track.GetClip(clipId);

            if (track.IsLocked)
                throw new DomainException("The track is locked.");
            if (track.Kind != TrackKind.Video || clip.IsObject)
                throw new DomainException("Audio can only be extracted from video clips.");

            var asset = GetAsset(clip.AssetId);

            if (asset.Kind != MediaKind.Video)
                throw new DomainException("Audio can only be extracted from video clips.");
            if (!asset.HasAudio)
                throw new DomainException("This clip has no audio.");
            if (clip.AudioRemoved)
                throw new DomainException("The audio has already been removed from this clip.");

            return asset;
        }

        public IReadOnlyList<Clip> ExtractAudio(IReadOnlyList<AudioExtraction> items)
        {
            foreach (var item in items)
            {
                CheckAudioExtraction(item.TrackId, item.ClipId);

                var original = Timeline.GetTrack(item.TrackId).GetClip(item.ClipId);
                if (original.SourceIn >= item.Audio.Duration)
                    throw new DomainException("The extracted audio is shorter than the part of the file used by the clip.");
            }

            var created = new List<Clip>();

            foreach (var item in items)
            {
                var original = Timeline.GetTrack(item.TrackId).GetClip(item.ClipId);
                var audio = ImportAsset(item.Audio);

                var sourceOut = original.SourceOut < audio.Duration ? original.SourceOut : audio.Duration;
                var end = original.TimelineStart + original.ToTimelineLength(sourceOut - original.SourceIn);

                var track = Timeline.Tracks.FirstOrDefault(t =>
                                t.Kind == TrackKind.Audio && !t.IsLocked && t.IsFree(original.TimelineStart, end))
                            ?? Timeline.AddTrack(TrackKind.Audio);

                var clip = new Clip(audio.Id, original.TimelineStart, original.SourceIn, sourceOut);
                if (original.Speed != 1) clip.SetSpeed(original.Speed);
                clip.SetVolume(original.Volume);

                foreach (var fade in original.Effects.Where(e => e is FadeInEffect or FadeOutEffect))
                    clip.AddEffect(fade);

                track.AddClip(clip);
                original.SetAudioRemoved(true);
                created.Add(clip);
            }

            return created;
        }

        public void MoveClips(IReadOnlyList<ClipMove> moves)
        {
            if (moves.Count == 0) return;

            var plan = new List<(Track Source, Track Target, Clip Clip, TimeSpan OriginalStart, TimeSpan NewStart)>();

            foreach (var move in moves)
            {
                var source = Timeline.GetTrack(move.SourceTrackId);
                var target = Timeline.GetTrack(move.TargetTrackId);
                var clip = source.GetClip(move.ClipId);

                if (source.IsLocked || target.IsLocked)
                    throw new DomainException("Some of the clips are on locked tracks.");
                if (move.NewStart < TimeSpan.Zero)
                    throw new DomainException("The clip position cannot be negative.");
                if (source.Kind != target.Kind)
                    throw new DomainException("Clips can only move to tracks of the same type.");

                plan.Add((source, target, clip, clip.TimelineStart, move.NewStart));
            }

            var detached = 0;
            var attached = 0;

            try
            {
                foreach (var item in plan)
                {
                    item.Source.Detach(item.Clip.Id);
                    detached++;
                }

                foreach (var item in plan)
                {
                    item.Target.Attach(item.Clip, item.NewStart);
                    attached++;
                }
            }
            catch
            {
                for (var i = 0; i < attached; i++)
                    plan[i].Target.Detach(plan[i].Clip.Id);

                for (var i = 0; i < detached; i++)
                    plan[i].Source.Attach(plan[i].Clip, plan[i].OriginalStart);

                throw;
            }
        }

        public int CloseAllGaps()
        {
            var changed = 0;

            foreach (var track in Timeline.Tracks)
            {
                if (!track.IsLocked && track.CloseAllGaps())
                    changed++;
            }

            return changed;
        }

        public IReadOnlyList<Clip> PasteClips(IReadOnlyList<ClipTemplate> templates, TimeSpan at)
        {
            if (templates.Count == 0)
                throw new DomainException("There is nothing to paste.");

            var start = at < TimeSpan.Zero ? TimeSpan.Zero : at;

            foreach (var template in templates.Where(t => t.Content is null))
            {
                if (_assets.All(a => a.Id != template.AssetId))
                    throw new DomainException("A copied clip uses a media file that is no longer in the project.");
            }

            var added = new List<(Track Track, Clip Clip)>();
            var created = new List<Track>();

            try
            {
                foreach (var template in templates.OrderBy(t => t.Offset))
                {
                    var clipStart = start + template.Offset;
                    var clipEnd = clipStart + TimeSpan.FromTicks(
                        (long)Math.Round((template.SourceOut - template.SourceIn).Ticks / template.Speed));

                    var track = FindPasteTrack(template, clipStart, clipEnd);
                    if (track is null)
                    {
                        track = Timeline.AddTrack(template.TrackKind);
                        created.Add(track);
                    }

                    var clip = Clip.FromTemplate(template, clipStart);
                    track.AddClip(clip);
                    added.Add((track, clip));
                }
            }
            catch
            {
                foreach (var (track, clip) in added)
                    track.RemoveClip(clip.Id);

                foreach (var track in created)
                    Timeline.RemoveTrack(track.Id);

                throw;
            }

            return added.Select(a => a.Clip).ToList();
        }

        private Track? FindPasteTrack(ClipTemplate template, TimeSpan start, TimeSpan end)
        {
            var candidates = Timeline.Tracks.Where(t => t.Kind == template.TrackKind && !t.IsLocked).ToList();
            var preferred = candidates.FirstOrDefault(t => t.Id == template.TrackId);

            return preferred is not null && preferred.IsFree(start, end)
                ? preferred
                : candidates.FirstOrDefault(t => t.IsFree(start, end));
        }

        public MediaAsset ImportAsset(MediaAsset asset)
        {
            var existing = _assets.FirstOrDefault(a =>
                string.Equals(a.FilePath, asset.FilePath, StringComparison.OrdinalIgnoreCase));

            if (existing is not null) 
                return existing;

            _assets.Add(asset);
            return asset;
        }

        public MediaAsset GetAsset(Guid assetId) =>
            _assets.FirstOrDefault(a => a.Id == assetId)
            ?? throw new DomainException("The media file was not found in the project.");

        public Clip AddClip(
            Guid trackId, Guid assetId, TimeSpan timelineStart,
            TimeSpan? sourceIn = null, TimeSpan? sourceOut = null)
        {
            var asset = GetAsset(assetId);
            var track = Timeline.GetTrack(trackId);
            EnsureAssetFitsTrack(track, asset);

            var tIn = sourceIn ?? TimeSpan.Zero;
            var tOut = sourceOut ?? asset.Duration;
            if (tOut > asset.SourceLimit)
                throw new DomainException("The clip end exceeds the media file duration.");

            var clip = new Clip(assetId, timelineStart, tIn, tOut);
            track.AddClip(clip);
            return clip;
        }

        private static void EnsureAssetFitsTrack(Track track, MediaAsset asset)
        {
            switch (track.Kind)
            {
                case TrackKind.Video when asset.Kind == MediaKind.Audio:
                    throw new DomainException("Only videos and images can be added to a video track.");
                case TrackKind.Audio when !asset.HasAudio:
                    throw new DomainException("The file does not contain an audio track.");
                case TrackKind.Text:
                    throw new DomainException("Only text can be added to a text track.");
            }
        }

        public void MoveClipToTrack(Guid sourceTrackId, Guid clipId, Guid targetTrackId, TimeSpan newStart)
        {
            var source = Timeline.GetTrack(sourceTrackId);

            if (sourceTrackId == targetTrackId)
            {
                source.MoveClip(clipId, newStart);
                return;
            }

            var target = Timeline.GetTrack(targetTrackId);
            var clip = source.GetClip(clipId);
            if (clip.Content is { } content) EnsureObjectFitsTrack(target, content);
            else EnsureAssetFitsTrack(target, GetAsset(clip.AssetId));

            var originalStart = clip.TimelineStart;
            source.Detach(clipId);

            try
            {
                target.Attach(clip, newStart);
            }
            catch
            {
                source.Attach(clip, originalStart);
                throw;
            }

            if (source.Clips.Count == 0 && !source.IsLocked)
                Timeline.RemoveTrack(source.Id);
        }

        public Clip AddClipOnNewTrack(
            Guid assetId, int trackGap, TimeSpan timelineStart,
            TimeSpan? sourceIn = null, TimeSpan? sourceOut = null)
        {
            var asset = GetAsset(assetId);
            var kind = TrackKindFor(asset);

            var track = Timeline.InsertTrack(kind, trackGap);
            try
            {
                return AddClip(track.Id, assetId, timelineStart, sourceIn, sourceOut);
            }
            catch
            {
                Timeline.RemoveTrack(track.Id);
                throw;
            }
        }

        public void MoveClipToNewTrack(Guid sourceTrackId, Guid clipId, int trackGap, TimeSpan newStart)
        {
            var source = Timeline.GetTrack(sourceTrackId);
            source.GetClip(clipId); 

            var track = Timeline.InsertTrack(source.Kind, trackGap);
            try
            {
                MoveClipToTrack(sourceTrackId, clipId, track.Id, newStart);
            }
            catch
            {
                Timeline.RemoveTrack(track.Id);
                throw;
            }
        }

        public void TrimClip(Guid trackId, Guid clipId, TimeSpan sourceIn, TimeSpan sourceOut)
        {
            var track = Timeline.GetTrack(trackId);
            EnsureWithinSource(track.GetClip(clipId), sourceOut);

            track.TrimClip(clipId, sourceIn, sourceOut);
        }

        public void TrimClip(
            Guid trackId, Guid clipId, TimeSpan timelineStart, TimeSpan sourceIn, TimeSpan sourceOut)
        {
            var track = Timeline.GetTrack(trackId);
            EnsureWithinSource(track.GetClip(clipId), sourceOut);

            track.TrimClip(clipId, timelineStart, sourceIn, sourceOut);
        }

        private void EnsureWithinSource(Clip clip, TimeSpan sourceOut)
        {
            if (sourceOut > SourceLimitOf(clip))
                throw new DomainException("The clip end exceeds the media file duration.");
        }

        public void RemoveAsset(Guid assetId)
        {
            var asset = GetAsset(assetId);
            if (Timeline.Tracks.Any(t => t.Clips.Any(c => c.AssetId == assetId)))
                throw new DomainException("Media file is in the timeline.");

            _assets.Remove(asset);
        }

        public void Rename(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new DomainException("Name of a project cannot be empty.");
            Name = name;
        }

        public static VideoProject Restore(
            Guid id, 
            string name, 
            ProjectSettings settings, 
            IEnumerable<MediaAsset> assets, 
            IEnumerable<Track> tracks)
        {
            var project = new VideoProject(id, name, settings, addDefaultTracks: false);

            foreach (var asset in assets)
                project._assets.Add(asset);

            foreach (var track in tracks)
            {
                foreach (var clip in track.Clips)
                {
                    if (!clip.IsObject)
                        project.GetAsset(clip.AssetId);
                }

                project.Timeline.AttachTrack(track);
            }

            return project;
        }

        public Clip AddObject(
            Guid trackId, ObjectContent content, TimeSpan timelineStart, TimeSpan duration,
            ClipTransform? transform = null)
        {
            var track = Timeline.GetTrack(trackId);
            EnsureObjectFitsTrack(track, content);

            var clip = Clip.CreateObject(content, timelineStart, duration);
            if (transform is not null) clip.SetTransform(transform);

            track.AddClip(clip);
            return clip;
        }

        public Clip AddObjectOnNewTrack(
            ObjectContent content, int trackGap, TimeSpan timelineStart, TimeSpan duration,
            ClipTransform? transform = null)
        {
            var track = Timeline.InsertTrack(TrackKindFor(content), trackGap);
            try
            {
                return AddObject(track.Id, content, timelineStart, duration, transform);
            }
            catch
            {
                Timeline.RemoveTrack(track.Id);
                throw;
            }
        }

        public MediaAsset RelinkAsset(
            Guid assetId, string filePath, MediaKind kind, TimeSpan duration,
            int width, int height, double frameRate, bool hasAudio)
        {
            var index = _assets.FindIndex(a => a.Id == assetId);
            if (index < 0)
                throw new DomainException("Media file was not found in the project.");

            var old = _assets[index];

            if (kind != old.Kind)
                throw new DomainException("The new file must be the same type as the original.");

            if (_assets.Any(a => a.Id != assetId && string.Equals(a.FilePath, filePath, StringComparison.OrdinalIgnoreCase)))
                throw new DomainException("This file is already in the project.");
           
            var replacement = new MediaAsset(filePath, kind, duration, width, height, frameRate, hasAudio, assetId);

            var clips = Timeline.Tracks.SelectMany(t => t.Clips).Where(c => c.AssetId == assetId).ToList();
            var usedEnd = clips.Select(c => c.SourceOut).DefaultIfEmpty(TimeSpan.Zero).Max();

            if (usedEnd > replacement.SourceLimit)
                throw new DomainException("The new file is shorter than the portion used in the project.");

            var audioTrackUsesIt = Timeline.Tracks.Any(t =>
                t.Kind == TrackKind.Audio && t.Clips.Any(c => c.AssetId == assetId));

            if (audioTrackUsesIt && !hasAudio)
                throw new DomainException("The new file has no audio, but the project uses it on an audio track.");

            _assets[index] = replacement;
            return replacement;
        }

        private static TrackKind TrackKindFor(MediaAsset asset) =>
            asset.Kind == MediaKind.Audio ? TrackKind.Audio : TrackKind.Video;

        private static TrackKind TrackKindFor(ObjectContent content) =>
            content is TextContent ? TrackKind.Text : TrackKind.Video;

        private static void EnsureObjectFitsTrack(Track track, ObjectContent content)
        {
            if (track.Kind != TrackKindFor(content))
                throw new DomainException(content is TextContent
                    ? "Text can only be added to a text track."
                    : "Shapes can only be added to a video track.");
        }

        private TimeSpan SourceLimitOf(Clip clip) =>
            clip.IsObject ? MediaAsset.MaxStillDuration : GetAsset(clip.AssetId).SourceLimit;
    }
}
