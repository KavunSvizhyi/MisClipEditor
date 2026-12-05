using MisClipEditor.Domain.Projects;

namespace MisClipEditor.Application.Abstractions
{
    public interface IProjectRepository
    {
        Task SaveAsync(VideoProject project, string filePath, CancellationToken ct = default);
        Task<VideoProject> LoadAsync(string filePath, CancellationToken ct = default);
    }
}
