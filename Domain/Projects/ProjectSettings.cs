using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Domain.Projects
{
    public sealed record ProjectSettings(int Width, int Height, double FrameRate)
    {
        public static ProjectSettings Default { get; } = new(1920, 1080, 30);
    }
}
