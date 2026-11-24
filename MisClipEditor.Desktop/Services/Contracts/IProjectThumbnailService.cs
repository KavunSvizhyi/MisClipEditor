using Avalonia.Media;
using MisClipEditor.Domain.Projects;
using System;
using System.Collections.Generic;
using System.Text;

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
