using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace MisClipEditor.Infrastructure.Persistence.DTO
{
    [JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
    [JsonDerivedType(typeof(ShapeContentDto), "shape")]
    [JsonDerivedType(typeof(TextContentDto), "text")]
    internal abstract record ContentDto(int Width, int Height);
}
