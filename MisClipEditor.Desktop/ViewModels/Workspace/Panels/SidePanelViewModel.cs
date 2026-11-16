using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.ViewModels.Workspace.Panels
{
    public abstract class SidePanelViewModel(SidePanelKind kind, string title) : ViewModelBase
    {
        public SidePanelKind Kind { get; } = kind;
        public string Title { get; } = title;
    }
}
