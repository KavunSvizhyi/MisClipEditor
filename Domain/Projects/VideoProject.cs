using MisClipEditor.Domain.Common;
using MisClipEditor.Domain.Media;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Domain.Projects
{
    public sealed class VideoProject : Entity
    {
        private readonly List<MediaAsset> _assets = [];

        public VideoProject(string name, ProjectSettings settings)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new DomainException("The name of a project cannot be empty.");

            Name = name;
            Settings = settings;

            Timeline.AddTrack(TrackKind.Video);
            Timeline.AddTrack(TrackKind.Audio);
        }

        public string Name { get; private set; }
        public ProjectSettings Settings { get; private set; }
        public Timeline Timeline { get; } = new();
        public IReadOnlyList<MediaAsset> Assets => _assets;

        public MediaAsset ImportAsset(MediaAsset asset)
        {
            var existing = _assets.FirstOrDefault(a =>
                string.Equals(a.FilePath, asset.FilePath, StringComparison.OrdinalIgnoreCase));

            if (existing is not null) 
                return existing;

            _assets.Add(asset);
            return asset;
        }

        public MediaAsset GetAsset(Guid assetId) =>
            _assets.FirstOrDefault(a => a.Id == assetId)
            ?? throw new DomainException("The media file was not found in the project.");

        public Clip AddClip(
            Guid trackId, Guid assetId, TimeSpan timelineStart,
            TimeSpan? sourceIn = null, TimeSpan? sourceOut = null)
        {
            var asset = GetAsset(assetId);
            var track = Timeline.GetTrack(trackId);

            if (track.Kind == TrackKind.Video && asset.Kind != MediaKind.Video)
                throw new DomainException("It is possible to add only video on the track.");
            if (track.Kind == TrackKind.Audio && !asset.HasAudio)
                throw new DomainException("It is possible to add only audio on the track.");

            var tIn = sourceIn ?? TimeSpan.Zero;
            var tOut = sourceOut ?? asset.Duration;
            if (tOut > asset.Duration)
                throw new DomainException("Clip is larger than the media file.");

            var clip = new Clip(assetId, timelineStart, tIn, tOut);
            track.AddClip(clip);
            return clip;
        }

        public void TrimClip(Guid trackId, Guid clipId, TimeSpan sourceIn, TimeSpan sourceOut)
        {
            var track = Timeline.GetTrack(trackId);
            var asset = GetAsset(track.GetClip(clipId).AssetId);

            if (sourceOut > asset.Duration)
                throw new DomainException("Clip duration is too large.");

            track.TrimClip(clipId, sourceIn, sourceOut);
        }

        public void RemoveAsset(Guid assetId)
        {
            var asset = GetAsset(assetId);
            if (Timeline.Tracks.Any(t => t.Clips.Any(c => c.AssetId == assetId)))
                throw new DomainException("Media file is in the timeline.");

            _assets.Remove(asset);
        }

        public void Rename(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new DomainException("Name of a project cannot be empty.");
            Name = name;
        }
    }
}
