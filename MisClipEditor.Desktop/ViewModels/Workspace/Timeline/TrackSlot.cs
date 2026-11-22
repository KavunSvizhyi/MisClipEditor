using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.ViewModels.Workspace.Timeline
{
    public readonly record struct TrackSlot(int TrackIndex, int Gap)
    {
        public static TrackSlot OnTrack(int index) => new(index, -1);
        public static TrackSlot NewTrackAt(int gap) => new(-1, gap);

        public bool IsNewTrack => Gap >= 0;
    }
}
