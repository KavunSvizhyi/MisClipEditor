using MisClipEditor.Domain.Effects;
using MisClipEditor.Domain.Projects;
using MisClipEditor.Infrastructure.Preview;
using static MisClipEditor.Infrastructure.FFmpegFormat;

namespace MisClipEditor.Infrastructure
{
    internal static class AudioClipFilters
    {
        public static string Chain(
            Clip clip, TimeSpan head, TimeSpan tail, TimeSpan inDuration, TimeSpan outDuration,
            TimeSpan offset, TimeSpan delay)
        {
            var f = new List<string> { "asetpts=PTS-STARTPTS" };
            f.AddRange(AudioTempo.Filters(clip.Speed));
            f.Add($"aresample={AudioPreviewPlanner.SampleRate}");
            f.Add("aformat=sample_fmts=fltp:channel_layouts=stereo");

            if (Math.Abs(clip.Volume - 1.0) > 1e-9)
                f.Add($"volume={Num(clip.Volume)}");

            if (offset > TimeSpan.Zero)
                f.Add($"asetpts=PTS+{Sec(offset)}/TB");

            foreach (var e in clip.Effects.OfType<FadeInEffect>())
                f.Add($"afade=t=in:st={Sec(head)}:d={Sec(Clamp(e.Duration, clip))}");

            foreach (var e in clip.Effects.OfType<FadeOutEffect>())
            {
                var d = Clamp(e.Duration, clip);
                f.Add($"afade=t=out:st={Sec(head + clip.Duration - d)}:d={Sec(d)}");
            }

            if (inDuration > TimeSpan.Zero)
                f.Add($"afade=t=in:st=0:d={Sec(inDuration)}");

            if (outDuration > TimeSpan.Zero)
                f.Add($"afade=t=out:st={Sec(head + clip.Duration - outDuration / 2)}:d={Sec(outDuration)}");

            if (offset > TimeSpan.Zero)
                f.Add("asetpts=PTS-STARTPTS");

            var delayMs = (long)Math.Round(delay.TotalMilliseconds);
            f.Add($"adelay={delayMs}|{delayMs}");

            return string.Join(",", f);
        }

        public static TimeSpan SourceStart(Clip clip, TimeSpan head)
        {
            var start = clip.SourceIn - Scaled(head, clip.Speed);
            return start < TimeSpan.Zero ? TimeSpan.Zero : start;
        }

        private static TimeSpan Clamp(TimeSpan fade, Clip clip) =>
            fade > clip.Duration ? clip.Duration : fade;
    }
}
