using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MisClipEditor.Application.Abstractions;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.ViewModels.Help
{
    public enum HelpPage { Guide, Shortcuts }

    public sealed partial class HelpViewModel : ViewModelBase, IDisposable
    {
        private bool _started;

        public HelpViewModel(IMediaAnalyzer analyzer, IVideoFrameStreamer streamer)
        {
            Topics = HelpContent.Topics.Select(t => new GuideTopicViewModel(t, analyzer, streamer)).ToList();
            ShortcutGroups = HelpContent.ShortcutGroups;
            _selectedTopic = Topics[0];
        }

        public IReadOnlyList<GuideTopicViewModel> Topics { get; }
        public IReadOnlyList<ShortcutGroup> ShortcutGroups { get; }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsGuide))]
        [NotifyPropertyChangedFor(nameof(IsShortcuts))]
        private HelpPage _page = HelpPage.Guide;

        [ObservableProperty]
        private GuideTopicViewModel _selectedTopic;

        public bool IsGuide => Page == HelpPage.Guide;
        public bool IsShortcuts => Page == HelpPage.Shortcuts;

        public void Start()
        {
            _started = true;
            if (IsGuide) SelectedTopic.Activate();
        }

        public void Select(HelpPage page) => Page = page;

        partial void OnSelectedTopicChanged(GuideTopicViewModel oldValue, GuideTopicViewModel newValue)
        {
            oldValue?.Deactivate();
            if (_started && IsGuide) newValue.Activate();
        }

        partial void OnPageChanged(HelpPage value)
        {
            if (!_started) return;

            if (value == HelpPage.Guide) SelectedTopic.Activate();
            else SelectedTopic.Deactivate();
        }

        [RelayCommand]
        private void ShowGuide() => Select(HelpPage.Guide);

        [RelayCommand]
        private void ShowShortcuts() => Select(HelpPage.Shortcuts);

        public void Dispose()
        {
            foreach (var topic in Topics)
                topic.Dispose();
        }
    }
}
