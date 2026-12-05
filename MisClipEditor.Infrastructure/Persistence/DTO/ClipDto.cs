namespace MisClipEditor.Infrastructure.Persistence.DTO
{
    internal sealed record ClipDto(
        Guid Id, 
        Guid AssetId, 
        TimeSpan TimelineStart, 
        TimeSpan SourceIn, 
        TimeSpan SourceOut,
        double Volume, 
        List<EffectDto> Effects, 
        TransformDto? Transform = null, 
        ContentDto? Content = null,
        List<KeyframeDto>? Keyframes = null, 
        bool AudioRemoved = false, 
        double Speed = 1, TransitionDto? 
        TransitionIn = null);
}
