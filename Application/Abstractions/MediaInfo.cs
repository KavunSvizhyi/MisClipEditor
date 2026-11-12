using MisClipEditor.Domain.Media;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Application.Abstractions
{
    public sealed record MediaInfo(
        MediaKind Kind, 
        TimeSpan Duration, 
        int Width, 
        int Height, 
        double FrameRate, 
        bool HasAudio);
}
