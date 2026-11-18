using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.ViewModels.Workspace.Panels
{
    public sealed record EffectGroupViewModel(
        string Title, 
        string Hint, 
        IReadOnlyList<EffectPresetViewModel> Items);
}
