using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Application.Abstractions
{
    public interface IMediaAnalyzer
    {
        Task<MediaInfo> AnalyzeAsync(string filePath, CancellationToken ct = default);
    }
}
