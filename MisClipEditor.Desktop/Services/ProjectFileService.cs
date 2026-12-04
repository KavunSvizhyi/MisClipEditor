using MisClipEditor.Application.Projects;
using MisClipEditor.Application.Services;
using MisClipEditor.Desktop.Services.Contracts;
using MisClipEditor.Domain.Projects;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.Services
{
    public sealed class ProjectFileService(
        ProjectService projects,
        ProjectSession session,
        IFilePickerService files,
        IDialogService dialogs,
        IRecentProjectsService recents,
        INavigationService navigation,
        IAutosaveService autosave,
        IProjectThumbnailService thumbnails) : IProjectFileService
    {
        private const string Extension = ".mce";
        private const int MaxListedMissingFiles = 8;

        public void Create(string name, ProjectSettings settings)
        {
            projects.Create(name.Trim(), settings);
            navigation.GoToWorkspace();
        }

        public async Task<bool> OpenAsync(string? path = null)
        {
            path ??= await files.PickOpenProjectPathAsync();
            if (path is null) return false;

            try
            {
                await projects.LoadAsync(path);
            }
            catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
            {
                recents.Remove(path);  
                await dialogs.ShowErrorAsync(
                    "Could not open project",
                    $"File not found:{Environment.NewLine}{path}");
                return false;
            }
            catch (Exception e)
            {
                await dialogs.ShowErrorAsync("Could not open project", e.Message);
                return false;
            }

            var project = session.Require();
            recents.Add(path, project.Name);

            if (!File.Exists(thumbnails.PathFor(path)))
                _ = thumbnails.CaptureAsync(project, path);

            navigation.GoToWorkspace();

            await ReportMissingMediaAsync(project);
            return true;
        }

        public async Task<bool> SaveAsync()
        {
            if (session.Current is null) return false;

            var path = session.FilePath ?? await files.PickSaveProjectPathAsync(SuggestedName());
            return path is not null && await TrySaveAsync(path);
        }

        public async Task<bool> SaveAsAsync()
        {
            if (session.Current is null) return false;

            var path = await files.PickSaveProjectPathAsync(SuggestedName());
            return path is not null && await TrySaveAsync(path);
        }

        public async Task<bool> RestoreAutosaveAsync()
        {
            if (autosave.Info is not { } info) return false;

            var originalPath = info.IsOlderThanSavedFile() ? null : info.OriginalPath;

            try
            {
                await projects.RecoverAsync(autosave.ProjectFilePath, originalPath);
            }
            catch (Exception e)
            {
                await dialogs.ShowErrorAsync("Could not restore the autosave", e.Message);
                return false;
            }

            navigation.GoToWorkspace();
            await ReportMissingMediaAsync(session.Require());
            return true;
        }

        private async Task<bool> TrySaveAsync(string path)
        {
            if (!Path.HasExtension(path))
                path += Extension;

            try
            {
                await projects.SaveAsync(path);
                recents.Add(path, session.Require().Name);
                _ = thumbnails.CaptureAsync(session.Require(), path);
                return true;
            }
            catch (Exception e)
            {
                await dialogs.ShowErrorAsync("Could not save project", e.Message);
                return false;
            }
        }

        private async Task ReportMissingMediaAsync(VideoProject project)
        {
            var missing = await Task.Run(() => project.Assets
                .Select(a => a.FilePath)
                .Where(p => !File.Exists(p))
                .ToList());

            if (missing.Count == 0) return;

            var nl = Environment.NewLine;
            var list = string.Join(nl, missing.Take(MaxListedMissingFiles));
            if (missing.Count > MaxListedMissingFiles)
                list += $"{nl}…and {missing.Count - MaxListedMissingFiles} more";

            await dialogs.ShowMessageAsync(
                "Media Files Not Found",
                $"The project opened, but these files are missing from disk (they may have been moved or deleted):{nl}{nl}" +
                $"{list}{nl}{nl}" +
                "You can relink them in the Media tab: select “Choose Folder…” or right-click a tile and select “Find File…”. " +
                "Export is unavailable until the files are relinked.");
        }

        private string SuggestedName()
        {
            var invalid = Path.GetInvalidFileNameChars();
            var name = new string(session.Require().Name.Select(c => invalid.Contains(c) ? '_' : c).ToArray()).Trim();
            return name.Length == 0 ? "Project" : name;
        }
    }
}