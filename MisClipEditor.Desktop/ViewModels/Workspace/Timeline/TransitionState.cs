using MisClipEditor.Domain.Projects;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.ViewModels.Workspace.Timeline
{
    public sealed record TransitionState(TransitionType Type, TimeSpan Duration, TimeSpan Max);
}
