using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Infrastructure.Rendering
{
    public sealed record FFmpegInput(string Path, TimeSpan Start, TimeSpan Duration, bool Loop = false);

    public sealed record FFmpegRenderPlan(
        IReadOnlyList<FFmpegInput> Inputs,
        string FilterComplex,
        TimeSpan TotalDuration);
}
