using MisClipEditor.Desktop.ViewModels;

namespace MisClipEditor.Desktop.Services
{
    public interface INavigationService
    {
        ViewModelBase CurrentPage { get; }
        event Action? Navigated;

        void GoToStart();
        void GoToWorkspace();
    }
}
