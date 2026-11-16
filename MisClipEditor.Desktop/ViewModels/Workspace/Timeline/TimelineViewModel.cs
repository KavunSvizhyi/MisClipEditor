using CommunityToolkit.Mvvm.Input;
using MisClipEditor.Application.Services;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.ViewModels.Workspace.Timeline
{
    public sealed partial class TimelineViewModel(ProjectService projects) : ViewModelBase
    {
        // Temporary
        [RelayCommand]
        private void SimulateChange() => projects.Rename($"Project {DateTime.Now:HH:mm:ss}");
    }
}
