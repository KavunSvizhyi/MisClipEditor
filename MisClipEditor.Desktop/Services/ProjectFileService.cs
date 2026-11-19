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
        INavigationService navigation) : IProjectFileService
    {
        private const string Extension = ".vep";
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
                    "Не вдалося відкрити проєкт",
                    $"Файл не знайдено:{Environment.NewLine}{path}");
                return false;
            }
            catch (Exception e)
            {
                await dialogs.ShowErrorAsync("Не вдалося відкрити проєкт", e.Message);
                return false;
            }

            var project = session.Require();
            recents.Add(path, project.Name);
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

        private async Task<bool> TrySaveAsync(string path)
        {
            if (!Path.HasExtension(path))
                path += Extension;

            try
            {
                await projects.SaveAsync(path);
                recents.Add(path, session.Require().Name);
                return true;
            }
            catch (Exception e)
            {
                await dialogs.ShowErrorAsync("Не вдалося зберегти проєкт", e.Message);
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
                list += $"{nl}…і ще {missing.Count - MaxListedMissingFiles}";

            await dialogs.ShowMessageAsync(
                "Не знайдено медіафайли",
                $"Проєкт відкрито, але ці файли відсутні на диску (їх могли перенести чи видалити):{nl}{nl}" +
                $"{list}{nl}{nl}" +
                "Для відсутніх файлів не буде мініатюр, а експорт проєкту завершиться помилкою, " +
                "доки файли не повернуться на місце.");
        }

        private string SuggestedName()
        {
            var invalid = Path.GetInvalidFileNameChars();
            var name = new string(session.Require().Name.Select(c => invalid.Contains(c) ? '_' : c).ToArray()).Trim();
            return name.Length == 0 ? "Проєкт" : name;
        }
    }
}
