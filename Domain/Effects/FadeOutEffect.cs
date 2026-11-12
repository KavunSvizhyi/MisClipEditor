using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Domain.Effects
{
    public sealed record FadeOutEffect(TimeSpan Duration) : ClipEffect;
}
