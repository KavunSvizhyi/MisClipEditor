using System.Text.Json.Serialization;

namespace MisClipEditor.Infrastructure.Persistence.DTO
{
    [JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
    [JsonDerivedType(typeof(FadeInDto), "fadeIn")]
    [JsonDerivedType(typeof(FadeOutDto), "fadeOut")]
    [JsonDerivedType(typeof(ColorAdjustDto), "colorAdjust")]
    internal abstract record EffectDto;

    internal sealed record FadeInDto(TimeSpan Duration) : EffectDto;

    internal sealed record FadeOutDto(TimeSpan Duration) : EffectDto;
}
