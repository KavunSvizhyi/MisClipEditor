using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Infrastructure.Persistence.DTO
{
    internal sealed record FadeInDto(TimeSpan Duration) : EffectDto;
}
