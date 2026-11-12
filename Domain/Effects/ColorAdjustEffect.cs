using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Domain.Effects
{
    public sealed record ColorAdjustEffect(
        double Brightness = 0,   // [-1; 1]
        double Contrast = 1,     // [0; 2]
        double Saturation = 1    // [0; 3]
    ) : ClipEffect;
}
