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
            session.NotifyChanged();
            return clip;
        }

        public void Move(Guid trackId, Guid clipId, TimeSpan newStart)
        {
            GetTrack(trackId).MoveClip(clipId, newStart);
            session.NotifyChanged();
        }

        public void Remove(Guid trackId, Guid clipId)
        {
            GetTrack(trackId).RemoveClip(clipId);
            session.NotifyChanged();
        }

        public Clip Split(Guid trackId, Guid clipId, TimeSpan position)
        {
            var right = GetTrack(trackId).SplitClip(clipId, position);
            session.NotifyChanged();
            return right;
        }

        public void Trim(Guid trackId, Guid clipId, TimeSpan sourceIn, TimeSpan sourceOut)
        {
            session.Require().TrimClip(trackId, clipId, sourceIn, sourceOut);
            session.NotifyChanged();
        }

        public void SetVolume(Guid trackId, Guid clipId, double volume)
        {
            GetTrack(trackId).SetClipVolume(clipId, volume);
            session.NotifyChanged($"volume:{clipId}");  
        }

        public void SetTransform(Guid trackId, Guid clipId, ClipTransform transform)
        {
            GetTrack(trackId).SetClipTransform(clipId, transform);
            session.NotifyChanged($"transform:{clipId}");
        }

        public void AddEffect(Guid trackId, Guid clipId, ClipEffect effect)
        {
            GetTrack(trackId).AddEffect(clipId, effect);
            session.NotifyChanged();
        }

        public void RemoveEffect(Guid trackId, Guid clipId, ClipEffect effect)
        {
            GetTrack(trackId).RemoveEffect(clipId, effect);
            session.NotifyChanged();
        }

        public void MoveToTrack(Guid sourceTrackId, Guid clipId, Guid targetTrackId, TimeSpan newStart)
        {
            session.Require().MoveClipToTrack(sourceTrackId, clipId, targetTrackId, newStart);
            session.NotifyChanged();
        }

        public void Trim(
            Guid trackId, Guid clipId, TimeSpan timelineStart, TimeSpan sourceIn, TimeSpan sourceOut)
        {
            session.Require().TrimClip(trackId, clipId, timelineStart, sourceIn, sourceOut);
            session.NotifyChanged();
        }

        public void ApplyEffect(Guid trackId, Guid clipId, ClipEffect effect)
        {
            GetTrack(trackId).ApplyEffect(clipId, effect);
            session.NotifyChanged($"effect:{clipId}:{effect.GetType().Name}");
        }

        public Clip AddOnNewTrack(
            Guid assetId, int trackGap, TimeSpan timelineStart,
            TimeSpan? sourceIn = null, TimeSpan? sourceOut = null)
        {
            var clip = session.Require().AddClipOnNewTrack(assetId, trackGap, timelineStart, sourceIn, sourceOut);
            session.NotifyChanged();
            return clip;
        }

        public void MoveToNewTrack(Guid sourceTrackId, Guid clipId, int trackGap, TimeSpan newStart)
        {
            session.Require().MoveClipToNewTrack(sourceTrackId, clipId, trackGap, newStart);
            session.NotifyChanged();
        }

        public Clip AddObject(
            Guid trackId, ObjectContent content, TimeSpan timelineStart, TimeSpan duration,
            ClipTransform? transform = null)
        {
            var clip = session.Require().AddObject(trackId, content, timelineStart, duration, transform);
            session.NotifyChanged();
            return clip;
        }

        public Clip AddObjectOnNewTrack(
            ObjectContent content, int trackGap, TimeSpan timelineStart, TimeSpan duration,
            ClipTransform? transform = null)
        {
            var clip = session.Require().AddObjectOnNewTrack(content, trackGap, timelineStart, duration, transform);
            session.NotifyChanged();
            return clip;
        }

        public void SetContent(Guid trackId, Guid clipId, ObjectContent content)
        {
            GetTrack(trackId).SetClipContent(clipId, content);
            session.NotifyChanged($"content:{clipId}");
        }

        private Track GetTrack(Guid trackId) => session.Require().Timeline.GetTrack(trackId);
    }
}
