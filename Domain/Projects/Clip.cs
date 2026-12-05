using MisClipEditor.Domain.Common;
using MisClipEditor.Domain.Effects;
using MisClipEditor.Domain.Objects;

namespace MisClipEditor.Domain.Projects
{
    public sealed class Clip : Entity
    {
        private readonly List<ClipEffect> _effects = [];
        private readonly List<Keyframe> _keyframes = [];

        public Clip(
            Guid assetId, 
            TimeSpan timelineStart, 
            TimeSpan sourceIn, 
            TimeSpan sourceOut, 
            Guid? id = null, 
            ObjectContent? content = null) : base(id ?? Guid.NewGuid())
        {

            ValidateRange(timelineStart, sourceIn, sourceOut);
            if (content is not null) ObjectLimits.Validate(content);

            Content = content;
            AssetId = assetId;
            TimelineStart = timelineStart;
            SourceIn = sourceIn;
            SourceOut = sourceOut;
        }

        public Guid AssetId { get; }

        public TimeSpan TimelineStart { get; private set; }
        public TimeSpan TimelineEnd => TimelineStart + Duration;
        public TimeSpan Duration => ToTimelineLength(SourceOut - SourceIn);

        public TimeSpan SourceIn { get; private set; }
        public TimeSpan SourceOut { get; private set; }

        public double Volume { get; private set; } = 1.0;
        public double Speed { get; private set; } = 1;

        public IReadOnlyList<ClipEffect> Effects => _effects;

        public IReadOnlyList<Keyframe> Keyframes => _keyframes;

        public ClipTransform Transform { get; private set; } = ClipTransform.Identity;

        public ObjectContent? Content { get; private set; }
        public bool IsObject => Content is not null;

        public bool AudioRemoved { get; private set; }

        public ClipTransition? TransitionIn { get; private set; }

        public void SetSpeed(double speed)
        {
            if (!double.IsFinite(speed) || speed < SpeedLimits.Min - 1e-9 || speed > SpeedLimits.Max + 1e-9)
                throw new DomainException("The speed must be between 0.1x and 4x.");
            if (IsObject)
                throw new DomainException("Speed cannot be changed for text and shapes.");

            speed = Math.Clamp(speed, SpeedLimits.Min, SpeedLimits.Max);

            ScaleKeyframes(Speed / speed);
            Speed = speed;
        }

        public ClipTemplate ToTemplate(Guid trackId, TrackKind trackKind, TimeSpan offset)
        {
            return new ClipTemplate(trackId, trackKind, AssetId, offset, SourceIn, SourceOut, 
                Volume, _effects, Transform, _keyframes, Content, AudioRemoved, Speed);
        }

        public void SetTransitionIn(ClipTransition? transition)
        {
            if (transition is not null)
            {
                if (!Enum.IsDefined(transition.Type)
                    || transition.Duration < TransitionLimits.MinDuration
                    || transition.Duration > TransitionLimits.MaxDuration)
                    throw new DomainException("Invalid transition.");
            }

            TransitionIn = transition;
        }

        public void SetAudioRemoved(bool value) => AudioRemoved = value;

        public static Clip CreateObject(ObjectContent content, TimeSpan timelineStart, TimeSpan duration)
        {
            return new Clip(Guid.Empty, timelineStart, TimeSpan.Zero, duration, null, content);
        }

        public void SetContent(ObjectContent content)
        {
            if (Content is null || content.GetType() != Content.GetType())
                throw new DomainException("Content can only be changed to an object of the same type.");

            ObjectLimits.Validate(content);
            Content = content;
        }

        public void SetVolume(double volume)
        {
            if (volume is < 0 or > 4)
                throw new DomainException("The volume should be in between of 0 and 4.");
            Volume = volume;
        }

        public void SetTransform(ClipTransform transform, IReadOnlyList<Keyframe>? keyframes = null)
        {
            ValidateTransform(transform);
            var sorted = keyframes is null ? null : NormalizeKeyframes(keyframes);

            Transform = transform;

            if (sorted is not null)
            {
                _keyframes.Clear();
                _keyframes.AddRange(sorted);
            }
        }

        public void AddEffect(ClipEffect effect) => _effects.Add(effect);

