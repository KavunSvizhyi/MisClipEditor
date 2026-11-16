using CommunityToolkit.Mvvm.ComponentModel;
using MisClipEditor.Application.Projects;

namespace MisClipEditor.Desktop.ViewModels;

public partial class MainWindowViewModel(ProjectSession session) : ViewModelBase
{
    public string Title =>
        session.Current is { } project
            ? $"{project.Name}{(session.IsDirty ? " *" : "")} — VideoEditor"
            : "VideoEditor";
}
