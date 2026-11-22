using MisClipEditor.Application.Rendering;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.ViewModels.Export
{
    public sealed record FormatOption(OutputFormat Format, string Title, string Extension)
    {
        public override string ToString() => Title;
    }
}
