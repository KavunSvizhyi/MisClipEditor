using CommunityToolkit.Mvvm.Input;
using MisClipEditor.Application.Services;
using MisClipEditor.Desktop.Services;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.ViewModels.Start
{
    public sealed partial class StartViewModel(ProjectService projects, INavigationService navigation)
        : ViewModelBase
    {
        // ТИМЧАСОВО: замінюється справжньою початковою сторінкою
        [RelayCommand]
        private void CreateProject()
        {
            projects.Create("New project");
            navigation.GoToWorkspace();
        }
    }
}
