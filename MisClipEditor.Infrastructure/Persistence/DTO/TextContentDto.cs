using MisClipEditor.Domain.Objects;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Infrastructure.Persistence.DTO
{
    internal sealed record TextContentDto(
        int Width, int Height, string Text, string FontFamily, int FontSize,
        bool Bold, bool Italic, TextAlign Align, string Color) : ContentDto(Width, Height);
}
