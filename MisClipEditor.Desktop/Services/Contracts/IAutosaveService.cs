using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.Services.Contracts
{
    public sealed record AutosaveInfo(Guid ProjectId, string ProjectName, string? OriginalPath, DateTimeOffset SavedAt)
    {
        public bool IsOlderThanSavedFile()
        {
            try
            {
                return OriginalPath is { } path
                       && File.Exists(path)
                       && File.GetLastWriteTimeUtc(path) > SavedAt.UtcDateTime;
            }
            catch
            {
                return false;
            }
        }
    }

    public interface IAutosaveService
    {
        AutosaveInfo? Info { get; }

        string ProjectFilePath { get; }

        event Action? Changed;

        void Start();

        void Flush();

        void Clear();
    }
}
