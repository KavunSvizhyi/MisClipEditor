using MisClipEditor.Domain.Common;

namespace MisClipEditor.Domain.Projects
{
    public sealed class Timeline
    {
        private readonly List<Track> _tracks = [];

        public IReadOnlyList<Track> Tracks => _tracks;
        public TimeSpan Duration => _tracks.Count == 0 ? TimeSpan.Zero : _tracks.Max(t => t.Duration);

        public Track AddTrack(TrackKind kind, string? name = null)
        {
            return InsertTrack(kind, kind == TrackKind.Audio ? int.MaxValue : 0, name);
        }

        public Track InsertTrack(TrackKind kind, int index, string? name = null)
        {
            var min = _tracks.Count(t => Rank(t.Kind) < Rank(kind));
            var max = min + _tracks.Count(t => t.Kind == kind);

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

        public Track GetTrack(Guid trackId)
        {
            return _tracks.FirstOrDefault(t => t.Id == trackId) ?? throw new DomainException("Track was not found.");
        }

        private static int Rank(TrackKind kind)
        {
            return kind switch
            {
                TrackKind.Text => 0,
                TrackKind.Video => 1,
                _ => 2
            };
        }   
    }
}
