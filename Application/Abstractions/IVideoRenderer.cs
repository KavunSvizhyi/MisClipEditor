using MisClipEditor.Application.Rendering;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Application.Abstractions
{
    public interface IVideoRenderer
    {
        Task RenderAsync(RenderRequest request, IProgress<RenderProgress>? progress = null, CancellationToken ct = default);
    }
}
