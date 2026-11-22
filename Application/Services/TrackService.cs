using MisClipEditor.Application.Projects;
using MisClipEditor.Domain.Projects;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Application.Services
{
    public sealed class TrackService(ProjectSession session)
    {
        public Track Add(TrackKind kind, string? name = null)
        {
            var track = session.Require().Timeline.AddTrack(kind, name);
            session.NotifyChanged(description: "Add track");
            return track;
        }

        public void Remove(Guid trackId)
        {
            session.Require().Timeline.RemoveTrack(trackId);
            session.NotifyChanged(description: "Delete track");
        }

        public void Update(Guid trackId, string? name = null, bool? isMuted = null, bool? isLocked = null)
        {
            var track = session.Require().Timeline.GetTrack(trackId);

            if (name is not null) 
                track.Name = name;

            if (isMuted is not null) 
                track.IsMuted = isMuted.Value;

            if (isLocked is not null)
                track.IsLocked = isLocked.Value;

            var description = (isMuted, isLocked) switch
            {
                (true, _) => "Mute track",
                (false, _) => "Unmute track",
                (_, true) => "Lock track",
                (_, false) => "Unlock track",
                _ => "Rename track"
            };

            session.NotifyChanged(description: description);
        }
    }
}
