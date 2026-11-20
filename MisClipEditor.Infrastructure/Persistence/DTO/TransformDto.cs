using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Infrastructure.Persistence.DTO
{
    internal sealed record TransformDto(double X, double Y, double Scale, double Rotation = 0, double Opacity = 1);
}
