using MisClipEditor.Domain.Effects;
using MisClipEditor.Domain.Objects;

namespace MisClipEditor.Domain.Projects
{
    public sealed record ClipTemplate(
        Guid TrackId, 
        TrackKind TrackKind, 
        Guid AssetId, 
        TimeSpan Offset, 
        TimeSpan SourceIn, 
        TimeSpan SourceOut,
        double Volume, 
        IReadOnlyList<ClipEffect> Effects, 
        ClipTransform Transform, 
        IReadOnlyList<Keyframe> Keyframes,
        ObjectContent? Content, 
        bool AudioRemoved = false, 
        double Speed = 1);
}
