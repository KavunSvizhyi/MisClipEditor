using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Application.Abstractions
{
    public interface IThumbnailGenerator
    {
        Task<byte[]> GenerateAsync(string filePath, TimeSpan at, int width, CancellationToken ct = default);
    }
}
