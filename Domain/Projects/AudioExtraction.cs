using MisClipEditor.Domain.Media;

namespace MisClipEditor.Domain.Projects
{
    public sealed record AudioExtraction(Guid TrackId, Guid ClipId, MediaAsset Audio);
}
