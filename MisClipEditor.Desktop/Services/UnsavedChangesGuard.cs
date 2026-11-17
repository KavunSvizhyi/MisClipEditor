using MisClipEditor.Application.Projects;
using MisClipEditor.Application.Services;
using MisClipEditor.Desktop.Services.Contracts;
using MisClipEditor.Desktop.Services.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.Services
{
    public sealed class UnsavedChangesGuard(
        ProjectSession session,
        ProjectService projects,
        IDialogService dialogs,
        IFilePickerService files) : IUnsavedChangesGuard
    {
        public async Task<bool> ConfirmAsync()
        {
            if (session.Current is not { } project || !session.IsDirty)
                return true;

            return await dialogs.AskUnsavedChangesAsync(project.Name) switch
            {
                UnsavedChangesChoice.Discard => true,
                UnsavedChangesChoice.Save => await TrySaveAsync(project.Name),
                _ => false
            };
        }

        private async Task<bool> TrySaveAsync(string projectName)
        {
            var path = session.FilePath ?? await files.PickSaveProjectPathAsync(projectName);
            if (path is null) return false;  

            try
            {
                await projects.SaveAsync(path);
                return true;
            }
            catch (Exception e)
            {
                await dialogs.ShowErrorAsync("Could not save the project.", e.Message);
                return false;
            }
        }
    }
}
