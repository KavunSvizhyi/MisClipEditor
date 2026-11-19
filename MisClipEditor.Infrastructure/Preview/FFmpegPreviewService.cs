using System.Runtime.CompilerServices;
using MisClipEditor.Application.Abstractions;
using MisClipEditor.Domain.Projects;
using static MisClipEditor.Infrastructure.FFmpegFormat;

namespace MisClipEditor.Infrastructure.Preview
{
    public sealed class FFmpegPreviewService : IPreviewService
    {
        private const double MaxPreviewFps = 30;

        public async Task<PreviewFrame> RenderFrameAsync(
            VideoProject project, TimeSpan time, int width, CancellationToken ct = default)
        {
            var size = PreviewSize.For(project.Settings, width);
            var clip = PreviewPlanner.ClipAt(project, time);

            if (clip is null)
                return PreviewFrame.Black(time, size.Width, size.Height);

            var pixels = new byte[size.FrameBytes];
            using var run = FFmpegRun.Start(Arguments(clip, time - clip.TimelineStart, null, size, null));

            if (await run.ReadFrameAsync(pixels, ct))
                return new PreviewFrame(time, size.Width, size.Height, pixels);

            await run.WaitForExitAsync(ct);
            if (run.ExitCode != 0)
                throw new InvalidOperationException(run.Describe());

            return PreviewFrame.Black(time, size.Width, size.Height);
        }

        public async IAsyncEnumerable<PreviewFrame> PlayAsync(
            VideoProject project, TimeSpan from, int width,
            [EnumeratorCancellation] CancellationToken ct = default)
        {
            var size = PreviewSize.For(project.Settings, width);
            var fps = Math.Min(project.Settings.FrameRate, MaxPreviewFps);
            var segments = PreviewPlanner.Plan(project, from, project.Timeline.Duration);

            foreach (var segment in segments)
            {
                ct.ThrowIfCancellationRequested();

                if (segment.Clip is null)
                {
                    yield return PreviewFrame.Black(segment.Start, size.Width, size.Height);
                    continue;
                }

                await foreach (var frame in StreamSegmentAsync(segment, size, fps, ct))
                    yield return frame;
            }
        }

        private static async IAsyncEnumerable<PreviewFrame> StreamSegmentAsync(
            PreviewSegment segment, PreviewSize size, double fps,
            [EnumeratorCancellation] CancellationToken ct)
        {
            var clip = segment.Clip!;
            var offset = segment.Start - clip.TimelineStart;

            using var run = FFmpegRun.Start(Arguments(clip, offset, segment.End - segment.Start, size, fps));

            var buffer = new byte[size.FrameBytes];
            var index = 0;

            while (await run.ReadFrameAsync(buffer, ct))
            {
                yield return new PreviewFrame(
                    segment.Start + TimeSpan.FromSeconds(index / fps), size.Width, size.Height, buffer);
                index++;
            }

            if (index == 0)
            {
                await run.WaitForExitAsync(ct);
                if (run.ExitCode != 0)
                    throw new InvalidOperationException(run.Describe());
            }
        }

        private static List<string> Arguments(
            PreviewClip clip, TimeSpan offset, TimeSpan? length, PreviewSize size, double? fps)
        {
            var args = new List<string>
        {
            "-hide_banner", "-loglevel", "error", "-nostdin",
            "-ss", Sec(clip.SourceIn + offset)
        };

            if (length is { } span)
            {
                args.Add("-t");
                args.Add(Sec(span));
            }

            args.AddRange(["-i", clip.Path, "-an", "-sn", "-vf", PreviewFilters.VideoChain(clip, offset, size, fps)]);

            if (length is null)
                args.AddRange(["-frames:v", "1"]);

            args.AddRange(["-pix_fmt", "bgra", "-f", "rawvideo", "pipe:1"]);
            return args;
        }
    }
}
