using MisClipEditor.Domain.Effects;
using MisClipEditor.Domain.Projects;
using static MisClipEditor.Infrastructure.FFmpegFormat;

namespace MisClipEditor.Infrastructure.Preview
{
    internal static class PreviewFilters
    {
        public static string Graph(
            IReadOnlyList<PreviewClip> clips, TimeSpan segmentStart, PreviewSize size, double? fps, TimeSpan? length)
        {
            var canvas = $"color=c=black:s={size.Width}x{size.Height}:r={Num(fps ?? 30)}";
            if (length is { } span)
                canvas += $":d={Sec(span)}";

            var chains = new List<string> { $"{canvas}[base]" };
            var current = "base";

            for (var i = 0; i < clips.Count; i++)
            {
                var clip = clips[i];
                var offset = segmentStart - clip.TimelineStart; 

                chains.Add(
                    $"[{i}:v]{ClipVideoFilters.Chain(clip.Effects, clip.Duration, clip.Transform, clip.Keyframes, size.Width, size.Height, fps, offset, TimeSpan.Zero, clip.IsStill, clip.Speed)}[v{i}]");
                chains.Add($"[{current}][v{i}]{ClipVideoFilters.Overlay(clip.Transform, clip.Keyframes, TimeSpan.Zero, offset)}[m{i}]");
                current = $"m{i}";
            }

            chains.Add($"[{current}]format=yuv420p[vout]");
            return string.Join(";", chains);
        }

        public static string Layer(PreviewClip clip, TimeSpan offset, PreviewSize size)
        {
            var flips = new ClipTransform(
                FlipHorizontal: clip.Transform.FlipHorizontal, FlipVertical: clip.Transform.FlipVertical);

            return $"[0:v]{ClipVideoFilters.Chain(clip.Effects, clip.Duration, flips, [], size.Width, size.Height, null, offset, TimeSpan.Zero, clip.IsStill, clip.Speed)}," +
                   $"format=rgba,pad={size.Width}:{size.Height}:(ow-iw)/2:(oh-ih)/2:color=black@0,format=bgra[vout]";
        }
    }
}
