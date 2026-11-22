using MisClipEditor.Domain.Effects;
using MisClipEditor.Domain.Projects;
using static MisClipEditor.Infrastructure.FFmpegFormat;

namespace MisClipEditor.Infrastructure
{
    internal static class ClipVideoFilters
    {
        public static string Chain(
            IReadOnlyList<ClipEffect> effects, TimeSpan clipDuration, ClipTransform transform,
            int width, int height, double? fps, TimeSpan offset, TimeSpan placeAt, bool hasAlpha = false)
        {
            var f = new List<string> { "setpts=PTS-STARTPTS" };

            if (fps is { } rate)
                f.Add($"fps={Num(rate)}");

            f.Add($"scale={width}:{height}:force_original_aspect_ratio=decrease:force_divisible_by=2");

            if (transform.HasCrop)
            {
                var (l, t, r, b) = (Num(transform.CropLeft), Num(transform.CropTop),
                                    Num(transform.CropRight), Num(transform.CropBottom));

                f.Add($"crop=w='max(2,2*trunc(iw*(1-{l}-{r})/2))':h='max(2,2*trunc(ih*(1-{t}-{b})/2))'" +
                      $":x='2*trunc(iw*{l}/2)':y='2*trunc(ih*{t}/2)'");
            }

            if (Math.Abs(transform.Scale - 1) > 1e-9)
            {
                var s = Num(transform.Scale);
                f.Add($"scale=w='max(2,trunc(iw*{s}/2)*2)':h='max(2,trunc(ih*{s}/2)*2)'");
            }

            f.Add("setsar=1");
            f.Add(hasAlpha ? "format=yuva420p" : "format=yuv420p");

            foreach (var c in effects.OfType<ColorAdjustEffect>())
                f.Add($"eq=brightness={Num(c.Brightness)}:contrast={Num(c.Contrast)}:saturation={Num(c.Saturation)}");

            var rotated = Math.Abs(transform.Rotation) > 1e-9;
            var translucent = transform.Opacity < 1 - 1e-9;

            if (rotated || translucent)
            {
                f.Add("format=rgba");

                if (rotated)
                {
                    var angle = Num(transform.Rotation * Math.PI / 180);
                    f.Add($"rotate=a={angle}:ow='2*trunc(rotw({angle})/2)':oh='2*trunc(roth({angle})/2)':c=black@0");
                }

                if (translucent)
                    f.Add($"colorchannelmixer=aa={Num(transform.Opacity)}");
            }

            if (offset > TimeSpan.Zero)
                f.Add($"setpts=PTS+{Sec(offset)}/TB");

            var fadeIns = effects.OfType<FadeInEffect>().ToList();
            var fadeOuts = effects.OfType<FadeOutEffect>().ToList();
            if (fadeIns.Count + fadeOuts.Count > 0)
            {
                f.Add("format=yuva420p");

                foreach (var e in fadeIns)
                    f.Add($"fade=t=in:st=0:d={Sec(Clamp(e.Duration, clipDuration))}:alpha=1");

                foreach (var e in fadeOuts)
                {
                    var d = Clamp(e.Duration, clipDuration);
                    f.Add($"fade=t=out:st={Sec(clipDuration - d)}:d={Sec(d)}:alpha=1");
                }
            }

            f.Add($"setpts=PTS-STARTPTS+{Sec(placeAt)}/TB");

            return string.Join(",", f);
        }

        public static string Overlay(ClipTransform transform) =>
            $"overlay=x=(W-w)/2+({Num(transform.X)})*W:y=(H-h)/2+({Num(transform.Y)})*H:eof_action=pass:format=auto";

        private static TimeSpan Clamp(TimeSpan fade, TimeSpan clipDuration) =>
            fade > clipDuration ? clipDuration : fade;
    }
}
