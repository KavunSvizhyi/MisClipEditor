using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.ViewModels.Export
{
    public sealed record ResolutionOption(string Title, int Width, int Height)
    {
        public override string ToString() => Title;
    }
}
