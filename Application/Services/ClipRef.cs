using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Application.Services
{
    public readonly record struct ClipRef(Guid TrackId, Guid ClipId);
}
