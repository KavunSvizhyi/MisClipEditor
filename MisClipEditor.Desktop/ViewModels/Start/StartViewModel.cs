using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MisClipEditor.Desktop.Services;
using MisClipEditor.Desktop.Services.Contracts;
using MisClipEditor.Desktop.ViewModels.Export;
using MisClipEditor.Domain.Projects;

namespace MisClipEditor.Desktop.ViewModels.Start
{
    public sealed partial class StartViewModel : ViewModelBase
    {
        private const string DefaultName = "Новий проєкт";

        private static readonly ResolutionOption[] AllResolutions =
        [
            new("Full HD (1920×1080)", 1920, 1080),
        new("HD (1280×720)", 1280, 720),
        new("4K (3840×2160)", 3840, 2160),
        new("Вертикальне 9:16 (1080×1920)", 1080, 1920),
        new("Квадрат 1:1 (1080×1080)", 1080, 1080)
        ];

        private static readonly FrameRateOption[] AllFrameRates = [new(24), new(25), new(30), new(50), new(60)];

        private readonly IProjectFileService _files;
        private readonly IRecentProjectsService _recents;
        private readonly INavigationService _navigation;
        private bool _busy;

        public StartViewModel(
            IProjectFileService files, IRecentProjectsService recents, INavigationService navigation)
        {
            _files = files;
            _recents = recents;
            _navigation = navigation;

            Recent.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasRecent));

            _recents.Changed += RebuildRecent;
            _navigation.Navigated += () =>
            {
                if (!ReferenceEquals(_navigation.CurrentPage, this)) return;

                ProjectName = DefaultName;  
                RebuildRecent();            
            };

            RebuildRecent();
        }

        public IReadOnlyList<ResolutionOption> Resolutions => AllResolutions;
        public IReadOnlyList<FrameRateOption> FrameRates => AllFrameRates;
        public ObservableCollection<RecentProjectViewModel> Recent { get; } = [];
        public bool HasRecent => Recent.Count > 0;

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(CreateCommand))]
        private string _projectName = DefaultName;

        [ObservableProperty]
        private ResolutionOption _selectedResolution = AllResolutions[0];

        [ObservableProperty]
        private FrameRateOption _selectedFrameRate = AllFrameRates[2];

        private bool CanCreate() => !string.IsNullOrWhiteSpace(ProjectName);

        [RelayCommand(CanExecute = nameof(CanCreate))]
        private void Create() =>
            _files.Create(
                ProjectName,
                new ProjectSettings(SelectedResolution.Width, SelectedResolution.Height, SelectedFrameRate.Value));

        [RelayCommand]
        private Task Open() => OpenCoreAsync(null);

        private Task OpenRecentAsync(RecentProjectViewModel item) => OpenCoreAsync(item.FilePath);

        private void RemoveRecent(RecentProjectViewModel item) => _recents.Remove(item.FilePath);

        private async Task OpenCoreAsync(string? path)
        {
            if (_busy) return;

            _busy = true;
            try
            {
                await _files.OpenAsync(path);
            }
            finally
            {
                _busy = false;
            }
        }

        private void RebuildRecent()
        {
            Recent.Clear();
            foreach (var item in _recents.Items)
                Recent.Add(new RecentProjectViewModel(item, OpenRecentAsync, RemoveRecent));
        }
    }
}
