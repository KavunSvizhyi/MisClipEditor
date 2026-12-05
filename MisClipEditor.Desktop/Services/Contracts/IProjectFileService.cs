using MisClipEditor.Domain.Projects;

namespace MisClipEditor.Desktop.Services.Contracts
{
    public interface IProjectFileService
    {
        void Create(string name, ProjectSettings settings);
        Task<bool> OpenAsync(string? path = null);
        Task<bool> SaveAsync();
        Task<bool> SaveAsAsync();
        Task<bool> RestoreAutosaveAsync();
    }
}
