using MisClipEditor.Application.Abstractions;
using MisClipEditor.Domain.Projects;
using System.Globalization;
using System.Runtime.CompilerServices;
using static MisClipEditor.Infrastructure.FFmpegFormat;

namespace MisClipEditor.Infrastructure.Preview
{
    public sealed class FFmpegPreviewService(IObjectImageProvider objects, IProxyService proxies) : IPreviewService
    {
        private const double MaxPreviewFps = 30;

        private static readonly TimeSpan TailMargin = TimeSpan.FromSeconds(1);

        private static readonly TimeSpan WarmUpLead = TimeSpan.FromSeconds(3);

        public Task<PreviewFrame> RenderFrameAsync(
            VideoProject project, TimeSpan time, int width, CancellationToken ct = default)
        {
            var size = PreviewSize.For(project.Settings, width);
            return RenderCompositeAsync(PreviewPlanner.ClipsAt(project, time, objects, proxies), time, size, ct);
        }

        private static async Task<PreviewFrame> RenderCompositeAsync(
            IReadOnlyList<PreviewClip> clips, TimeSpan time, PreviewSize size, CancellationToken ct)
        {
            if (clips.Count == 0)
                return PreviewFrame.Black(time, size.Width, size.Height);

            var pixels = new byte[size.FrameBytes];
            using var run = FFmpegRun.Start(Arguments(clips, time, null, size, null));

            if (await run.ReadFrameAsync(pixels, ct))
                return new PreviewFrame(time, size.Width, size.Height, pixels);

            await run.WaitForExitAsync(ct);
            if (run.ExitCode != 0)
                throw new InvalidOperationException(run.Describe());

            return PreviewFrame.Black(time, size.Width, size.Height);
        }

        public async Task<PreviewLayers> RenderLayersAsync(
            VideoProject project, TimeSpan time, Guid clipId, int width, CancellationToken ct = default)
        {
            var size = PreviewSize.For(project.Settings, width);
            var visible = PreviewPlanner.ClipsAt(project, time, objects, proxies);
            var selected = visible.FirstOrDefault(c => c.Id == clipId);
            var others = visible.Where(c => c.Id != clipId).ToList();

            var background = RenderCompositeAsync(others, time, size, ct);
            var layer = selected is null
                ? Task.FromResult<PreviewFrame?>(null)
                : RenderLayerAsync(selected, time, size, ct);

            await Task.WhenAll(background, layer);
            return new PreviewLayers(background.Result, layer.Result);
        }

        private static async Task<PreviewFrame?> RenderLayerAsync(
            PreviewClip clip, TimeSpan time, PreviewSize size, CancellationToken ct)
        {
            var offset = time - clip.TimelineStart;
            var args = new List<string> { "-hide_banner", "-loglevel", "error", "-nostdin" };
            AddInput(args, clip, offset, null, null);
            args.AddRange([
                "-filter_complex", PreviewFilters.Layer(clip, offset, size),
                "-map", "[vout]", "-frames:v", "1",
                "-pix_fmt", "bgra", "-f", "rawvideo", "pipe:1"
            ]);

            var pixels = new byte[size.FrameBytes];
            using var run = FFmpegRun.Start(args);

            if (await run.ReadFrameAsync(pixels, ct))
                return new PreviewFrame(time, size.Width, size.Height, pixels);

            await run.WaitForExitAsync(ct);
            if (run.ExitCode != 0)
                throw new InvalidOperationException(run.Describe());

            return null;
        }

        public async IAsyncEnumerable<PreviewFrame> PlayAsync(
            VideoProject project, TimeSpan from, int width,
            [EnumeratorCancellation] CancellationToken ct = default)
        {
            var size = PreviewSize.For(project.Settings, width);
            var fps = Math.Min(project.Settings.FrameRate, MaxPreviewFps);
            var segments = PreviewPlanner.Plan(project, from, project.Timeline.Duration, objects, proxies);

            FFmpegRun? warm = null;

            try
            {
                for (var i = 0; i < segments.Count; i++)
                {
                    ct.ThrowIfCancellationRequested();
                    var segment = segments[i];

                    if (segment.Clips.Count == 0)
                    {
                        yield return PreviewFrame.Black(segment.Start, size.Width, size.Height);
                        continue;
                    }

                    var run = warm ?? StartSegment(segment, size, fps);
                    warm = null;

                    using (run)
                    {
                        var buffer = new byte[size.FrameBytes];
                        var index = 0;

                        while (await run.ReadFrameAsync(buffer, ct))
                        {
                            var time = segment.Start + TimeSpan.FromSeconds(index / fps);
                            yield return new PreviewFrame(time, size.Width, size.Height, buffer);
                            index++;

                            if (warm is null
                                && segment.End - time <= WarmUpLead
                                && i + 1 < segments.Count
                                && segments[i + 1].Clips.Count > 0)
                            {
                                warm = StartSegment(segments[i + 1], size, fps);
                            }
                        }

                        if (index == 0)
                        {
                            await run.WaitForExitAsync(ct);
                            if (run.ExitCode != 0)
                                throw new InvalidOperationException(run.Describe());
                        }
                    }
                }
            }
            finally
            {
                warm?.Dispose();  
            }
        }

        private static FFmpegRun StartSegment(PreviewSegment segment, PreviewSize size, double fps) =>
            FFmpegRun.Start(Arguments(segment.Clips, segment.Start, segment.End - segment.Start, size, fps));

        private static int FrameCount(TimeSpan length, double fps) =>
            (int)Math.Max(1, Math.Ceiling(length.TotalSeconds * fps - 1e-6));

        private static void AddInput(
            List<string> args, PreviewClip clip, TimeSpan offset, TimeSpan? length, double? fps)
        {
            if (clip.IsStill)
            {
                if (fps is { } rate)
                    args.AddRange(["-framerate", Num(rate)]);

                args.AddRange(["-loop", "1"]);
            }
            else
            {
                args.AddRange(["-ss", Sec(clip.SourceIn + Scaled(offset, clip.Speed))]);
            }

            if (length is { } span)
                args.AddRange(["-t", Sec(Scaled(span + TailMargin, clip.IsStill ? 1 : clip.Speed))]);

            args.AddRange(["-i", clip.Path]);
        }

        private static List<string> Arguments(
            IReadOnlyList<PreviewClip> clips, TimeSpan start, TimeSpan? length, PreviewSize size, double? fps)
        {
            var args = new List<string> { "-hide_banner", "-loglevel", "error", "-nostdin" };

            foreach (var clip in clips)
                AddInput(args, clip, start - clip.TimelineStart, length, fps);

            args.AddRange(["-filter_complex", PreviewFilters.Graph(clips, start, size, fps, length), "-map", "[vout]"]);

            var frames = length is { } span && fps is { } rate ? FrameCount(span, rate) : 1;
            args.AddRange(["-frames:v", frames.ToString(CultureInfo.InvariantCulture)]);

            args.AddRange(["-pix_fmt", "bgra", "-f", "rawvideo", "pipe:1"]);
            return args;
        }
    }
}
