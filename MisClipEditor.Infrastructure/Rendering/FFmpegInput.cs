using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Infrastructure.Rendering
{
    public sealed record FFmpegInput(string Path, TimeSpan Start, TimeSpan Duration);
}
