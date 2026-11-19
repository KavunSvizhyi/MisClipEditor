using MisClipEditor.Domain.Effects;
using static MisClipEditor.Infrastructure.FFmpegFormat;

namespace MisClipEditor.Infrastructure.Preview
{
    internal static class PreviewFilters
    {
        public static string VideoChain(PreviewClip clip, TimeSpan offset, PreviewSize size, double? fps)
        {
            var f = new List<string> { "setpts=PTS-STARTPTS" };

            if (fps is { } rate)
                f.Add($"fps={Num(rate)}");

            f.Add($"scale={size.Width}:{size.Height}:force_original_aspect_ratio=decrease");
            f.Add($"pad={size.Width}:{size.Height}:(ow-iw)/2:(oh-ih)/2:black");
            f.Add("setsar=1");
            f.Add("format=yuv420p");

            foreach (var c in clip.Effects.OfType<ColorAdjustEffect>())
                f.Add($"eq=brightness={Num(c.Brightness)}:contrast={Num(c.Contrast)}:saturation={Num(c.Saturation)}");

            f.Add($"setpts=PTS+{Sec(offset)}/TB");

            foreach (var e in clip.Effects.OfType<FadeInEffect>())
                f.Add($"fade=t=in:st=0:d={Sec(Clamp(e.Duration, clip))}");

            foreach (var e in clip.Effects.OfType<FadeOutEffect>())
            {
                var d = Clamp(e.Duration, clip);
                f.Add($"fade=t=out:st={Sec(clip.Duration - d)}:d={Sec(d)}");
            }

            f.Add("setpts=PTS-STARTPTS");

            return string.Join(",", f);
        }

        private static TimeSpan Clamp(TimeSpan fade, PreviewClip clip) =>
            fade > clip.Duration ? clip.Duration : fade;
    }
}
