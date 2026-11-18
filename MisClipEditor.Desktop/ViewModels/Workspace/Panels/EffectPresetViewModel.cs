using CommunityToolkit.Mvvm.Input;
using MisClipEditor.Domain.Effects;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.ViewModels.Workspace.Panels
{
    public sealed partial class EffectPresetViewModel(
        string title,
        string description,
        ClipEffect effect,
        bool videoOnly,
        Func<EffectPresetViewModel, Task> apply,
        Func<EffectPresetViewModel, bool> canApply) : ViewModelBase
    {
        public string Title { get; } = title;
        public string Description { get; } = description;
        public ClipEffect Effect { get; } = effect;

        public bool VideoOnly { get; } = videoOnly;

        private bool CanApply() => canApply(this);

        [RelayCommand(CanExecute = nameof(CanApply))]
        private Task Apply() => apply(this);

        public void RefreshAvailability() => ApplyCommand.NotifyCanExecuteChanged();
    }
}
