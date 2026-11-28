using CommunityToolkit.Mvvm.Input;
using MisClipEditor.Domain.Effects;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.ViewModels.Workspace.Panels
{
    public sealed partial class EffectTileViewModel(
        string title,
        string description,
        string iconKey,
        Type effectType,
        ClipEffect defaultEffect,
        bool videoOnly,
        Func<EffectTileViewModel, Task> add,
        Func<EffectTileViewModel, bool> canAdd,
        Func<EffectTileViewModel, bool> isApplied) : ViewModelBase
    {
        public string Title { get; } = title;
        public string Description { get; } = description;
        public string IconKey { get; } = iconKey;

        public Type EffectType { get; } = effectType;

        public ClipEffect DefaultEffect { get; } = defaultEffect;

        public bool VideoOnly { get; } = videoOnly;

        public bool IsApplied => isApplied(this);

        private bool CanAdd() => canAdd(this);

        [RelayCommand(CanExecute = nameof(CanAdd))]
        private Task Add() => add(this);

        public void Refresh()
        {
            OnPropertyChanged(nameof(IsApplied));
            AddCommand.NotifyCanExecuteChanged();
        }
    }
}
