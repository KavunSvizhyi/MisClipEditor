using MisClipEditor.Application.Projects;
using MisClipEditor.Domain.Effects;
using MisClipEditor.Domain.Objects;
using MisClipEditor.Domain.Projects;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Application.Services
{
    public sealed class ClipService(ProjectSession session)
    {
        public Clip Add(
            Guid trackId, Guid assetId, TimeSpan timelineStart,
            TimeSpan? sourceIn = null, TimeSpan? sourceOut = null)
        {
            var clip = session.Require()
                .AddClip(trackId, assetId, timelineStart, sourceIn, sourceOut);
            session.NotifyChanged(description: "Add clip");
            return clip;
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
