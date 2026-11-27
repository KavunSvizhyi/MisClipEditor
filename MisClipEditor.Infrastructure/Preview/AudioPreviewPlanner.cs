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

                var durations = project.GetTransitionDurations(track);

                foreach (var clip in track.Clips)
                {
                    if (clip.IsObject) continue;

                    var asset = project.GetAsset(clip.AssetId);
                    if (!asset.HasAudio || clip.AudioRemoved) continue;

                    durations.TryGetValue(clip.Id, out var d);
                    var head = d.In / 2;
                    var tail = d.Out / 2;

                    var extStart = clip.TimelineStart - head;
                    var extEnd = clip.TimelineEnd + tail;
                    if (extEnd <= from) continue;   

                    var offset = from > extStart ? from - extStart : TimeSpan.Zero;
                    var delay = extStart > from ? extStart - from : TimeSpan.Zero;

                    var read = AudioClipFilters.Read(clip, head, offset);
                    var index = inputs.Count;

                    inputs.Add(new FFmpegInput(
                        asset.FilePath, read.SourceStart,
                        AudioClipFilters.ReadLength(clip, head, tail, offset, read.Silence)));

                    chains.Add($"[{index}:a]{AudioClipFilters.Chain(clip, head, d.In, d.Out, offset, read.Silence, delay)}[a{index}]");
                    labels.Add($"[a{index}]");
                }
            }

            if (inputs.Count == 0) return null;

            chains.Add($"anullsrc=r={SampleRate}:cl=stereo,atrim=duration={Sec(total - from)}[abase]");
            chains.Add($"[abase]{string.Concat(labels)}amix=inputs={inputs.Count + 1}:normalize=0:duration=longest[aout]");

            return new AudioPreviewPlan(inputs, string.Join(";", chains));
        }
    }
}
