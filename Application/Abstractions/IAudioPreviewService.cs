using MisClipEditor.Domain.Projects;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Application.Abstractions
{
    public interface IAudioPreviewService
    {
        Task PlayAsync(
            VideoProject project, TimeSpan from, Action? started = null, CancellationToken ct = default);
    }
}