        public void RemoveEffect(ClipEffect effect) => _effects.Remove(effect);


        internal TimeSpan ToTimelineLength(TimeSpan sourceLength)
        {
            return TimeSpan.FromTicks((long)Math.Round(sourceLength.Ticks / Speed));
        }

        internal static Clip FromTemplate(ClipTemplate template, TimeSpan start)
        {
            var clip = new Clip(template.AssetId, start, template.SourceIn, template.SourceOut, content: template.Content);

            if (Math.Abs(template.Speed - 1) > 1e-9)
                clip.SetSpeed(template.Speed);

            clip.SetVolume(template.Volume);
            clip.SetTransform(template.Transform, template.Keyframes);
            clip.SetAudioRemoved(template.AudioRemoved);

            foreach (var effect in template.Effects)
                clip.AddEffect(effect);

            return clip;
        }

        internal Clip CreateCopy(TimeSpan timelineStart)
        {
            var copy = new Clip(AssetId, timelineStart, SourceIn, SourceOut, content: Content);

            if (Math.Abs(Speed - 1) > 1e-9)
                copy.SetSpeed(Speed);
            copy.SetVolume(Volume);
            copy.SetTransform(Transform, _keyframes);
            copy.SetAudioRemoved(AudioRemoved);

            foreach (var effect in _effects)
                copy.AddEffect(effect);

            return copy;
        }

        internal void MoveTo(TimeSpan newStart)
        {
            if (newStart < TimeSpan.Zero)
                throw new DomainException("Positon on the timeline should be a positive number.");
            TimelineStart = newStart;
        }

        internal void Trim(TimeSpan sourceIn, TimeSpan sourceOut)
        {
            ValidateRange(TimelineStart, sourceIn, sourceOut);
            SourceIn = sourceIn;
            SourceOut = sourceOut;
        }

        internal Clip SplitAt(TimeSpan timelinePosition)
        {
            var offset = timelinePosition - TimelineStart;
            if (offset <= TimeSpan.Zero || offset >= Duration)
                throw new DomainException("The split point must be inside the clip.");

            var sourceOffset = TimeSpan.FromTicks((long)Math.Round(offset.Ticks * Speed));

            var right = new Clip(AssetId, timelinePosition, SourceIn + sourceOffset, SourceOut, content: Content);
            right.Speed = Speed;
            right.SetVolume(Volume);
            right.Transform = Transform;
            right.AudioRemoved = AudioRemoved;

            if (_keyframes.Count > 0)
            {
                var previous = _keyframes.LastOrDefault(k => k.Time <= offset);
                var boundaryEasing = previous?.Easing == Easing.Hold ? Easing.Hold : Easing.Linear;
                var boundary = Keyframe.From(offset, KeyframeMath.Evaluate(Transform, _keyframes, offset), boundaryEasing);

                var leftKeys = _keyframes.Where(k => k.Time < offset).Append(boundary).ToList();
                var rightKeys = _keyframes
                    .Where(k => k.Time > offset)
                    .Select(k => k with { Time = k.Time - offset })
                    .Prepend(boundary with { Time = TimeSpan.Zero })
                    .ToList();

                _keyframes.Clear();
                _keyframes.AddRange(leftKeys);
                right._keyframes.AddRange(rightKeys);
            }

            foreach (var effect in _effects.Where(e => e is not FadeInEffect)) 
                right.AddEffect(effect);
            _effects.RemoveAll(e => e is FadeOutEffect);

            SourceOut = SourceIn + sourceOffset;

            return right;
        }

        internal void Resize(TimeSpan timelineStart, TimeSpan sourceIn, TimeSpan sourceOut)
        {
            ValidateRange(timelineStart, sourceIn, sourceOut);
            ShiftKeyframes(TimelineStart - timelineStart);
            TimelineStart = timelineStart;
            SourceIn = sourceIn;
            SourceOut = sourceOut;
        }

