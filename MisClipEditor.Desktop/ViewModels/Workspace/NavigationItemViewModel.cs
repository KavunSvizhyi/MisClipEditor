using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.ViewModels.Workspace
{
    public sealed partial class NavigationItemViewModel(
        SidePanelKind kind,
        string title,
        string iconKey,
        Action<SidePanelKind> select) : ViewModelBase
    {
        public SidePanelKind Kind { get; } = kind;
        public string Title { get; } = title;

        public string IconKey { get; } = iconKey;

        [ObservableProperty]
        private bool _isActive;

        [RelayCommand]
        private void Select() => select(Kind);
    }
}
