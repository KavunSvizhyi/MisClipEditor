using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Application.Rendering
{
    public sealed record RenderSettings(
        OutputFormat Format = OutputFormat.Mp4,
        int Width = 1920,
        int Height = 1080,
        double FrameRate = 30,
        int Crf = 23);
}
