using FFMpegCore;
using MisClipEditor.Application.Abstractions;

namespace MisClipEditor.Infrastructure.Media
{
    public sealed class FFMpegCoreThumbnailGenerator : IThumbnailGenerator
    {
        public async Task<byte[]> GenerateAsync(string filePath, TimeSpan at, int width, CancellationToken ct = default)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);

            var tempFile = Path.Combine(Path.GetTempPath(), $"thumb_{Guid.NewGuid():N}.png");
            try
            {
                var ok = await FFMpegArguments
                    .FromFileInput(filePath, true, o => o.WithCustomArgument($"-ss {FFmpegFormat.Sec(at)}"))
                    .OutputToFile(tempFile, true, o => o.WithCustomArgument($"-frames:v 1 -vf scale={width}:-2"))
                    .CancellableThrough(ct)
                    .ProcessAsynchronously(cancellationToken: ct);

                if (!ok.Success || !File.Exists(tempFile))
                    throw new InvalidOperationException("Could not get a thumbnail.");

                return await File.ReadAllBytesAsync(tempFile, ct);
            }
            finally
            {
                try { File.Delete(tempFile); } catch {  }
            }
        }
    }
}
