using MisClipEditor.Desktop.Services.Enums;

namespace MisClipEditor.Desktop.Services.Contracts
{
    public interface IDialogService
    {
        Task<UnsavedChangesChoice> AskUnsavedChangesAsync(string projectName);
        Task ShowErrorAsync(string title, string message);
        Task ShowMessageAsync(string title, string message);
        Task<bool> ConfirmAsync(string title, string message, string confirmText);
    }
}
