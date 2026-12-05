using Avalonia.Media;
using MisClipEditor.Domain.Projects;

namespace MisClipEditor.Desktop.Services.Contracts
{
    public interface IProjectThumbnailService
    {
        string PathFor(string projectPath);

        event Action<string>? Captured;

        Task CaptureAsync(VideoProject project, string projectPath);

        Task<IImage?> LoadAsync(string? projectPath);
    }
}
