using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.ViewModels.Help
{
    public enum HelpPage { Guide, Shortcuts }

    public sealed partial class HelpViewModel : ViewModelBase
    {
        public HelpViewModel()
        {
            Topics = HelpContent.Topics.Select(t => new GuideTopicViewModel(t)).ToList();
            ShortcutGroups = HelpContent.ShortcutGroups;
            SelectedTopic = Topics[0];
        }

        public IReadOnlyList<GuideTopicViewModel> Topics { get; }
        public IReadOnlyList<ShortcutGroup> ShortcutGroups { get; }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsGuide))]
        [NotifyPropertyChangedFor(nameof(IsShortcuts))]
        private HelpPage _page = HelpPage.Guide;

        [ObservableProperty]
        private GuideTopicViewModel _selectedTopic = null!;

        public bool IsGuide => Page == HelpPage.Guide;
        public bool IsShortcuts => Page == HelpPage.Shortcuts;

        public void Select(HelpPage page) => Page = page;

        [RelayCommand]
        private void ShowGuide() => Select(HelpPage.Guide);

        [RelayCommand]
        private void ShowShortcuts() => Select(HelpPage.Shortcuts);
    }
}
