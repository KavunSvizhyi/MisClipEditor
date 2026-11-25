using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MisClipEditor.Application.Projects;
using MisClipEditor.Application.Services;
using MisClipEditor.Desktop.Services;
using MisClipEditor.Desktop.Services.Contracts;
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
        private readonly IExportDialogService _export;
        private readonly IProjectFileService _files;
        private readonly ProjectHistory _history;
        private readonly IHelpWindowService _help;
        private readonly ISettingsWindowService _settingsWindow;

        public HeaderViewModel(
            INavigationService navigation,
            IUnsavedChangesGuard guard,
            ProjectService projects,
            ProjectSession session,
            IExportDialogService export,
            IProjectFileService files,
            ProjectHistory history,
            IHelpWindowService help,
            ISettingsWindowService settingsWindow)
        {
            _navigation = navigation;
            _guard = guard;
            _projects = projects;
            _session = session;
            _export = export;
            _files = files;
            _history = history;
            _help = help;
            _settingsWindow = settingsWindow;

            _history.Changed += () =>
            {
                UndoCommand.NotifyCanExecuteChanged();
                RedoCommand.NotifyCanExecuteChanged();
                OnPropertyChanged(nameof(UndoLabel));
                OnPropertyChanged(nameof(RedoLabel));
            };

            _navigation.Navigated += () => GoToStartCommand.NotifyCanExecuteChanged();

            _session.Changed += () =>
            {
                if (_session.Current is null) IsRenaming = false;

                OnPropertyChanged(nameof(ProjectName));
                OnPropertyChanged(nameof(HasProject));
                OnPropertyChanged(nameof(IsDirty));
                OnPropertyChanged(nameof(ExportHint));
                ExportCommand.NotifyCanExecuteChanged();
                SaveCommand.NotifyCanExecuteChanged();
                SaveAsCommand.NotifyCanExecuteChanged();
                BeginRenameCommand.NotifyCanExecuteChanged();
            };
        }

        public string UndoLabel => Label("Undo", _history.UndoDescription);
        public string RedoLabel => Label("Redo", _history.RedoDescription);
        public string ProjectName => _session.Current?.Name ?? string.Empty;
        public bool HasProject => _session.Current is not null;
        public bool IsDirty => _session.IsDirty;

        [ObservableProperty]
        private bool _isRenaming;

        [ObservableProperty]
        private string _renameText = string.Empty;

        private bool CanRename() => _session.Current is not null;

        [RelayCommand(CanExecute = nameof(CanRename))]
        private void BeginRename()
        {
            RenameText = ProjectName;
            IsRenaming = true;
        }

        [RelayCommand]
        private void CommitRename()
        {
            if (!IsRenaming) return;
            IsRenaming = false;

            var name = RenameText.Trim();
            if (name.Length == 0 || name == ProjectName) return;

            _projects.Rename(name);
        }

        [RelayCommand]
        private void CancelRename() => IsRenaming = false;

        public string ExportHint =>
            CanExport() ? "Export video (Ctrl+Shift+E)" : "Add clips to the timeline to export";

        private static string Label(string action, string? description) =>
            string.IsNullOrEmpty(description) ? action : $"{action}: {description}";

        private bool CanGoToStart() => _navigation.CurrentPage is not StartViewModel;

        [RelayCommand(CanExecute = nameof(CanGoToStart))]
        private async Task GoToStartAsync()
        {
            if (!await _guard.ConfirmAsync()) return;

            _projects.Close();
            _navigation.GoToStart();
        }

        private bool CanUndo() => _history.CanUndo;

        [RelayCommand(CanExecute = nameof(CanUndo))]
        private void Undo() => _history.Undo();

        private bool CanRedo() => _history.CanRedo;

        [RelayCommand(CanExecute = nameof(CanRedo))]
        private void Redo() => _history.Redo();

        private bool CanSave() => _session.Current is not null;

        [RelayCommand(CanExecute = nameof(CanSave))]
        private Task SaveAsync() => _files.SaveAsync();

        [RelayCommand(CanExecute = nameof(CanSave))]
        private Task SaveAsAsync() => _files.SaveAsAsync();

        private bool CanExport() =>
            _session.Current is { } project && project.Timeline.Duration > TimeSpan.Zero;

        [RelayCommand(CanExecute = nameof(CanExport))]
        private Task ExportAsync() => _export.ShowAsync();

        [RelayCommand]
        private void OpenHelp() => _help.Show();

        [RelayCommand]
        private Task OpenSettingsAsync() => _settingsWindow.ShowAsync();
    }
}
