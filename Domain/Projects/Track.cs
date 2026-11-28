using MisClipEditor.Domain.Common;
using MisClipEditor.Domain.Effects;
using MisClipEditor.Domain.Objects;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Domain.Projects
{
    public enum TrackKind { Video, Audio, Text }

    public sealed class Track : Entity
    {
        private readonly List<Clip> _clips = [];
        private static readonly TimeSpan OverlapTolerance = TimeSpan.FromMilliseconds(1);

        public Track(TrackKind kind, string name, Guid? id = null) : base(id ?? Guid.NewGuid())
        {
            Kind = kind;
            Name = name;
        }

        public TrackKind Kind { get; }
        public string Name { get; set; }
        public bool IsMuted { get; set; }
        public bool IsLocked { get; set; }

        public IReadOnlyList<Clip> Clips => _clips;
        public TimeSpan Duration => _clips.Count == 0 ? TimeSpan.Zero : _clips.Max(c => c.TimelineEnd);

        public bool IsFree(TimeSpan start, TimeSpan end) => !Overlaps(start, end, ignore: null);

        public void SetClipTransitionIn(Guid clipId, ClipTransition? transition)
        {
            EnsureUnlocked();
            GetClip(clipId).SetTransitionIn(transition);
        }

        public void SetClipSpeed(Guid clipId, double speed)
        {
            EnsureUnlocked();

            var clip = GetClip(clipId);
            var oldEnd = clip.TimelineEnd;
            var oldDuration = clip.Duration;

            clip.SetSpeed(speed);   

            var delta = clip.Duration - oldDuration;
            if (delta == TimeSpan.Zero) return;

            foreach (var other in _clips.Where(c => c != clip && c.TimelineStart >= oldEnd - OverlapTolerance))
                other.MoveTo(other.TimelineStart + delta);
        }

        public void CloseGap(TimeSpan gapStart, TimeSpan gapEnd)
        {
            EnsureUnlocked();

            var length = gapEnd - gapStart;
            if (length <= TimeSpan.Zero)
                throw new DomainException("The gap is empty.");

            if (_clips.Any(c => c.TimelineStart < gapEnd && c.TimelineEnd > gapStart))
                throw new DomainException("There is no gap here anymore.");

            foreach (var clip in _clips.Where(c => c.TimelineStart >= gapEnd))
                clip.MoveTo(clip.TimelineStart - length);
        }

        public bool CloseAllGaps()
        {
            EnsureUnlocked();

            var cursor = TimeSpan.Zero;
            var changed = false;

            foreach (var clip in _clips)
            {
                if (clip.TimelineStart != cursor)
                {
                    clip.MoveTo(cursor);
                    changed = true;
                }

                cursor += clip.Duration;
            }

            return changed;
        }

        public Clip DuplicateClip(Guid clipId)
        {
            EnsureUnlocked();

            var original = GetClip(clipId);
            var length = original.Duration;
            var copyStart = original.TimelineEnd;

            foreach (var clip in _clips.Where(c => c != original && c.TimelineStart >= copyStart - OverlapTolerance).ToList())
                clip.MoveTo(clip.TimelineStart + length);

            var copy = original.CreateCopy(copyStart);
            _clips.Add(copy);
            _clips.Sort((a, b) => a.TimelineStart.CompareTo(b.TimelineStart));
            return copy;
        }

        public void SetClipContent(Guid clipId, ObjectContent content)
        {
            EnsureUnlocked();
            GetClip(clipId).SetContent(content);
        }

        public void AddClip(Clip clip)
        {
            EnsureUnlocked();
            if (Overlaps(clip.TimelineStart, clip.TimelineEnd, ignore: null))
                throw new DomainException("The one clip overlaps the other.");

            _clips.Add(clip);
            _clips.Sort((a, b) => a.TimelineStart.CompareTo(b.TimelineStart));
        }

        public void RemoveClip(Guid clipId)
        {
            EnsureUnlocked();
            _clips.Remove(GetClip(clipId));
        }

        public void MoveClip(Guid clipId, TimeSpan newStart)
        {
            EnsureUnlocked();
            var clip = GetClip(clipId);
            if (Overlaps(newStart, newStart + clip.Duration, ignore: clip))
                throw new DomainException("The new position overlaps the other clip.");

            clip.MoveTo(newStart);
            _clips.Sort((a, b) => a.TimelineStart.CompareTo(b.TimelineStart));
        }

        public Clip SplitClip(Guid clipId, TimeSpan position)
        {
            EnsureUnlocked();
            var right = GetClip(clipId).SplitAt(position);
            _clips.Add(right);
            _clips.Sort((a, b) => a.TimelineStart.CompareTo(b.TimelineStart));
            return right;
        }

        public void TrimClip(Guid clipId, TimeSpan sourceIn, TimeSpan sourceOut)
        {
            EnsureUnlocked();
            var clip = GetClip(clipId);

            if (sourceOut <= sourceIn)
                throw new DomainException("Incorrect range for the trim.");

            var newEnd = clip.TimelineStart + clip.ToTimelineLength(sourceOut - sourceIn);
            if (Overlaps(clip.TimelineStart, newEnd, ignore: clip))
                throw new DomainException("Overlap after trim.");

            clip.Trim(sourceIn, sourceOut);
        }

        public void SetClipTransform(Guid clipId, ClipTransform transform, IReadOnlyList<Keyframe>? keyframes = null)
        {
            EnsureUnlocked();

            if (Kind == TrackKind.Audio)
                throw new DomainException("Position and scale can only be applied to clips on video and text tracks.");

            GetClip(clipId).SetTransform(transform, keyframes);
        }

        public void SetClipVolume(Guid clipId, double volume)
        {
            EnsureUnlocked();
            GetClip(clipId).SetVolume(volume);
        }

        public void AddEffect(Guid clipId, ClipEffect effect)
        {
            EnsureUnlocked();
            GetClip(clipId).AddEffect(effect);
        }

        public void RemoveEffect(Guid clipId, ClipEffect effect)
        {
            EnsureUnlocked();
            GetClip(clipId).RemoveEffect(effect);
        }

        public Clip GetClip(Guid clipId) =>
            _clips.FirstOrDefault(c => c.Id == clipId)
            ?? throw new DomainException("Clip was not found.");

        public void TrimClip(Guid clipId, TimeSpan timelineStart, TimeSpan sourceIn, TimeSpan sourceOut)
        {
            EnsureUnlocked();
            var clip = GetClip(clipId);

            if (timelineStart < TimeSpan.Zero)
                throw new DomainException("The position on the timeline cannot be a negative value.");
            if (sourceIn < TimeSpan.Zero || sourceOut <= sourceIn)
                throw new DomainException("Invalid range for a clip.");

            var newEnd = timelineStart + clip.ToTimelineLength(sourceOut - sourceIn);
            if (Overlaps(timelineStart, newEnd, ignore: clip))
                throw new DomainException("The trim leads to overlap.");

            clip.Resize(timelineStart, sourceIn, sourceOut);
            _clips.Sort((a, b) => a.TimelineStart.CompareTo(b.TimelineStart));
        }

        public void ApplyEffect(Guid clipId, ClipEffect effect)
        {
            EnsureUnlocked();

            if (Kind != TrackKind.Video && effect is ColorAdjustEffect)
                throw new DomainException("Color adjustment can only be applied to clips on video tracks.");

            GetClip(clipId).ApplyEffect(effect);
        }

        internal Clip Detach(Guid clipId)
        {
            EnsureUnlocked();
            var clip = GetClip(clipId);
            _clips.Remove(clip);
            return clip;
        }

        internal void Attach(Clip clip, TimeSpan start)
        {
            EnsureUnlocked();
            if (Overlaps(start, start + clip.Duration, ignore: null))
                throw new DomainException("New position overlap the other clip.");

            clip.MoveTo(start);
            _clips.Add(clip);
            _clips.Sort((a, b) => a.TimelineStart.CompareTo(b.TimelineStart));
        }

        private bool Overlaps(TimeSpan start, TimeSpan end, Clip? ignore) =>
            _clips.Any(c => c != ignore
                            && start < c.TimelineEnd - OverlapTolerance
                            && c.TimelineStart + OverlapTolerance < end);

        private void EnsureUnlocked()
        {
            if (IsLocked) throw new DomainException("Track is locked.");
        }
    }
}
