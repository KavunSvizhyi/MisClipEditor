using CommunityToolkit.Mvvm.Input;
using MisClipEditor.Desktop.Formatting;
using MisClipEditor.Domain.Effects;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.ViewModels.Workspace.Inspector
{
    public sealed partial class EffectItemViewModel(
        ClipEffect effect, 
        bool canRemove, 
        Func<EffectItemViewModel, Task> remove) : ViewModelBase
    {
        public ClipEffect Effect { get; } = effect;
        public string Name => EffectFormat.Name(effect);
        public string Details => EffectFormat.Details(effect);
        public bool CanRemove { get; } = canRemove;

        [RelayCommand]
        private Task Remove() => remove(this);
    }
}
