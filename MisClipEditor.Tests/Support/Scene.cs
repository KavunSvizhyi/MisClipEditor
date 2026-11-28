using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Tests.Support
{
    internal sealed class Scene
    {
        public VideoProject Project { get; } = new("Test", ProjectSettings.Default);
        public MediaAsset Video { get; }
        public MediaAsset Music { get; }

        public Scene()
        {
            Video = Project.ImportAsset(new MediaAsset(@"C:\media\v.mp4", MediaKind.Video, S(600), 1920, 1080, 30, true));
            Music = Project.ImportAsset(new MediaAsset(@"C:\media\m.mp3", MediaKind.Audio, S(300), 0, 0, 0, true));
        }

        public Track VideoTrack => Project.Timeline.Tracks.First(t => t.Kind == TrackKind.Video);
        public Track AudioTrack => Project.Timeline.Tracks.First(t => t.Kind == TrackKind.Audio);

        public Clip AddVideo(double start, double length, double sourceIn = 0) =>
            Project.AddClip(VideoTrack.Id, Video.Id, S(start), S(sourceIn), S(sourceIn + length));

        public Scene Fill(int count, double length = 1, double gap = 0)
        {
            for (var i = 0; i < count; i++)
                AddVideo(i * (length + gap), length, sourceIn: i % 500);

            return this;
        }
    }
}
