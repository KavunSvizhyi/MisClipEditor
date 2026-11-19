using MisClipEditor.Domain.Projects;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Application.Abstractions
{
    public interface IPreviewService
    {
        Task<PreviewFrame> RenderFrameAsync(
            VideoProject project, TimeSpan time, int width, CancellationToken ct = default);
        IAsyncEnumerable<PreviewFrame> PlayAsync(
            VideoProject project, TimeSpan from, int width, CancellationToken ct = default);
    }
}
