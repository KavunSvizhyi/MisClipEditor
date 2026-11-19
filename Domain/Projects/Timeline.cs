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

        public Track AddTrack(TrackKind kind, string? name = null) =>
            InsertTrack(kind, kind == TrackKind.Video ? 0 : _tracks.Count, name);

        public Track InsertTrack(TrackKind kind, int index, string? name = null)
        {
            var boundary = _tracks.FindLastIndex(t => t.Kind == TrackKind.Video) + 1;
            var (min, max) = kind == TrackKind.Video ? (0, boundary) : (boundary, _tracks.Count);

            var track = new Track(kind, name ?? NextName(kind));
            _tracks.Insert(Math.Clamp(index, min, max), track);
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
