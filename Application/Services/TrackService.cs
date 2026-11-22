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
            session.NotifyChanged(description: "Додати доріжку");
            return track;
        }

        public void Remove(Guid trackId)
        {
            session.Require().Timeline.RemoveTrack(trackId);
            session.NotifyChanged(description: "Видалити доріжку");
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
                (true, _) => "Вимкнути звук доріжки",
                (false, _) => "Увімкнути звук доріжки",
                (_, true) => "Заблокувати доріжку",
                (_, false) => "Розблокувати доріжку",
                _ => "Перейменувати доріжку"
            };

            session.NotifyChanged(description: description);
        }
    }
}
