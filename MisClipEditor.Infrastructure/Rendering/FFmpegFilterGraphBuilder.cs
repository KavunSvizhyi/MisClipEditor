using MisClipEditor.Application.Abstractions;
using MisClipEditor.Application.Rendering;
using MisClipEditor.Domain.Effects;
using MisClipEditor.Domain.Projects;
using MisClipEditor.Infrastructure.Compositing;
using static MisClipEditor.Infrastructure.FFmpegFormat;

namespace MisClipEditor.Infrastructure.Rendering
{
    public sealed class FFmpegFilterGraphBuilder(IObjectImageProvider objects)
    {
        private const int AudioSampleRate = 48000;

        public FFmpegRenderPlan Build(RenderRequest request)
        {
            var project = request.Project;
            var s = request.Settings;
            Validate(s);

            var total = project.Timeline.Duration;
            if (total <= TimeSpan.Zero)
                throw new InvalidOperationException("Таймлайн порожній — нічого рендерити.");

            var pieces = PieceBuilder.Build(project, clip =>
            {
                if (clip.Content is { } content) return (objects.GetImagePath(content), true);

                var asset = project.GetAsset(clip.AssetId);
                return (asset.FilePath, asset.IsStill);
            });

            var video = LayerComposer.Compose(pieces, TimeSpan.Zero, total, s.Width, s.Height, s.FrameRate, TimeSpan.Zero);

            var inputs = video.Inputs
                .Select(i => i.IsStill
                    ? new FFmpegInput(i.Path, TimeSpan.Zero, i.SourceLength, Loop: true)
                    : new FFmpegInput(i.Path, i.SourceStart, i.SourceLength))
                .ToList();

            var chains = new List<string>(video.Chains) { $"[{video.Output}]format=yuv420p[vout]" };
            var audioLabels = new List<string>();

            foreach (var track in project.Timeline.Tracks)
            {
                if (track.IsMuted) continue;

                var durations = project.GetTransitionDurations(track);

                foreach (var clip in track.Clips)
                {
                    if (clip.IsObject || clip.AudioRemoved) continue;

                    var asset = project.GetAsset(clip.AssetId);
                    if (!asset.HasAudio) continue;

                    durations.TryGetValue(clip.Id, out var d);
                    var head = d.In / 2;
                    var tail = d.Out / 2;

                    var read = AudioClipFilters.Read(clip, head, TimeSpan.Zero);
                    var index = inputs.Count;

                    inputs.Add(new FFmpegInput(
                        asset.FilePath, read.SourceStart,
                        AudioClipFilters.ReadLength(clip, head, tail, TimeSpan.Zero, read.Silence)));

                    chains.Add($"[{index}:a]{AudioClipFilters.Chain(clip, head, d.In, d.Out, TimeSpan.Zero, read.Silence, clip.TimelineStart - head)}[a{index}]");
                    audioLabels.Add($"a{index}");
                }
            }

            var silence = $"anullsrc=r={AudioSampleRate}:cl=stereo,atrim=duration={Sec(total)}";
            if (audioLabels.Count == 0)
            {
                chains.Add($"{silence}[aout]");
            }
            else
            {
                chains.Add($"{silence}[abase]");
                var labels = string.Concat(audioLabels.Select(l => $"[{l}]"));
                chains.Add($"[abase]{labels}amix=inputs={audioLabels.Count + 1}:normalize=0:duration=longest[aout]");
            }

            return new FFmpegRenderPlan(inputs, string.Join(";", chains), total);
        }

        private static void Validate(RenderSettings s)
        {
            if (s.Width <= 0 || s.Height <= 0 || s.Width % 2 != 0 || s.Height % 2 != 0)
                throw new ArgumentException("Width and height values should be positive.");
            if (s.FrameRate <= 0)
                throw new ArgumentException("Framerate should be larger then 0.");
            if (s.Crf is < 0 or > 51)
                throw new ArgumentException("CRF should be in range [0; 51].");
        }
    }
}
