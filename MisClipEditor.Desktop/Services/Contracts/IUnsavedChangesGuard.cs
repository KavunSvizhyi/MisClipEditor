namespace MisClipEditor.Desktop.Services
{
    public interface IUnsavedChangesGuard
    {
        Task<bool> ConfirmAsync();
    }
}
