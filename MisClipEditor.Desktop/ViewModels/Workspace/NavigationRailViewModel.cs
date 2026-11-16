using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.ViewModels.Workspace
{
    public sealed partial class NavigationRailViewModel : ViewModelBase
    {
        public NavigationRailViewModel()
        {
            Items =
            [
                new(SidePanelKind.Media, "Media", "Icon.Media", SelectPanel),
                new(SidePanelKind.Effects, "Effects", "Icon.Effects", SelectPanel),
                new(SidePanelKind.Transitions, "Transitions", "Icon.Transitions", SelectPanel),
                new(SidePanelKind.Objects, "Objects", "Icon.Objects", SelectPanel)
            ];
            RefreshActiveItems();
        }

        public IReadOnlyList<NavigationItemViewModel> Items { get; }

        [ObservableProperty]
        private SidePanelKind _selectedPanel = SidePanelKind.Media;

        [ObservableProperty]
        private bool _isPanelOpen = true;

        public void SelectPanel(SidePanelKind kind)
        {
            if (IsPanelOpen && SelectedPanel == kind)
            {
                IsPanelOpen = false;
                return;
            }

            SelectedPanel = kind;
            IsPanelOpen = true;
        }

        partial void OnSelectedPanelChanged(SidePanelKind value) => RefreshActiveItems();
        partial void OnIsPanelOpenChanged(bool value) => RefreshActiveItems();

        private void RefreshActiveItems()
        {
            foreach (var item in Items)
                item.IsActive = IsPanelOpen && item.Kind == SelectedPanel;
        }
    }
}
