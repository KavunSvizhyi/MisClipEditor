using MisClipEditor.Domain.Media;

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
