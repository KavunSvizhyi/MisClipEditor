using MisClipEditor.Domain.Objects;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Infrastructure.Persistence.DTO
{
    internal sealed record ShapeContentDto(
        int Width, int Height, ShapeKind Shape, string FillColor, string? StrokeColor,
        int StrokeWidth, int CornerRadius) : ContentDto(Width, Height);
}
