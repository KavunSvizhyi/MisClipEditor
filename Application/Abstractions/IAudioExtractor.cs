using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Application.Abstractions
{
    public interface IAudioExtractor
    {
        Task<string> ExtractAsync(string videoPath, CancellationToken ct = default);
    }
}
