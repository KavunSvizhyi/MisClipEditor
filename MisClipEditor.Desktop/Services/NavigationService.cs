using Microsoft.Extensions.DependencyInjection;
using MisClipEditor.Desktop.ViewModels;
using MisClipEditor.Desktop.ViewModels.Start;
using MisClipEditor.Desktop.ViewModels.Workspace;

namespace MisClipEditor.Desktop.Services
{
    public sealed class NavigationService(IServiceProvider services) : INavigationService
    {
        private ViewModelBase? _current;

        public ViewModelBase CurrentPage => _current ??= services.GetRequiredService<StartViewModel>();

        public event Action? Navigated;

        public void GoToStart() => Navigate<StartViewModel>();

        public void GoToWorkspace() => Navigate<WorkspaceViewModel>();

        private void Navigate<TPage>() where TPage : ViewModelBase
        {
            var page = services.GetRequiredService<TPage>();
            if (ReferenceEquals(page, CurrentPage)) return;

            _current = page;
            Navigated?.Invoke();
        }
    }
}
