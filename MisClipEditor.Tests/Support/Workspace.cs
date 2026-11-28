using MisClipEditor.Application.Projects;
using MisClipEditor.Application.Services;
using MisClipEditor.Infrastructure.Persistence;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Tests.Support
{
    internal sealed class Workspace
    {
        public Scene Scene { get; }
        public ProjectSession Session { get; } = new();
        public JsonProjectSnapshotter Snapshotter { get; } = new();
        public ClipClipboard Clipboard { get; } = new();
        public ProjectHistory History { get; }
        public ClipService Clips { get; }
        public Guid VideoTrackId { get; }
        public Guid VideoId { get; }

        public Workspace(int clipCount = 0)
        {
            Scene = new Scene().Fill(clipCount);
            VideoTrackId = Scene.VideoTrack.Id;
            VideoId = Scene.Video.Id;

            Session.Open(Scene.Project);
            History = new ProjectHistory(Session, Snapshotter);
            Clips = new ClipService(Session, Clipboard);
        }

        public Track VideoTrack => Session.Require().Timeline.GetTrack(VideoTrackId);
    }
}
