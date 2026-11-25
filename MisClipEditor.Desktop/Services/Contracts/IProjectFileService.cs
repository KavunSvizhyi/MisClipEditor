using MisClipEditor.Domain.Projects;
using System;
using System.Collections.Generic;
using System.Text;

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
