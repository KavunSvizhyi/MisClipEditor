using CommunityToolkit.Mvvm.Input;
using MisClipEditor.Desktop.Services;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.ViewModels.Start
{
    public sealed partial class RecentProjectViewModel(
        RecentProject project,
        Func<RecentProjectViewModel, Task> open,
        Action<RecentProjectViewModel> remove) : ViewModelBase
    {
        public string Name => project.Name;
        public string FilePath => project.Path;
        public string Folder => Path.GetDirectoryName(project.Path) ?? project.Path;

        public bool Exists { get; } = File.Exists(project.Path);

        public string LastOpened => Format(project.LastOpened);

        [RelayCommand]
        private Task Open() => open(this);

        [RelayCommand]
        private void Remove() => remove(this);

        private static string Format(DateTimeOffset time)
        {
            var local = time.LocalDateTime;
            var today = DateTime.Today;

            return local.Date == today ? $"Today, {local:HH:mm}"
                : local.Date == today.AddDays(-1) ? $"Yesterday, {local:HH:mm}"
                : local.ToString("dd.MM.yyyy");
        }
    }
}
