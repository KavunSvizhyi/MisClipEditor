using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.Services.Contracts
{
    public interface IFilePickerService
    {
        Task<string?> PickSaveProjectPathAsync(string suggestedName);
        Task<IReadOnlyList<string>> PickMediaFilesAsync();
    }
}
