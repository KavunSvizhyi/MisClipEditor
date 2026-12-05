namespace MisClipEditor.Domain.Projects
{
    public sealed record ClipMove(Guid SourceTrackId, Guid ClipId, Guid TargetTrackId, TimeSpan NewStart);
}
