using Avalonia.Media;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MisClipEditor.Desktop.Formatting;
using MisClipEditor.Desktop.Services;
using MisClipEditor.Desktop.Services.Contracts;
using MisClipEditor.Desktop.ViewModels.Export;
using MisClipEditor.Domain.Projects;
using System.Collections.ObjectModel;

namespace MisClipEditor.Desktop.ViewModels.Start
{
    public sealed partial class StartViewModel : ViewModelBase
    {
        private const string DefaultName = "New project";

        private static readonly ResolutionOption[] AllResolutions =
        [
            new("Full HD (1920×1080)", 1920, 1080),
            new("HD (1280×720)", 1280, 720),
            new("4K (3840×2160)", 3840, 2160),
            new("Vertical 9:16 (1080×1920)", 1080, 1920),
            new("Square 1:1 (1080×1080)", 1080, 1080)
        ];

        private static readonly FrameRateOption[] AllFrameRates = [new(24), new(25), new(30), new(50), new(60)];

        private readonly IProjectFileService _files;
        private readonly IRecentProjectsService _recents;
        private readonly INavigationService _navigation;
        private readonly IAutosaveService _autosave;
        private readonly IProjectThumbnailService _thumbnails;
        private readonly IDialogService _dialogs;
        private bool _busy;

        public StartViewModel(
            IProjectFileService files,
            IRecentProjectsService recents,
            INavigationService navigation,
            IAutosaveService autosave,
            IProjectThumbnailService thumbnails,
            IDialogService dialogs)
        {
            _files = files;
            _recents = recents;
            _navigation = navigation;
            _autosave = autosave;
            _thumbnails = thumbnails;
            _dialogs = dialogs;

            Recent.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasRecent));

            _recents.Changed += RebuildRecent;
            _autosave.Changed += RefreshAutosave;
            _thumbnails.Captured += path => Dispatcher.UIThread.Post(() => OnThumbnailCaptured(path));
            _navigation.Navigated += () =>
            {
                if (!ReferenceEquals(_navigation.CurrentPage, this)) return;

                ProjectName = DefaultName; 
                RebuildRecent();           
                RefreshAutosave();
            };

            RebuildRecent();
            RefreshAutosave();
        }

        public IReadOnlyList<ResolutionOption> Resolutions => AllResolutions;
        public IReadOnlyList<FrameRateOption> FrameRates => AllFrameRates;
        public ObservableCollection<RecentProjectViewModel> Recent { get; } = [];
        public bool HasRecent => Recent.Count > 0;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasAutosaveNote))]
        private string _autosaveNote = string.Empty;

        public bool HasAutosaveNote => AutosaveNote.Length > 0;

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(CreateCommand))]
        private string _projectName = DefaultName;

        [ObservableProperty]
        private ResolutionOption _selectedResolution = AllResolutions[0];

        [ObservableProperty]
        private FrameRateOption _selectedFrameRate = AllFrameRates[2];

        private bool CanCreate() => !string.IsNullOrWhiteSpace(ProjectName);

        [RelayCommand(CanExecute = nameof(CanCreate))]
        private void Create()
        {
            _files.Create(
                ProjectName,
                new ProjectSettings(SelectedResolution.Width, SelectedResolution.Height, SelectedFrameRate.Value));
        }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(NoAutosave))]
        private bool _hasAutosave;

        public bool NoAutosave => !HasAutosave;

        [ObservableProperty]
        private string _autosaveTitle = string.Empty;

        [ObservableProperty]
        private string _autosaveTime = string.Empty;

        [ObservableProperty]
        private string _autosaveSource = string.Empty;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasAutosaveThumbnail))]
        private IImage? _autosaveThumbnail;

        public bool HasAutosaveThumbnail => AutosaveThumbnail is not null;

        [RelayCommand]
        private Task RestoreAutosaveAsync() => RunExclusiveAsync(() => _files.RestoreAutosaveAsync());

        [RelayCommand]
        private async Task DiscardAutosaveAsync()
        {
            var confirmed = await _dialogs.ConfirmAsync(
                "Discard autosave",
                $"The autosaved copy of \"{AutosaveTitle}\" will be deleted. This cannot be undone.",
                "Discard");

            if (confirmed)
                _autosave.Clear();
        }

        private void RefreshAutosave()
        {
            if (_autosave.Info is not { } info)
            {
                AutosaveNote = string.Empty;
                HasAutosave = false;
                AutosaveTitle = string.Empty;
                AutosaveTime = string.Empty;
                AutosaveSource = string.Empty;
                AutosaveThumbnail = null;
                return;
            }

            HasAutosave = true;
            AutosaveTitle = info.ProjectName;
            AutosaveTime = RelativeTime.Format(info.SavedAt);
            AutosaveSource = info.OriginalPath is { } path ? Path.GetFileName(path) : "Never saved";
            AutosaveNote = info.IsOlderThanSavedFile()
                ? "The project file was saved after this autosave. The autosave opens as a new unsaved project, so your saved file stays untouched."
                : string.Empty;

            _ = LoadAutosaveThumbnailAsync(info.OriginalPath);
        }

        private async Task LoadAutosaveThumbnailAsync(string? originalPath)
        {
            var image = await _thumbnails.LoadAsync(originalPath);

            if (_autosave.Info?.OriginalPath == originalPath)
                AutosaveThumbnail = image;
        }

        [RelayCommand]
        private Task Open() => RunExclusiveAsync(() => _files.OpenAsync(null));

        private Task OpenRecentAsync(RecentProjectViewModel item)
        {
            return RunExclusiveAsync(() => _files.OpenAsync(item.FilePath));
        }

        private void RemoveRecent(RecentProjectViewModel item) => _recents.Remove(item.FilePath);

        private void RebuildRecent()
        {
            Recent.Clear();

            foreach (var item in _recents.Items)
            {
                var vm = new RecentProjectViewModel(item, _thumbnails, OpenRecentAsync, RemoveRecent);
                Recent.Add(vm);
                _ = vm.LoadThumbnailAsync();
            }
        }

        private void OnThumbnailCaptured(string path)
        {
            foreach (var item in Recent.Where(r => SamePath(r.FilePath, path)))
                _ = item.LoadThumbnailAsync();

            if (_autosave.Info?.OriginalPath is { } original && SamePath(original, path))
                _ = LoadAutosaveThumbnailAsync(original);
        }

        private static bool SamePath(string a, string b)
        {
            return string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase);
        }

        private async Task RunExclusiveAsync(Func<Task> action)
        {
            if (_busy) return;

            _busy = true;
            try
            {
                await action();
            }
            finally
            {
                _busy = false;
            }
        }
    }
}
