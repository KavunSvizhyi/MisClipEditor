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
            : this(Guid.NewGuid(), name, settings, addDefaultTracks: true) { }

        private VideoProject(Guid id, string name, ProjectSettings settings, bool addDefaultTracks)
            : base(id)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new DomainException("The name of the projects cannot be empty.");

            Name = name;
            Settings = settings;

            if (addDefaultTracks)
            {
                Timeline.AddTrack(TrackKind.Video);
                Timeline.AddTrack(TrackKind.Audio);
            }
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
            Guid trackId, 
            Guid assetId, 
            TimeSpan timelineStart,
            TimeSpan? sourceIn = null, 
            TimeSpan? sourceOut = null)
        {
            var asset = GetAsset(assetId);
            var track = Timeline.GetTrack(trackId);
            EnsureAssetFitsTrack(track, asset);

            var tIn = sourceIn ?? TimeSpan.Zero;
            var tOut = sourceOut ?? asset.Duration;
            if (tOut > asset.Duration)
                throw new DomainException("Clip is longer than the media file.");

            var clip = new Clip(assetId, timelineStart, tIn, tOut);
            track.AddClip(clip);
            return clip;
        }

        private static void EnsureAssetFitsTrack(Track track, MediaAsset asset)
        {
            if (track.Kind == TrackKind.Video && asset.Kind != MediaKind.Video)
                throw new DomainException("Only videos can be added to a videotrack.");
            if (track.Kind == TrackKind.Audio && !asset.HasAudio)
                throw new DomainException("The file does not have an audio.");
        }

        public void MoveClipToTrack(Guid sourceTrackId, Guid clipId, Guid targetTrackId, TimeSpan newStart)
        {
            var source = Timeline.GetTrack(sourceTrackId);

            if (sourceTrackId == targetTrackId)
            {
                source.MoveClip(clipId, newStart);
                return;
            }

            var target = Timeline.GetTrack(targetTrackId);
            var clip = source.GetClip(clipId);
            EnsureAssetFitsTrack(target, GetAsset(clip.AssetId));

            var originalStart = clip.TimelineStart;
            source.Detach(clipId);
            try
            {
                target.Attach(clip, newStart);
            }
            catch
            {
                source.Attach(clip, originalStart);
                throw;
            }
        }

        public Clip AddClipOnNewTrack(
            Guid assetId, int trackGap, TimeSpan timelineStart,
            TimeSpan? sourceIn = null, TimeSpan? sourceOut = null)
        {
            var asset = GetAsset(assetId);
            var kind = asset.Kind == MediaKind.Video ? TrackKind.Video : TrackKind.Audio;

            var track = Timeline.InsertTrack(kind, trackGap);
            try
            {
                return AddClip(track.Id, assetId, timelineStart, sourceIn, sourceOut);
            }
            catch
            {
                Timeline.RemoveTrack(track.Id);
                throw;
            }
        }

        public void MoveClipToNewTrack(Guid sourceTrackId, Guid clipId, int trackGap, TimeSpan newStart)
        {
            var source = Timeline.GetTrack(sourceTrackId);
            source.GetClip(clipId); 

            var track = Timeline.InsertTrack(source.Kind, trackGap);
            try
            {
                MoveClipToTrack(sourceTrackId, clipId, track.Id, newStart);
            }
            catch
            {
                Timeline.RemoveTrack(track.Id);
                throw;
            }
        }

        public void TrimClip(
            Guid trackId, Guid clipId, TimeSpan timelineStart, TimeSpan sourceIn, TimeSpan sourceOut)
        {
            var track = Timeline.GetTrack(trackId);
            var asset = GetAsset(track.GetClip(clipId).AssetId);

            if (sourceOut > asset.Duration)
                throw new DomainException("Clip duration is too large.");

            track.TrimClip(clipId, timelineStart, sourceIn, sourceOut);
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

        public static VideoProject Restore(
            Guid id, 
            string name, 
            ProjectSettings settings, 
            IEnumerable<MediaAsset> assets, 
            IEnumerable<Track> tracks)
        {
            var project = new VideoProject(id, name, settings, addDefaultTracks: false);

            foreach (var asset in assets)
                project._assets.Add(asset);

            foreach (var track in tracks)
            {
                foreach (var clip in track.Clips)
                    project.GetAsset(clip.AssetId);

                project.Timeline.AttachTrack(track);
            }

            return project;
        }
    }
}
