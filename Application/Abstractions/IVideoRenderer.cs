using MisClipEditor.Application.Rendering;

namespace MisClipEditor.Application.Abstractions
{
    public interface IVideoRenderer
    {
        Task RenderAsync(RenderRequest request, IProgress<RenderProgress>? progress = null, CancellationToken ct = default);
    }
}
