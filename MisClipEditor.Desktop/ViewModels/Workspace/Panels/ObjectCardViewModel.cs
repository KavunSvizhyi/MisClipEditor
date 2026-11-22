using CommunityToolkit.Mvvm.Input;
using MisClipEditor.Domain.Objects;
using MisClipEditor.Domain.Projects;

namespace MisClipEditor.Desktop.ViewModels.Workspace.Panels
{
    public sealed partial class ObjectCardViewModel(
        string title, string description, string iconKey,
        ObjectContent content, ClipTransform transform,
        Func<ObjectCardViewModel, Task> add, Func<bool> canAdd) : ViewModelBase
    {
        public string Title { get; } = title;
        public string Description { get; } = description;
        public string IconKey { get; } = iconKey;

        public ObjectContent Content { get; } = content;

        public ClipTransform Transform { get; } = transform;

        private bool CanAdd() => canAdd();

        [RelayCommand(CanExecute = nameof(CanAdd))]
        private Task Add() => add(this);

        public void Refresh() => AddCommand.NotifyCanExecuteChanged();
    }
}
