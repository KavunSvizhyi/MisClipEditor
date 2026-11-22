using FFMpegCore;
using FFMpegCore.Arguments;
using MisClipEditor.Application.Abstractions;
using MisClipEditor.Application.Rendering;
using System.Text;

namespace MisClipEditor.Infrastructure.Rendering
{
    public sealed class FFMpegCoreVideoRenderer(FFmpegFilterGraphBuilder builder) : IVideoRenderer
    {
        public async Task RenderAsync(
            RenderRequest request,
            IProgress<RenderProgress>? progress = null,
            CancellationToken ct = default)
        {
            var plan = builder.Build(request);
            var outputPath = Path.GetFullPath(request.OutputPath);
            Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);

            var first = plan.Inputs[0];
            var arguments = FFMpegArguments.FromFileInput(first.Path, true, o =>
                o.WithCustomArgument(first.Loop
                    ? $"-loop 1 -t {FFmpegFormat.Sec(first.Duration)}"
                    : $"-ss {FFmpegFormat.Sec(first.Start)} -t {FFmpegFormat.Sec(first.Duration)}"));
            foreach (var input in plan.Inputs.Skip(1))
                arguments = arguments.AddFileInput(input.Path, true, o =>
                    o.WithCustomArgument(input.Loop
                    ? $"-loop 1 -t {FFmpegFormat.Sec(input.Duration)}"
                    : $"-ss {FFmpegFormat.Sec(input.Start)} -t {FFmpegFormat.Sec(input.Duration)}"));

            var processor = arguments
                .OutputToFile(outputPath, true, o =>
                {
                    o.WithCustomArgument($"-filter_complex \"{plan.FilterComplex}\" -map [vout] -map [aout]");

                    o.WithCustomArgument(
                        "-map_metadata -1 -map_chapters -1 " +
                        $"-metadata title={Quote(request.Project.Name)} " +
                        $"-metadata artist={Quote(ExportMetadata.Author)}");

                    switch (request.Settings.Format)
                    {
                        case OutputFormat.Mp4:
                            o.WithVideoCodec("libx264").WithConstantRateFactor(request.Settings.Crf)
                             .WithAudioCodec("aac")
                             .WithCustomArgument("-pix_fmt yuv420p -b:a 192k -movflags +faststart -f mp4");
                            break;

                        case OutputFormat.Mkv:
                            o.WithVideoCodec("libx264").WithConstantRateFactor(request.Settings.Crf)
                             .WithAudioCodec("aac")
                             .WithCustomArgument("-pix_fmt yuv420p -b:a 192k -f matroska");
                            break;

                        case OutputFormat.WebM:
                            o.WithVideoCodec("libvpx-vp9").WithConstantRateFactor(request.Settings.Crf)
                             .WithAudioCodec("libopus")
                             .WithCustomArgument("-b:v 0 -pix_fmt yuv420p -b:a 128k -f webm");
                            break;

                        default:
                            throw new NotSupportedException($"Format {request.Settings.Format} is not supported.");
                    }
                })
                .CancellableThrough(ct);

            if (progress is not null)
            {
                processor = processor.NotifyOnProgress((TimeSpan processed) =>
                {
                    var percent = Math.Clamp(
                        processed.TotalSeconds / plan.TotalDuration.TotalSeconds * 100, 0, 100);
                    progress.Report(new RenderProgress(percent, processed));
                });
            }

            bool ok;
            try
            {
                ok = (await processor.ProcessAsynchronously()).Success;
            }
            catch when (ct.IsCancellationRequested)
            {
                TryDelete(outputPath);
                throw new OperationCanceledException(ct);
            }
            catch
            {
                TryDelete(outputPath);
                throw;
            }

            if (!ok)
            {
                TryDelete(outputPath);
                ct.ThrowIfCancellationRequested();
                throw new InvalidOperationException("FFmpeg finished with the error during the rendering.");
            }

            progress?.Report(new RenderProgress(100, plan.TotalDuration));
        }

        private static string Quote(string value)
        {
            var result = new StringBuilder("\"");
            var backslashes = 0;

            foreach (var c in value.Select(ch => char.IsControl(ch) ? ' ' : ch))
            {
                if (c == '\\')
                {
                    backslashes++;
                }
                else if (c == '"')
                {
                    result.Append('\\', backslashes * 2 + 1).Append('"');   
                    backslashes = 0;
                }
                else
                {
                    result.Append('\\', backslashes).Append(c);
                    backslashes = 0;
                }
            }

            return result.Append('\\', backslashes * 2).Append('"').ToString();
        }

        private static void TryDelete(string path)
        {
            try { File.Delete(path); } catch {  }
        }
    }
}
