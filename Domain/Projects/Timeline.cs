using MisClipEditor.Domain.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Domain.Projects
{
    public sealed class Timeline
    {
        private readonly List<Track> _tracks = [];

        public IReadOnlyList<Track> Tracks => _tracks;
        public TimeSpan Duration => _tracks.Count == 0 ? TimeSpan.Zero : _tracks.Max(t => t.Duration);

        public Track AddTrack(TrackKind kind, string? name = null)
        {
            var track = new Track(kind, name ?? NextName(kind));

            if (kind == TrackKind.Video)
                _tracks.Insert(0, track);
            else
                _tracks.Add(track);

            return track;
        }

        private string NextName(TrackKind kind)
        {
            var number = _tracks.Count(t => t.Kind == kind) + 1;
            while (_tracks.Any(t => t.Name == $"{kind} {number}"))
                number++;

            return $"{kind} {number}";
        }

        public void AttachTrack(Track track)
        {
            if (_tracks.Any(t => t.Id == track.Id))
                throw new DomainException("The track has been added already.");
            _tracks.Add(track);
        }

        public void RemoveTrack(Guid trackId) => _tracks.Remove(GetTrack(trackId));

        public Track GetTrack(Guid trackId) =>
            _tracks.FirstOrDefault(t => t.Id == trackId)
            ?? throw new DomainException("Track was not found.");
    }
}
