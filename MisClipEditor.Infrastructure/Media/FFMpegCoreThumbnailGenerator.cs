using FFMpegCore;
using MisClipEditor.Application.Abstractions;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Infrastructure.Media
{
    public sealed class FFMpegCoreThumbnailGenerator : IThumbnailGenerator
    {
        public async Task<byte[]> GenerateAsync(
            string filePath, TimeSpan at, int width, CancellationToken ct = default)
        {
            if (width <= 0)
                throw new ArgumentOutOfRangeException(nameof(width));

            var tempFile = Path.Combine(Path.GetTempPath(), $"thumb_{Guid.NewGuid():N}.png");
            try
            {
                // -ss перед -i: швидке позиціонування; scale=W:-2 зберігає пропорції
                var ok = await FFMpegArguments
                    .FromFileInput(filePath, true, o => o.WithCustomArgument($"-ss {FFmpegFormat.Sec(at)}"))
                    .OutputToFile(tempFile, true, o => o.WithCustomArgument($"-frames:v 1 -vf scale={width}:-2"))
                    .CancellableThrough(ct)
                    .ProcessAsynchronously();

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
