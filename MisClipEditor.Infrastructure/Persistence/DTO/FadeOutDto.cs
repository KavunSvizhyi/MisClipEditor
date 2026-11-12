using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Infrastructure.Persistence.DTO
{
    internal sealed record FadeOutDto(TimeSpan Duration) : EffectDto;
}
