using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MisClipEditor.Desktop.Formatting;
using MisClipEditor.Desktop.Services;
using MisClipEditor.Desktop.Services.Contracts;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.ViewModels.Start
{
    public sealed partial class RecentProjectViewModel(
        RecentProject project,
        IProjectThumbnailService thumbnails,
        Func<RecentProjectViewModel, Task> open,
        Action<RecentProjectViewModel> remove) : ViewModelBase
    {
        public string Name => project.Name;
        public string FilePath => project.Path;
        public string Folder => Path.GetDirectoryName(project.Path) ?? project.Path;
        public bool Exists { get; } = File.Exists(project.Path);
        public string LastOpened => RelativeTime.Format(project.LastOpened);

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasThumbnail))]
        private IImage? _thumbnail;

        public bool HasThumbnail => Thumbnail is not null;

        public async Task LoadThumbnailAsync() => Thumbnail = await thumbnails.LoadAsync(project.Path);

        [RelayCommand]
        private Task Open() => open(this);

        [RelayCommand]
        private void Remove() => remove(this);
    }
}
