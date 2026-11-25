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
        IDialogService dialogs,
        IProjectFileService files,
        IAutosaveService autosave) : IUnsavedChangesGuard
    {
        public async Task<bool> ConfirmAsync()
        {
            if (session.Current is not { } project || !session.IsDirty)
                return true;

            return await dialogs.AskUnsavedChangesAsync(project.Name) switch
            {
                UnsavedChangesChoice.Discard => Discard(),
                UnsavedChangesChoice.Save => await files.SaveAsync(),   
                _ => false
            };
        }

        private bool Discard()
        {
            autosave.Clear();
            return true;
        }
    }
}