        internal void ApplyEffect(ClipEffect effect)
        {
            var invalid = effect switch
            {
                FadeInEffect f => f.Duration <= TimeSpan.Zero || f.Duration > EffectLimits.MaxFade,
                FadeOutEffect f => f.Duration <= TimeSpan.Zero || f.Duration > EffectLimits.MaxFade,
                ColorAdjustEffect c => c.Brightness < EffectLimits.MinBrightness || c.Brightness > EffectLimits.MaxBrightness
                                       || c.Contrast < EffectLimits.MinContrast || c.Contrast > EffectLimits.MaxContrast
                                       || c.Saturation < EffectLimits.MinSaturation || c.Saturation > EffectLimits.MaxSaturation,
                _ => false
            };

            if (invalid)
                throw new DomainException("The effect parameters are invalid.");

            var index = _effects.FindIndex(e => e.GetType() == effect.GetType());

            if (index >= 0)
                _effects[index] = effect;
            else
                _effects.Add(effect);
        }


        private void ShiftKeyframes(TimeSpan delta)
        {
            if (delta == TimeSpan.Zero) 
                return;

            for (var i = 0; i < _keyframes.Count; i++)
                _keyframes[i] = _keyframes[i] with { Time = _keyframes[i].Time + delta };
        }

        private static List<Keyframe> NormalizeKeyframes(IReadOnlyList<Keyframe> keyframes)
        {
            if (keyframes.Count > TransformLimits.MaxKeyframes)
                throw new DomainException($"A clip cannot have more than {TransformLimits.MaxKeyframes} keyframes.");

            var sorted = keyframes.OrderBy(k => k.Time).ToList();

            for (var i = 0; i < sorted.Count; i++)
            {
                var key = sorted[i];

                if (key.Time.Duration() > TransformLimits.MaxKeyframeTime)
                    throw new DomainException("The keyframe time is invalid.");

                if (!Enum.IsDefined(key.Easing))
                    throw new DomainException("Unknown keyframe easing.");

                ValidateTransform(new ClipTransform(key.X, key.Y, key.Scale, key.Rotation, key.Opacity));

                if (i > 0 && key.Time == sorted[i - 1].Time)
                    throw new DomainException("Two keyframes cannot have the same timestamp.");
            }

            return sorted;
        }

        private static void ValidateTransform(ClipTransform transform)
        {
            const double eps = 1e-9;

            static bool IsCrop(double value) =>
                double.IsFinite(value) && value >= 0 && value <= TransformLimits.MaxCrop + eps;

            var valid = double.IsFinite(transform.X) 
                        && double.IsFinite(transform.Y)
                        && double.IsFinite(transform.Scale) 
                        && double.IsFinite(transform.Rotation)
                        && double.IsFinite(transform.Opacity)
                        && Math.Abs(transform.X) <= TransformLimits.MaxOffset
                        && Math.Abs(transform.Y) <= TransformLimits.MaxOffset
                        && transform.Scale is >= TransformLimits.MinScale and <= TransformLimits.MaxScale
                        && Math.Abs(transform.Rotation) <= TransformLimits.MaxRotation
                        && transform.Opacity is >= TransformLimits.MinOpacity and <= TransformLimits.MaxOpacity
                        && IsCrop(transform.CropLeft) && IsCrop(transform.CropRight)
                        && IsCrop(transform.CropTop) && IsCrop(transform.CropBottom)
                        && transform.CropLeft + transform.CropRight <= TransformLimits.MaxCrop + eps
                        && transform.CropTop + transform.CropBottom <= TransformLimits.MaxCrop + eps;

            if (!valid)
                throw new DomainException("The clip position, scale, rotation, opacity, or crop is invalid.");
        }

        private void ScaleKeyframes(double factor)
        {
            if (Math.Abs(factor - 1) < 1e-9) return;

            for (var i = 0; i < _keyframes.Count; i++)
            {
                _keyframes[i] = _keyframes[i] with
                {
                    Time = TimeSpan.FromTicks((long)Math.Round(_keyframes[i].Time.Ticks * factor))
                };
            }
        }

        private static void ValidateRange(TimeSpan start, TimeSpan sourceIn, TimeSpan sourceOut)
        {
            if (start < TimeSpan.Zero)
                throw new DomainException("Position on the timeline cannot be a negative number.");
            if (sourceIn < TimeSpan.Zero || sourceOut <= sourceIn)
                throw new DomainException("Invalid data for the split function.");
        }
    }
}