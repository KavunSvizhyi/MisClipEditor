using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.ViewModels.Export
{
    public sealed record QualityOption(string Title, int Crf)
    {
        public override string ToString() => Title;
    }
}
