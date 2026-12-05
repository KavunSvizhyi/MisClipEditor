using MisClipEditor.Domain.Projects;

namespace MisClipEditor.Desktop.ViewModels.Workspace.Timeline
{
    public sealed record TransitionState(TransitionType Type, TimeSpan Duration, TimeSpan Max);
}
