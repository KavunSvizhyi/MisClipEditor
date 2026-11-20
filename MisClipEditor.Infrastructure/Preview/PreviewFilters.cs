using MisClipEditor.Domain.Effects;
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
                    $"[{i}:v]{ClipVideoFilters.Chain(clip.Effects, clip.Duration, clip.Transform, size.Width, size.Height, fps, offset, TimeSpan.Zero)}[v{i}]");
                chains.Add($"[{current}][v{i}]{ClipVideoFilters.Overlay(clip.Transform)}[m{i}]");
                current = $"m{i}";
            }

            chains.Add($"[{current}]format=yuv420p[vout]");
            return string.Join(";", chains);
        }
    }
}
