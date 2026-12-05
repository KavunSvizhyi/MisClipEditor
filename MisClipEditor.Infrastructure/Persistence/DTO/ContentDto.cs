using MisClipEditor.Domain.Objects;
using System.Text.Json.Serialization;

namespace MisClipEditor.Infrastructure.Persistence.DTO
{
    [JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
    [JsonDerivedType(typeof(ShapeContentDto), "shape")]
    [JsonDerivedType(typeof(TextContentDto), "text")]
    internal abstract record ContentDto(int Width, int Height);

    internal sealed record ShapeContentDto(
        int Width,
        int Height,
        ShapeKind Shape,
        string FillColor,
        string? StrokeColor,
        int StrokeWidth,
        int CornerRadius) : ContentDto(Width, Height);

    internal sealed record TextContentDto(
        int Width,
        int Height,
        string Text,
        string FontFamily,
        int FontSize,
        bool Bold,
        bool Italic,
        TextAlign Align,
        string Color) : ContentDto(Width, Height);
}
