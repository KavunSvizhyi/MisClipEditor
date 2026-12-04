using Avalonia.Platform.Storage;
using MisClipEditor.Desktop.Services.Contracts;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.Services
{
    public sealed class FilePickerService : IFilePickerService
    {
        private static readonly FilePickerFileType MediaFileType = new FilePickerFileType("Video, Audio and Images")
        {
            Patterns =
            [
                "*.mp4", "*.mov", "*.mkv", "*.avi", "*.webm", "*.m4v", "*.wmv",
                "*.mp3", "*.wav", "*.aac", "*.flac", "*.ogg", "*.m4a",
                "*.png", "*.jpg", "*.jpeg", "*.bmp", "*.webp", "*.tif", "*.tiff"
            ]
        };

        public async Task<string?> PickSaveProjectPathAsync(string suggestedName)
        {
            var storage = AppWindow.Main?.StorageProvider;
            if (storage is null) return null;

            var file = await storage.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Save the project",
                SuggestedFileName = suggestedName,
                DefaultExtension = "mce",
                ShowOverwritePrompt = true,
                FileTypeChoices =
                [
                    new FilePickerFileType("MisClip Project") { Patterns = ["*.mce"] }
                ]
            });

            return file?.TryGetLocalPath();
        }

        public async Task<IReadOnlyList<string>> PickMediaFilesAsync()
        {
            var storage = AppWindow.Main?.StorageProvider;
            if (storage is null) return [];

            var files = await storage.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Import Media",
                AllowMultiple = true,
                FileTypeFilter =
                [
                    MediaFileType,
                    FilePickerFileTypes.All
                ]
            });

            return files
                .Select(f => f.TryGetLocalPath())
                .OfType<string>()
                .ToList();
        }

        public async Task<string?> PickExportPathAsync(string suggestedFileName, string extension, string formatTitle, string? initialDirectory)
        {
            var storage = AppWindow.Main?.StorageProvider;
            if (storage is null) return null;

            var start = initialDirectory is null
                ? null
                : await storage.TryGetFolderFromPathAsync(initialDirectory);

            var file = await storage.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Save video as",
                SuggestedFileName = suggestedFileName,
                SuggestedStartLocation = start,
                DefaultExtension = extension,
                ShowOverwritePrompt = true,
                FileTypeChoices =
                [
                    new FilePickerFileType(formatTitle) { Patterns = [$"*.{extension}"] }
                ]
            });

            return file?.TryGetLocalPath();
        }

        public async Task<string?> PickOpenProjectPathAsync()
        {
            var storage = AppWindow.Main?.StorageProvider;
            if (storage is null) return null;

            var files = await storage.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Open project",
                AllowMultiple = false,
                FileTypeFilter =
                [
                    new FilePickerFileType("VideoEditor project") { Patterns = ["*.mce"] }
                ]
            });

            return files.Count > 0 ? files[0].TryGetLocalPath() : null;
        }

        public async Task<string?> PickFolderAsync(string title, string? initialDirectory)
        {
            var storage = AppWindow.Main?.StorageProvider;
            if (storage is null) return null;

            var start = string.IsNullOrWhiteSpace(initialDirectory) || !Directory.Exists(initialDirectory)
                ? null
                : await storage.TryGetFolderFromPathAsync(initialDirectory);

            var folders = await storage.OpenFolderPickerAsync(new FolderPickerOpenOptions
            {
                Title = title,
                AllowMultiple = false,
                SuggestedStartLocation = start
            });

            return folders.Count > 0 ? folders[0].TryGetLocalPath() : null;
        }

        public async Task<string?> PickMediaFileAsync(string title, string? initialDirectory)
        {
            var storage = AppWindow.Main?.StorageProvider;
            if (storage is null) return null;

            var start = string.IsNullOrWhiteSpace(initialDirectory) || !Directory.Exists(initialDirectory)
                ? null
                : await storage.TryGetFolderFromPathAsync(initialDirectory);

            var files = await storage.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = title,
                AllowMultiple = false,
                SuggestedStartLocation = start,
                FileTypeFilter = [MediaFileType, FilePickerFileTypes.All]
            });

            return files.Count > 0 ? files[0].TryGetLocalPath() : null;
        }
    }
}
