using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Application.Abstractions
{
    public interface IVideoFrameStreamer
    {
        IAsyncEnumerable<PreviewFrame> StreamAsync(
            string path, TimeSpan from, int width, int height, double fps, int? maxFrames,
            CancellationToken ct = default);
    }
}
