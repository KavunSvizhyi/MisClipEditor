using System.Globalization;
using System.Runtime.CompilerServices;
using MisClipEditor.Application.Abstractions;
using static MisClipEditor.Infrastructure.FFmpegFormat;

namespace MisClipEditor.Infrastructure.Preview
{
    public sealed class FFmpegVideoFrameStreamer : IVideoFrameStreamer
    {
        public async IAsyncEnumerable<PreviewFrame> StreamAsync(
            string path, 
            TimeSpan from, 
            int width, 
            int height, 
            double fps, 
            int? maxFrames,
            [EnumeratorCancellation] CancellationToken ct = default)
        {
            var args = new List<string>
            {
                "-hide_banner", "-loglevel", "error", "-nostdin",
                "-ss", Sec(from),
                "-i", path,
                "-an", "-sn",
                "-vf", $"fps={Num(fps)},scale={width}:{height}:flags=lanczos"
            };

            if (maxFrames is { } limit)
                args.AddRange(["-frames:v", limit.ToString(CultureInfo.InvariantCulture)]);

            args.AddRange(["-pix_fmt", "bgra", "-f", "rawvideo", "pipe:1"]);

            using var run = FFmpegRun.Start(args);

            var buffer = new byte[width * height * 4];
            var index = 0;

            while (await run.ReadFrameAsync(buffer, ct))
            {
                yield return new PreviewFrame(from + TimeSpan.FromSeconds(index / fps), width, height, buffer);
                index++;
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
