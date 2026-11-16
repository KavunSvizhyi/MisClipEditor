using Avalonia.Platform.Storage;
using MisClipEditor.Desktop.Services.Contracts;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.Services
{
    public sealed class FilePickerService : IFilePickerService
    {
        public async Task<string?> PickSaveProjectPathAsync(string suggestedName)
        {
            var storage = AppWindow.Main?.StorageProvider;
            if (storage is null) return null;

            var file = await storage.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Save the project",
                SuggestedFileName = suggestedName,
                DefaultExtension = "vep",
                ShowOverwritePrompt = true,
                FileTypeChoices =
                [
                    new FilePickerFileType("MisClip Project") { Patterns = ["*.vep"] }
                ]
            });

            return file?.TryGetLocalPath();
        }
    }
}
