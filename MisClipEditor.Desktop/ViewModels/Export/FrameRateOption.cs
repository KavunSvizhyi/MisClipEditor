using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.ViewModels.Export
{
    public sealed record FrameRateOption(double Value)
    {
        public override string ToString() => $"{Value:0.##} fps";
    }
}
