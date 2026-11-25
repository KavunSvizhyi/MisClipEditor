using MisClipEditor.Domain.Media;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Domain.Projects
{
    public sealed record AudioExtraction(Guid TrackId, Guid ClipId, MediaAsset Audio);
}
