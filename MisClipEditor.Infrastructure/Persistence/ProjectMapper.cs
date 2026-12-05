using MisClipEditor.Domain.Effects;
using MisClipEditor.Domain.Media;
using MisClipEditor.Domain.Objects;
using MisClipEditor.Domain.Projects;
using MisClipEditor.Infrastructure.Persistence.DTO;

namespace MisClipEditor.Infrastructure.Persistence
{
    internal static class ProjectMapper
    {
        public static ProjectFileDto ToDto(VideoProject p) => new(
            ProjectFileDto.CurrentVersion,
            p.Id,
            p.Name,
            new SettingsDto(p.Settings.Width, p.Settings.Height, p.Settings.FrameRate),
            p.Assets.Select(a => new AssetDto(
                a.Id, a.FilePath, a.Kind, a.Duration, a.Width, a.Height, a.FrameRate, a.HasAudio)).ToList(),
            p.Timeline.Tracks.Select(ToDto).ToList());

        public static VideoProject ToDomain(ProjectFileDto dto)
        {
            var assets = dto.Assets.Select(a => new MediaAsset(
                a.FilePath, a.Kind, a.Duration, a.Width, a.Height, a.FrameRate, a.HasAudio, a.Id));

            return VideoProject.Restore(
                dto.Id,
                dto.Name,
                new ProjectSettings(dto.Settings.Width, dto.Settings.Height, dto.Settings.FrameRate),
                assets,
                dto.Tracks.Select(ToTrack));
        }


        private static TrackDto ToDto(Track t)
        {
            return new TrackDto(t.Id, t.Kind, t.Name, t.IsMuted, t.IsLocked,
            t.Clips.Select(c => new ClipDto(
                c.Id, 
                c.AssetId, 
                c.TimelineStart, 
                c.SourceIn, 
                c.SourceOut, 
                c.Volume,
                c.Effects.Select(ToDto).ToList(),
                TransformToDto(c.Transform),
                c.Content is { } content ? ContentToDto(content) : null,
                c.Keyframes.Count == 0 ? null : c.Keyframes.Select(KeyframeToDto).ToList(), 
                c.AudioRemoved, 
                c.Speed,
                c.TransitionIn is { } transition ? new TransitionDto(transition.Type, transition.Duration) : null)).ToList());
        }

        private static EffectDto ToDto(ClipEffect e) => e switch
        {
            FadeInEffect f => new FadeInDto(f.Duration),
            FadeOutEffect f => new FadeOutDto(f.Duration),
            ColorAdjustEffect c => new ColorAdjustDto(c.Brightness, c.Contrast, c.Saturation),
            _ => throw new NotSupportedException(
                $"Effect {e.GetType().Name} is not supported by the project file format.")
        };

        private static Track ToTrack(TrackDto t)
        {
            var track = new Track(t.Kind, t.Name, t.Id);

            foreach (var c in t.Clips)
            {
                var clip = new Clip(
                    c.AssetId, c.TimelineStart, c.SourceIn, c.SourceOut, c.Id,
                    c.Content is { } contentDto ? ContentFromDto(contentDto) : null);

                if (Math.Abs(c.Speed - 1) > 1e-9)
                    clip.SetSpeed(c.Speed);

                if (c.TransitionIn is { } storedTransition)
                    clip.SetTransitionIn(new ClipTransition(storedTransition.Type, storedTransition.Duration));

                clip.SetVolume(c.Volume);

                var keys = c.Keyframes?.Select(KeyframeFromDto).ToList();

                if (c.Transform is { } transform)
                    clip.SetTransform(TransformFromDto(transform), keys);
                else if (keys is { Count: > 0 })
                    clip.SetTransform(ClipTransform.Identity, keys);

                clip.SetAudioRemoved(c.AudioRemoved);

                foreach (var e in c.Effects)
                    clip.AddEffect(ToEffect(e));

                track.AddClip(clip);
            }

            track.IsMuted = t.IsMuted;
            track.IsLocked = t.IsLocked;
            return track;
        }

        private static ClipEffect ToEffect(EffectDto e) => e switch
        {
            FadeInDto f => new FadeInEffect(f.Duration),
            FadeOutDto f => new FadeOutEffect(f.Duration),
            ColorAdjustDto c => new ColorAdjustEffect(c.Brightness, c.Contrast, c.Saturation),
            _ => throw new NotSupportedException($"Unknown effect {e.GetType().Name}.")
        };

        private static TransformDto? TransformToDto(ClipTransform t)
        {
            return t.IsIdentity ? null : new TransformDto(
                    t.X, t.Y, t.Scale, t.Rotation, t.Opacity,
                    t.CropLeft, t.CropTop, t.CropRight, t.CropBottom, t.FlipHorizontal, t.FlipVertical);
        }

        private static ClipTransform TransformFromDto(TransformDto d)
        {
            return new ClipTransform(d.X, d.Y, d.Scale, d.Rotation, d.Opacity,
                d.CropLeft, d.CropTop, d.CropRight, d.CropBottom, d.FlipHorizontal, d.FlipVertical);
        }

        private static ContentDto ContentToDto(ObjectContent c) => c switch
        {
            ShapeContent s => new ShapeContentDto(
                s.Width, s.Height, s.Shape, s.FillColor, s.StrokeColor, s.StrokeWidth, s.CornerRadius),
            TextContent t => new TextContentDto(
                t.Width, t.Height, t.Text, t.FontFamily, t.FontSize, t.Bold, t.Italic, t.Align, t.Color),
            _ => throw new NotSupportedException($"Object {c.GetType().Name} is not supported by the file format.")
        };

        private static ObjectContent ContentFromDto(ContentDto c) => c switch
        {
            ShapeContentDto s => new ShapeContent(
                s.Width, s.Height, s.Shape, s.FillColor, s.StrokeColor, s.StrokeWidth, s.CornerRadius),
            TextContentDto t => new TextContent(
                t.Width, t.Height, t.Text, t.FontFamily, t.FontSize, t.Bold, t.Italic, t.Align, t.Color),
            _ => throw new NotSupportedException($"Unknown object type {c.GetType().Name}.")
        };

        private static KeyframeDto KeyframeToDto(Keyframe k)
        {
            return new KeyframeDto(k.Time, k.X, k.Y, k.Scale, k.Rotation, k.Opacity, k.Easing);
        }

        private static Keyframe KeyframeFromDto(KeyframeDto k)
        {
            return new Keyframe(k.Time, k.X, k.Y, k.Scale, k.Rotation, k.Opacity, k.Easing);
        }
    }
}
