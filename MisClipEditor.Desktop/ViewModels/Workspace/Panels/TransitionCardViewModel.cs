using CommunityToolkit.Mvvm.Input;
using MisClipEditor.Desktop.Formatting;
using MisClipEditor.Domain.Projects;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.ViewModels.Workspace.Panels
{
    public sealed partial class TransitionCardViewModel(
        TransitionOption option, Func<TransitionCardViewModel, Task> add, Func<bool> canAdd) : ViewModelBase
    {
        public TransitionType Type => option.Type;
        public string Title => option.Title;
        public string Description => option.Description;
        public string IconKey => option.IconKey;

        private bool CanAdd() => canAdd();

        [RelayCommand(CanExecute = nameof(CanAdd))]
        private Task Add() => add(this);

        public void Refresh() => AddCommand.NotifyCanExecuteChanged();
    }
}
