using MisClipEditor.Domain.Effects;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Infrastructure.Preview
{
    internal sealed record PreviewClip(
        string Path,
        TimeSpan TimelineStart,
        TimeSpan TimelineEnd,
        TimeSpan SourceIn,
        IReadOnlyList<ClipEffect> Effects)
    {
        public TimeSpan Duration => TimelineEnd - TimelineStart;
    }
}
