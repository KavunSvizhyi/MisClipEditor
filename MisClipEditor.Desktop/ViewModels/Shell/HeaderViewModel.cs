using CommunityToolkit.Mvvm.Input;
using MisClipEditor.Application.Projects;
using MisClipEditor.Application.Services;
using MisClipEditor.Desktop.Services;
using MisClipEditor.Desktop.ViewModels.Start;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.ViewModels.Shell
{
    public sealed partial class HeaderViewModel : ViewModelBase
    {
        private readonly INavigationService _navigation;
        private readonly IUnsavedChangesGuard _guard;
        private readonly ProjectService _projects;
        private readonly ProjectSession _session;

        public HeaderViewModel(
            INavigationService navigation,
            IUnsavedChangesGuard guard,
            ProjectService projects,
            ProjectSession session)
        {
            _navigation = navigation;
            _guard = guard;
            _projects = projects;
            _session = session;

            _navigation.Navigated += () => GoToStartCommand.NotifyCanExecuteChanged();

            _session.Changed += () =>
            {
                OnPropertyChanged(nameof(ProjectName));
                OnPropertyChanged(nameof(HasProject));
                OnPropertyChanged(nameof(IsDirty));
            };
        }

        public string ProjectName => _session.Current?.Name ?? string.Empty;
        public bool HasProject => _session.Current is not null;
        public bool IsDirty => _session.IsDirty;

        private bool CanGoToStart() => _navigation.CurrentPage is not StartViewModel;

        [RelayCommand(CanExecute = nameof(CanGoToStart))]
        private async Task GoToStartAsync()
        {
            if (!await _guard.ConfirmAsync()) return;

            _projects.Close();
            _navigation.GoToStart();
        }

        [RelayCommand]
        private void OpenSettings()
        {
            // Заглушка: вікно налаштувань буде окремим кроком
        }
    }
}
