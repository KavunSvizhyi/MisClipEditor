using MisClipEditor.Domain.Projects;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.ViewModels.Workspace.Timeline
{
    public sealed record ClipPreview(
        int TrackIndex, TimeSpan Start, TimeSpan Duration, bool IsValid, int NewTrackGap = -1,
    TrackKind NewTrackKind = TrackKind.Video)
    {
        public bool IsNewTrack => NewTrackGap >= 0;
    }
}
