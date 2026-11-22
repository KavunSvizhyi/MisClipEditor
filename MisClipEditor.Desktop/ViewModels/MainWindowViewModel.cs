using CommunityToolkit.Mvvm.ComponentModel;
using MisClipEditor.Application.Projects;
using MisClipEditor.Desktop.Services;
using MisClipEditor.Desktop.ViewModels.Shell;

namespace MisClipEditor.Desktop.ViewModels;

public sealed class MainWindowViewModel : ViewModelBase
{
    private readonly ProjectSession _session;
    private readonly INavigationService _navigation;
    private readonly IUnsavedChangesGuard _guard;

    public MainWindowViewModel(
        HeaderViewModel header,
        INavigationService navigation,
        ProjectSession session,
        IUnsavedChangesGuard guard)
    {
        Header = header;
        _navigation = navigation;
        _session = session;
        _guard = guard;

        _navigation.Navigated += () => OnPropertyChanged(nameof(CurrentPage));
        _session.Changed += () => OnPropertyChanged(nameof(Title));
    }

    public HeaderViewModel Header { get; }

    public ViewModelBase CurrentPage => _navigation.CurrentPage;

    public string Title =>
        _session.Current is { } project
            ? $"{project.Name}{(_session.IsDirty ? " *" : "")} — {AppInfo.Name}"
            : AppInfo.Name;

    public Task<bool> ConfirmCloseAsync() => _guard.ConfirmAsync();
}
