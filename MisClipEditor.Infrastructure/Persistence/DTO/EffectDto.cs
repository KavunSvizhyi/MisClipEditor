using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace MisClipEditor.Infrastructure.Persistence.DTO
{
    [JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
    [JsonDerivedType(typeof(FadeInDto), "fadeIn")]
    [JsonDerivedType(typeof(FadeOutDto), "fadeOut")]
    [JsonDerivedType(typeof(ColorAdjustDto), "colorAdjust")]
    internal abstract record EffectDto;
}
