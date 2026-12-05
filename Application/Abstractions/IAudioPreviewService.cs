using MisClipEditor.Domain.Projects;

namespace MisClipEditor.Application.Abstractions
{
    public interface IAudioPreviewService
    {
        Task PlayAsync(
            VideoProject project, TimeSpan from, Action? started = null, CancellationToken ct = default);
    }
}
