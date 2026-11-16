using CommunityToolkit.Mvvm.Input;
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

        public HeaderViewModel(
            INavigationService navigation, IUnsavedChangesGuard guard, ProjectService projects)
        {
            _navigation = navigation;
            _guard = guard;
            _projects = projects;

            _navigation.Navigated += () => GoToStartCommand.NotifyCanExecuteChanged();
        }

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
