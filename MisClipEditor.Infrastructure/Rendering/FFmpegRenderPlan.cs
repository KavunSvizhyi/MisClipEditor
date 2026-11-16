using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Infrastructure.Rendering
{
    public sealed record FFmpegRenderPlan(
        IReadOnlyList<FFmpegInput> Inputs,
        string FilterComplex,
        TimeSpan TotalDuration);
}
