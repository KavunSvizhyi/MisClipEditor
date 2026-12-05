using MisClipEditor.Desktop.Services.Contracts;
using MisClipEditor.Desktop.Services.Enums;
using MisClipEditor.Desktop.Views.Dialogs;

namespace MisClipEditor.Desktop.Services
{
    public sealed class DialogService : IDialogService
    {
        public async Task<UnsavedChangesChoice> AskUnsavedChangesAsync(string projectName)
        {
            var index = await ShowAsync(
                "Unsaved changes",
                $"Project «{projectName}» has unsaved changes. Save them?",
                [new("Save", IsPrimary: true), new("Do not save"), new("Cancel")]);

            return index switch
            {
                0 => UnsavedChangesChoice.Save,
                1 => UnsavedChangesChoice.Discard,
                _ => UnsavedChangesChoice.Cancel
            };
        }

        public Task ShowErrorAsync(string title, string message)
        {
            return ShowAsync(title, message, [new("OK", IsPrimary: true)]);
        }

        public Task ShowMessageAsync(string title, string message)
        {
            return ShowAsync(title, message, [new("OK", IsPrimary: true)]);
        }

        public async Task<bool> ConfirmAsync(string title, string message, string confirmText)
        {
            return await ShowAsync(title, message, [new(confirmText, IsPrimary: true), new("Cancel")]) == 0;
        }

        private static async Task<int?> ShowAsync(string title, string message, IReadOnlyList<DialogButton> buttons)
        {
            if (AppWindow.Main is not { } owner) return null;

            var dialog = new MessageDialog(title, message, buttons);
            return await dialog.ShowDialog<int?>(owner);
        }
    }
}
