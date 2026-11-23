using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Domain.Projects
{
    public sealed record ClipMove(Guid SourceTrackId, Guid ClipId, Guid TargetTrackId, TimeSpan NewStart);
}
