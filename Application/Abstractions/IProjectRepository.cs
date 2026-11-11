using MisClipEditor.Domain.Projects;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Application.Abstractions
{
    public interface IProjectRepository
    {
        Task SaveAsync(VideoProject project, string filePath, CancellationToken ct = default);
        Task<VideoProject> LoadAsync(string filePath, CancellationToken ct = default);
    }
}
