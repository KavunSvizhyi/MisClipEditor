using MisClipEditor.Domain.Media;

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
