using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.Services.Contracts
{
    public interface IFilePickerService
    {
        Task<string?> PickSaveProjectPathAsync(string suggestedName);
        Task<IReadOnlyList<string>> PickMediaFilesAsync();
        Task<string?> PickExportPathAsync(string suggestedFileName, string extension, string formatTitle, string? initialDirectory);
        Task<string?> PickOpenProjectPathAsync();
        Task<string?> PickFolderAsync(string title, string? initialDirectory);
        Task<string?> PickMediaFileAsync(string title, string? initialDirectory);
    }
}
