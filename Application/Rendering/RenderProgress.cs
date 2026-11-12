using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Application.Rendering
{
    public sealed record RenderProgress(double Percent, TimeSpan Processed);
}
