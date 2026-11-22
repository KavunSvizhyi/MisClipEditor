using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.ViewModels.Workspace.Inspector
{
    public sealed partial class InspectorSectionItemViewModel(
        InspectorSectionKind kind, string title, string iconKey, Action<InspectorSectionKind> select) : ViewModelBase
    {
        public InspectorSectionKind Kind { get; } = kind;
        public string Title { get; } = title;
        public string IconKey { get; } = iconKey;

        [ObservableProperty]
        private bool _isAvailable;

        [ObservableProperty]
        private bool _isSelected;

        [ObservableProperty]
        private bool _isHighlighted;

        [RelayCommand]
        private void Select() => select(Kind);
    }
}
