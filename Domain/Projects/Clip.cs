using MisClipEditor.Domain.Common;
using MisClipEditor.Domain.Effects;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Domain.Projects
{
    public sealed class Clip : Entity
    {
        private readonly List<ClipEffect> _effects = [];

        public Clip(
            Guid assetId, 
            TimeSpan timelineStart, 
            TimeSpan sourceIn, 
            TimeSpan sourceOut, 
            Guid? id = null) : base(id ?? Guid.NewGuid())
        {
            ValidateRange(timelineStart, sourceIn, sourceOut);
            AssetId = assetId;
            TimelineStart = timelineStart;
            SourceIn = sourceIn;
            SourceOut = sourceOut;
        }

        public Guid AssetId { get; }

        public TimeSpan TimelineStart { get; private set; }

        public TimeSpan SourceIn { get; private set; }
        public TimeSpan SourceOut { get; private set; }

        public double Volume { get; private set; } = 1.0;

        public TimeSpan Duration => SourceOut - SourceIn;
        public TimeSpan TimelineEnd => TimelineStart + Duration;

        public IReadOnlyList<ClipEffect> Effects => _effects;

        public ClipTransform Transform { get; private set; } = ClipTransform.Identity;

        public void SetVolume(double volume)
        {
            if (volume is < 0 or > 4)
                throw new DomainException("The volume should be in between of 0 and 4.");
            Volume = volume;
        }

        public void SetTransform(ClipTransform transform)
        {
            const double eps = 1e-9;

            static bool IsCrop(double value) =>
                double.IsFinite(value) && value >= 0 && value <= TransformLimits.MaxCrop + eps;

            var valid = double.IsFinite(transform.X) && double.IsFinite(transform.Y)
                        && double.IsFinite(transform.Scale) && double.IsFinite(transform.Rotation)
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
                throw new DomainException("Некоректні положення, масштаб, поворот, непрозорість чи обрізка кліпа.");

            Transform = transform;
        }

        public void AddEffect(ClipEffect effect) => _effects.Add(effect);

        public void RemoveEffect(ClipEffect effect) => _effects.Remove(effect);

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
                throw new DomainException("Offset should be on the clip.");

            var right = new Clip(AssetId, timelinePosition, SourceIn + offset, SourceOut);
            right.SetVolume(Volume);
            right.Transform = Transform;

            foreach (var e in _effects.Where(e => e is not FadeInEffect))
                right.AddEffect(e);
            _effects.RemoveAll(e => e is FadeOutEffect);

            SourceOut = SourceIn + offset;
            return right;
        }

        internal void Resize(TimeSpan timelineStart, TimeSpan sourceIn, TimeSpan sourceOut)
        {
            ValidateRange(timelineStart, sourceIn, sourceOut);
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
                throw new DomainException("Некоректні параметри ефекту.");

            var index = _effects.FindIndex(e => e.GetType() == effect.GetType());
            if (index >= 0)
                _effects[index] = effect;
            else
                _effects.Add(effect);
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
