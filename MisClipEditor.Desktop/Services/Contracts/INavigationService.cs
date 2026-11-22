using MisClipEditor.Desktop.ViewModels;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.Services
{
    public interface INavigationService
    {
        ViewModelBase CurrentPage { get; }
        event Action? Navigated;

        void GoToStart();
        void GoToWorkspace();
    }
}
