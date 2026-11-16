using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Infrastructure.Persistence.DTO
{
    internal sealed record ColorAdjustDto(double Brightness, double Contrast, double Saturation) : EffectDto;
}
