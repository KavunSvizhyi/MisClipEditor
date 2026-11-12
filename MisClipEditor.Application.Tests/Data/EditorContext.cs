using MisClipEditor.Application.Projects;
using MisClipEditor.Domain.Media;
using MisClipEditor.Domain.Projects;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Application.Tests.Data
{
    internal sealed class EditorContext
    {
        public ProjectSession Session { get; } = new();
        public VideoProject Project { get; } = new("Test", ProjectSettings.Default);
        public MediaAsset Asset { get; }
        public int ChangedCount { get; private set; }

        public EditorContext()
        {
            Asset = Project.ImportAsset(TestData.VideoAsset());
            Session.Open(Project);
            Session.Changed += () => ChangedCount++;
        }

        public Track VideoTrack => Project.Timeline.Tracks.First(t => t.Kind == TrackKind.Video);
        public Track AudioTrack => Project.Timeline.Tracks.First(t => t.Kind == TrackKind.Audio);
    }
}
