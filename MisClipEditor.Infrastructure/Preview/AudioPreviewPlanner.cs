using MisClipEditor.Domain.Effects;
using MisClipEditor.Domain.Projects;
using MisClipEditor.Infrastructure.Rendering;
using static MisClipEditor.Infrastructure.FFmpegFormat;

namespace MisClipEditor.Infrastructure.Preview
{
    internal static class AudioPreviewPlanner
    {
        public const int SampleRate = 48000;
        public const int Channels = 2;

        public static AudioPreviewPlan? Plan(VideoProject project, TimeSpan from)
        {
            if (from < TimeSpan.Zero) from = TimeSpan.Zero;

            var total = project.Timeline.Duration;
            if (from >= total) return null;

            var inputs = new List<FFmpegInput>();
            var chains = new List<string>();
            var labels = new List<string>();

            foreach (var track in project.Timeline.Tracks)
            {
                if (track.IsMuted) continue;

                foreach (var clip in track.Clips)
                {
                    if (clip.TimelineEnd <= from) continue;
                    if (clip.IsObject) continue;

                    var asset = project.GetAsset(clip.AssetId);
                    if (!asset.HasAudio || clip.AudioRemoved) continue;

                    var offset = from > clip.TimelineStart ? from - clip.TimelineStart : TimeSpan.Zero;
                    var delay = clip.TimelineStart > from ? clip.TimelineStart - from : TimeSpan.Zero;

                    var index = inputs.Count;
                    inputs.Add(new FFmpegInput(
                        asset.FilePath,
                        clip.SourceIn + Scaled(offset, clip.Speed),
                        Scaled(clip.Duration - offset, clip.Speed)));
                    chains.Add($"[{index}:a]{Chain(clip, offset, delay)}[a{index}]");
                    labels.Add($"[a{index}]");
                }
            }

            if (inputs.Count == 0) return null;

            chains.Add($"anullsrc=r={SampleRate}:cl=stereo,atrim=duration={Sec(total - from)}[abase]");
            chains.Add($"[abase]{string.Concat(labels)}amix=inputs={inputs.Count + 1}:normalize=0:duration=longest[aout]");

            return new AudioPreviewPlan(inputs, string.Join(";", chains));
        }

        private static string Chain(Clip clip, TimeSpan offset, TimeSpan delay)
        {
            var f = new List<string> { "asetpts=PTS-STARTPTS" };
            f.AddRange(AudioTempo.Filters(clip.Speed));
            f.Add($"aresample={SampleRate}");
            f.Add("aformat=sample_fmts=fltp:channel_layouts=stereo");

            if (Math.Abs(clip.Volume - 1.0) > 1e-9)
                f.Add($"volume={Num(clip.Volume)}");

            f.Add($"asetpts=PTS+{Sec(offset)}/TB");

            foreach (var e in clip.Effects.OfType<FadeInEffect>())
                f.Add($"afade=t=in:st=0:d={Sec(Clamp(e.Duration, clip))}");

            foreach (var e in clip.Effects.OfType<FadeOutEffect>())
            {
                var d = Clamp(e.Duration, clip);
                f.Add($"afade=t=out:st={Sec(clip.Duration - d)}:d={Sec(d)}");
            }

            f.Add("asetpts=PTS-STARTPTS");

            var delayMs = (long)Math.Round(delay.TotalMilliseconds);
            f.Add($"adelay={delayMs}|{delayMs}");

            return string.Join(",", f);
        }

        private static TimeSpan Clamp(TimeSpan fade, Clip clip) =>
            fade > clip.Duration ? clip.Duration : fade;
    }
}
