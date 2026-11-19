using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Infrastructure.Preview
{
    internal sealed record PreviewSegment(TimeSpan Start, TimeSpan End, PreviewClip? Clip);
}
