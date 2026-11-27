using MisClipEditor.Application.Projects;
using MisClipEditor.Domain.Common;
using MisClipEditor.Domain.Effects;
using MisClipEditor.Domain.Objects;
using MisClipEditor.Domain.Projects;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Application.Services
{
    public sealed class ClipService(ProjectSession session, ClipClipboard clipboard)
    {
        public void AddTransition(Guid trackId, Guid toClipId, TransitionType type)
        {
            session.Require().AddTransition(trackId, toClipId, type);
            session.NotifyChanged(description: "Add transition");
        }

        public void UpdateTransition(Guid trackId, Guid toClipId, TransitionType type, TimeSpan duration)
        {
            session.Require().UpdateTransition(trackId, toClipId, type, duration);
            session.NotifyChanged($"transition:{toClipId}", "Change transition");
        }

        public void RemoveTransition(Guid trackId, Guid toClipId)
        {
            session.Require().RemoveTransition(trackId, toClipId);
            session.NotifyChanged(description: "Remove transition");
        }

        public void SetSpeed(Guid trackId, Guid clipId, double speed)
        {
            session.Require().SetClipSpeed(trackId, clipId, speed);
            session.NotifyChanged($"speed:{clipId}", "Change speed");
        }

        public void FlipMany(IReadOnlyList<ClipRef> targets, bool horizontal)
        {
            EnsureUnlocked(targets);

            var items = targets
                .Select(t =>
                {
                    var track = GetTrack(t.TrackId);
                    return (Track: track, Clip: track.GetClip(t.ClipId));
                })
                .ToList();

            var allFlipped = items.All(i => horizontal ? i.Clip.Transform.FlipHorizontal : i.Clip.Transform.FlipVertical);
            var value = !allFlipped;

            foreach (var (track, clip) in items)
            {
                var next = horizontal
                    ? clip.Transform with { FlipHorizontal = value }
                    : clip.Transform with { FlipVertical = value };

                track.SetClipTransform(clip.Id, next);
            }

            session.NotifyChanged(description: horizontal ? "Flip horizontally" : "Flip vertically");
        }

        public Clip Add(
            Guid trackId, Guid assetId, TimeSpan timelineStart,
            TimeSpan? sourceIn = null, TimeSpan? sourceOut = null)
        {
            var clip = session.Require()
                .AddClip(trackId, assetId, timelineStart, sourceIn, sourceOut);
            session.NotifyChanged(description: "Add clip");
            return clip;
        }

        private void EnsureUnlocked(IReadOnlyList<ClipRef> targets)
        {
            if (targets.Any(t => GetTrack(t.TrackId).IsLocked))
                throw new DomainException("Some of the selected clips are on locked tracks.");
        }

        public void RemoveMany(IReadOnlyList<ClipRef> targets)
        {
            EnsureUnlocked(targets);

            foreach (var target in targets)
                GetTrack(target.TrackId).RemoveClip(target.ClipId);

            session.NotifyChanged(description: targets.Count == 1 ? "Delete clip" : "Delete clips");
        }

        public IReadOnlyList<Clip> SplitMany(IReadOnlyList<ClipRef> targets, TimeSpan position)
        {
            EnsureUnlocked(targets);

            var rights = targets.Select(t => GetTrack(t.TrackId).SplitClip(t.ClipId, position)).ToList();

            session.NotifyChanged(description: targets.Count == 1 ? "Split clip" : "Split clips");
            return rights;
        }

        public IReadOnlyList<Clip> DuplicateMany(IReadOnlyList<ClipRef> targets)
        {
            EnsureUnlocked(targets);

            var copies = new List<Clip>();

            foreach (var group in targets.GroupBy(t => t.TrackId))
            {
                var track = GetTrack(group.Key);

                foreach (var target in group.OrderByDescending(t => track.GetClip(t.ClipId).TimelineStart))
                    copies.Add(track.DuplicateClip(target.ClipId));
            }

            session.NotifyChanged(description: targets.Count == 1 ? "Duplicate clip" : "Duplicate clips");
            return copies;
        }

        public void ApplyEffectToMany(IReadOnlyList<ClipRef> targets, ClipEffect effect)
        {
            EnsureUnlocked(targets);

            foreach (var target in targets)
                GetTrack(target.TrackId).ApplyEffect(target.ClipId, effect);

            session.NotifyChanged(description: "Add effect");
        }

        public void SetVolumeMany(IReadOnlyList<ClipRef> targets, double volume)
        {
            EnsureUnlocked(targets);

            foreach (var target in targets)
                GetTrack(target.TrackId).SetClipVolume(target.ClipId, volume);

            session.NotifyChanged("volume:" + string.Join(',', targets.Select(t => t.ClipId)), "Change volume");
        }

        public void RemoveGap(Guid trackId, TimeSpan start, TimeSpan end)
        {
            GetTrack(trackId).CloseGap(start, end);
            session.NotifyChanged(description: "Remove gap");
        }

        public int RemoveAllGaps()
        {
            var changed = session.Require().CloseAllGaps();

            if (changed > 0)
                session.NotifyChanged(description: "Remove all gaps");

            return changed;
        }

        public void Copy(IReadOnlyList<ClipRef> targets)
        {
            if (targets.Count == 0) return;

            var project = session.Require();

            var items = targets
                .Select(t =>
                {
                    var track = project.Timeline.GetTrack(t.TrackId);
                    return (Track: track, Clip: track.GetClip(t.ClipId));
                })
                .ToList();

            var origin = items.Min(i => i.Clip.TimelineStart);
            var templates = items
                .Select(i => i.Clip.ToTemplate(i.Track.Id, i.Track.Kind, i.Clip.TimelineStart - origin))
                .ToList();

            clipboard.Set(project.Id, templates);
        }

        public void Cut(IReadOnlyList<ClipRef> targets)
        {
            EnsureUnlocked(targets);
            Copy(targets);

            foreach (var target in targets)
                GetTrack(target.TrackId).RemoveClip(target.ClipId);

            session.NotifyChanged(description: targets.Count == 1 ? "Cut clip" : "Cut clips");
        }

        public IReadOnlyList<Clip> Paste(TimeSpan at)
        {
            var project = session.Require();

            if (!clipboard.HasItemsFor(project.Id))
                throw new DomainException("There is nothing to paste in this project.");

            var clips = project.PasteClips(clipboard.Items, at);

            session.NotifyChanged(description: clips.Count == 1 ? "Paste clip" : "Paste clips");
            return clips;
        }

        public Clip Duplicate(Guid trackId, Guid clipId)
        {
            var copy = GetTrack(trackId).DuplicateClip(clipId);
            session.NotifyChanged(description: "Duplicate clip");
            return copy;
        }

        public void Move(Guid trackId, Guid clipId, TimeSpan newStart)
        {
            GetTrack(trackId).MoveClip(clipId, newStart);
            session.NotifyChanged(description: "Move clip");
        }

        public void MoveMany(IReadOnlyList<ClipMove> moves)
        {
            session.Require().MoveClips(moves);
            session.NotifyChanged(description: "Move clips");
        }

        public void Remove(Guid trackId, Guid clipId)
        {
            GetTrack(trackId).RemoveClip(clipId);
            session.NotifyChanged(description: "Delete clip");
        }

        public Clip Split(Guid trackId, Guid clipId, TimeSpan position)
        {
            var right = GetTrack(trackId).SplitClip(clipId, position);
            session.NotifyChanged(description: "Split clip");
            return right;
        }

        public void Trim(Guid trackId, Guid clipId, TimeSpan sourceIn, TimeSpan sourceOut)
        {
            session.Require().TrimClip(trackId, clipId, sourceIn, sourceOut);
            session.NotifyChanged(description: "Trim clip");
        }

        public void SetVolume(Guid trackId, Guid clipId, double volume)
        {
            GetTrack(trackId).SetClipVolume(clipId, volume);
            session.NotifyChanged($"volume:{clipId}", "Change volume");
        }

        public void SetTransform(
            Guid trackId, Guid clipId, ClipTransform transform, IReadOnlyList<Keyframe>? keyframes = null)
        {
            GetTrack(trackId).SetClipTransform(clipId, transform, keyframes);
            session.NotifyChanged($"transform:{clipId}", "Change position and appearance");
        }

        public void SetAnimation(
            Guid trackId, Guid clipId, ClipTransform transform, IReadOnlyList<Keyframe> keyframes, string description)
        {
            GetTrack(trackId).SetClipTransform(clipId, transform, keyframes);
            session.NotifyChanged(description: description);
        }

        public void AddEffect(Guid trackId, Guid clipId, ClipEffect effect)
        {
            GetTrack(trackId).AddEffect(clipId, effect);
            session.NotifyChanged(description: "Add effect");
        }

        public void RemoveEffect(Guid trackId, Guid clipId, ClipEffect effect)
        {
            GetTrack(trackId).RemoveEffect(clipId, effect);
            session.NotifyChanged(description: "Remove effect");
        }

        public void MoveToTrack(Guid sourceTrackId, Guid clipId, Guid targetTrackId, TimeSpan newStart)
        {
            session.Require().MoveClipToTrack(sourceTrackId, clipId, targetTrackId, newStart);
            session.NotifyChanged(description: "Move clip");
        }

        public void Trim(
            Guid trackId, Guid clipId, TimeSpan timelineStart, TimeSpan sourceIn, TimeSpan sourceOut)
        {
            session.Require().TrimClip(trackId, clipId, timelineStart, sourceIn, sourceOut);
            session.NotifyChanged(description: "Trim clip");
        }

        public void ApplyEffect(Guid trackId, Guid clipId, ClipEffect effect)
        {
            var track = GetTrack(trackId);
            var existed = track.GetClip(clipId).Effects.Any(e => e.GetType() == effect.GetType());

            track.ApplyEffect(clipId, effect);
            session.NotifyChanged($"effect:{clipId}:{effect.GetType().Name}", existed ? "Change effect" : "Add effect");
        }

        public Clip AddOnNewTrack(
            Guid assetId, int trackGap, TimeSpan timelineStart,
            TimeSpan? sourceIn = null, TimeSpan? sourceOut = null)
        {
            var clip = session.Require().AddClipOnNewTrack(assetId, trackGap, timelineStart, sourceIn, sourceOut);
            session.NotifyChanged(description: "Add clip to new track");
            return clip;
        }

        public void MoveToNewTrack(Guid sourceTrackId, Guid clipId, int trackGap, TimeSpan newStart)
        {
            session.Require().MoveClipToNewTrack(sourceTrackId, clipId, trackGap, newStart);
            session.NotifyChanged(description: "Move clip to new track");
        }

        public Clip AddObject(
            Guid trackId, ObjectContent content, TimeSpan timelineStart, TimeSpan duration,
            ClipTransform? transform = null)
        {
            var clip = session.Require().AddObject(trackId, content, timelineStart, duration, transform);
            session.NotifyChanged(description: "Add object");
            return clip;
        }

        public Clip AddObjectOnNewTrack(
            ObjectContent content, int trackGap, TimeSpan timelineStart, TimeSpan duration,
            ClipTransform? transform = null)
        {
            var clip = session.Require().AddObjectOnNewTrack(content, trackGap, timelineStart, duration, transform);
            session.NotifyChanged(description: "Add object");
            return clip;
        }

        public void SetContent(Guid trackId, Guid clipId, ObjectContent content)
        {
            GetTrack(trackId).SetClipContent(clipId, content);
            session.NotifyChanged($"content:{clipId}", "Change object");
        }

        private Track GetTrack(Guid trackId) => session.Require().Timeline.GetTrack(trackId);
    }
}
