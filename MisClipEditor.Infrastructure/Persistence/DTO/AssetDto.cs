using MisClipEditor.Domain.Media;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Infrastructure.Persistence.DTO
{
    internal sealed record AssetDto(
        Guid Id, 
        string FilePath, 
        MediaKind Kind, 
        TimeSpan Duration,
        int Width, 
        int Height, 
        double FrameRate, 
        bool HasAudio);
}
