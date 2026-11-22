using Avalonia.Media;
using Avalonia.Media.Imaging;
using MisClipEditor.Application.Abstractions;
using MisClipEditor.Desktop.Services.Contracts;
using MisClipEditor.Domain.Media;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;

namespace MisClipEditor.Desktop.Services
{
    public sealed class ThumbnailCache(IThumbnailGenerator generator) : IThumbnailCache
    {
        private const int ThumbnailWidth = 320;
        private const int MaxParallelFFmpegProcesses = 2;

        private readonly ConcurrentDictionary<string, Task<IImage?>> _cache = new(StringComparer.OrdinalIgnoreCase);
        private readonly SemaphoreSlim _gate = new(MaxParallelFFmpegProcesses);

        public async Task<IImage?> GetAsync(MediaAsset asset)
        {
            if (asset.Kind == MediaKind.Audio) return null;

            var task = _cache.GetOrAdd(asset.FilePath, _ => CreateAsync(asset));
            var image = await task;

            if (image is null)
                _cache.TryRemove(new KeyValuePair<string, Task<IImage?>>(asset.FilePath, task));

            return image;
        }

        private async Task<IImage?> CreateAsync(MediaAsset asset)
        {
            await _gate.WaitAsync();
            try
            {
                var at = asset.Kind == MediaKind.Image
                    ? TimeSpan.Zero
                    : TimeSpan.FromSeconds(Math.Min(1, asset.Duration.TotalSeconds / 2));
                var png = await generator.GenerateAsync(asset.FilePath, at, ThumbnailWidth);

                using var stream = new MemoryStream(png);
                return new Bitmap(stream);
            }
            catch (Exception e)
            {
                Trace.WriteLine($"Could not create thumbnail for {asset.FilePath}: {e.Message}");
                return null;
            }
            finally
            {
                _gate.Release();
            }
        }
    }
}
