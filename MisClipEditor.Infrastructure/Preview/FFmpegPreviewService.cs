using MisClipEditor.Application.Abstractions;
using MisClipEditor.Domain.Projects;
using MisClipEditor.Infrastructure.Compositing;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using static MisClipEditor.Infrastructure.FFmpegFormat;

namespace MisClipEditor.Infrastructure.Preview
{
    public sealed class FFmpegPreviewService(IObjectImageProvider objects, IProxyService proxies) : IPreviewService
    {
        private const double MaxPreviewFps = 30;
        private const long SlowStartMs = 80;

        private static readonly TimeSpan TailMargin = TimeSpan.FromSeconds(1);

        private static readonly TimeSpan WarmUpLead = TimeSpan.FromSeconds(3);

        public Task<PreviewFrame> RenderFrameAsync(
            VideoProject project, TimeSpan time, int width, CancellationToken ct = default)
        {
            var size = PreviewSize.For(project.Settings, width);
            return RenderCompositeAsync(PreviewPlanner.PiecesAt(project, time, objects, proxies), time, size, ct);
        }

        private static async Task<PreviewFrame> RenderCompositeAsync(
            IReadOnlyList<VisualPiece> pieces, TimeSpan time, PreviewSize size, CancellationToken ct)
        {
            if (pieces.Count == 0)
                return PreviewFrame.Black(time, size.Width, size.Height);

            var pixels = new byte[size.FrameBytes];
            using var run = FFmpegRun.Start(Arguments(pieces, time, time + TimeSpan.FromSeconds(1), size, null, 1));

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
            var visible = PreviewPlanner.PiecesAt(project, time, objects, proxies);
            var selected = visible.FirstOrDefault(p => p.ClipId == clipId);
            var others = visible.Where(p => p.ClipId != clipId).ToList();

            var background = RenderCompositeAsync(others, time, size, ct);
            var layer = selected is null
                ? Task.FromResult<PreviewFrame?>(null)
                : RenderLayerAsync(selected, time, size, ct);

            await Task.WhenAll(background, layer);
            return new PreviewLayers(background.Result, layer.Result);
        }

        private static async Task<PreviewFrame?> RenderLayerAsync(
            VisualPiece piece, TimeSpan time, PreviewSize size, CancellationToken ct)
        {
            var offset = time - piece.ClipStart;
            var args = new List<string> { "-hide_banner", "-loglevel", "error", "-nostdin" };

            if (piece.IsStill)
                args.AddRange(["-loop", "1"]);
            else
                args.AddRange(["-ss", Sec(piece.SourceIn + Scaled(offset, piece.Speed))]);

            args.AddRange([
                "-i", piece.Path,
            "-filter_complex", PreviewFilters.Layer(piece, offset, size),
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

                    if (segment.Pieces.Count == 0)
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
                        var waited = Stopwatch.StartNew();

                        while (await run.ReadFrameAsync(buffer, ct))
                        {
                            if (index == 0 && waited.ElapsedMilliseconds > SlowStartMs)
                            {
                                Trace.WriteLine(
                                    $"[Preview] segment {segment.Start.TotalSeconds:0.00}s: first frame after " +
                                    $"{waited.ElapsedMilliseconds} ms (the process was not warmed up in time)");
                            }

                            var time = segment.Start + TimeSpan.FromSeconds(index / fps);
                            yield return new PreviewFrame(time, size.Width, size.Height, buffer);
                            index++;

                            if (warm is null
                                && segment.End - time <= WarmUpLead
                                && i + 1 < segments.Count
                                && segments[i + 1].Pieces.Count > 0)
                            {
                                warm = StartSegment(segments[i + 1], size, fps);
                            }
                        }

                        var expected = FrameCount(segment.End - segment.Start, fps);
                        if (index != expected)
                        {
                            Trace.WriteLine(
                                $"[Preview] segment {segment.Start.TotalSeconds:0.00}-{segment.End.TotalSeconds:0.00}s: " +
                                $"expected {expected} frames, got {index}");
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
            FFmpegRun.Start(Arguments(
                segment.Pieces, segment.Start, segment.End, size, fps, FrameCount(segment.End - segment.Start, fps)));

        private static int FrameCount(TimeSpan length, double fps) =>
            (int)Math.Max(1, Math.Ceiling(length.TotalSeconds * fps - 1e-6));

        private static List<string> Arguments(
            IReadOnlyList<VisualPiece> pieces, TimeSpan start, TimeSpan end, PreviewSize size, double? fps, int frames)
        {
            var graphStart = start;
            var graphEnd = end;

            foreach (var piece in pieces.Where(p => p.Role != PieceRole.Solo))
            {
                if (piece.VisibleStart < graphStart) graphStart = piece.VisibleStart;
                if (piece.VisibleEnd > graphEnd) graphEnd = piece.VisibleEnd;
            }

            var composition = LayerComposer.Compose(pieces, graphStart, graphEnd, size.Width, size.Height, fps, TailMargin);

            var args = new List<string> { "-hide_banner", "-loglevel", "error", "-nostdin" };

            foreach (var input in composition.Inputs)
            {
                if (input.IsStill)
                {
                    if (fps is { } rate)
                        args.AddRange(["-framerate", Num(rate)]);

                    args.AddRange(["-loop", "1"]);
                }
                else
                {
                    args.AddRange(["-ss", Sec(input.SourceStart)]);
                }

                args.AddRange(["-t", Sec(input.SourceLength), "-i", input.Path]);
            }

            var trim = start > graphStart ? $",trim=start={Sec(start - graphStart)},setpts=PTS-STARTPTS" : string.Empty;
            var graph = string.Join(";", composition.Chains) + $";[{composition.Output}]format=yuv420p{trim}[vout]";

            args.AddRange(["-filter_complex", graph, "-map", "[vout]"]);
            args.AddRange(["-frames:v", frames.ToString(CultureInfo.InvariantCulture)]);
            args.AddRange(["-pix_fmt", "bgra", "-f", "rawvideo", "pipe:1"]);
            return args;
        }
    }
}
