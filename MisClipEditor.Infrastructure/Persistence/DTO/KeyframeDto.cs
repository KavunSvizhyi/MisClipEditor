using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Infrastructure.Persistence.DTO
{
    internal sealed record KeyframeDto(TimeSpan Time, double X, double Y, double Scale, double Rotation, double Opacity);
}
