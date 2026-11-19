using System.Runtime.CompilerServices;
using MisClipEditor.Application.Abstractions;
using MisClipEditor.Domain.Projects;
using static MisClipEditor.Infrastructure.FFmpegFormat;

namespace MisClipEditor.Infrastructure.Preview
{
    public sealed class FFmpegPreviewService : IPreviewService
    {
        private const double MaxPreviewFps = 30;

        private static readonly TimeSpan WarmUpLead = TimeSpan.FromSeconds(1.5);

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

            FFmpegRun? warm = null;

            try
            {
                for (var i = 0; i < segments.Count; i++)
                {
                    ct.ThrowIfCancellationRequested();
                    var segment = segments[i];

                    if (segment.Clip is null)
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
                                && segments[i + 1].Clip is not null)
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

        private static FFmpegRun StartSegment(PreviewSegment segment, PreviewSize size, double fps)
        {
            var clip = segment.Clip!;
            var offset = segment.Start - clip.TimelineStart;

            return FFmpegRun.Start(Arguments(clip, offset, segment.End - segment.Start, size, fps));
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
