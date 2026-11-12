using MisClipEditor.Domain.Media;
using MisClipEditor.Domain.Projects;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Domain.Tests.Data
{
    internal sealed class Scene
    {
        public VideoProject Project { get; } = new("Test", ProjectSettings.Default);
        public MediaAsset Asset { get; }

        public Scene() => Asset = Project.ImportAsset(TestData.VideoAsset());

        public Track VideoTrack => Project.Timeline.Tracks.First(t => t.Kind == TrackKind.Video);
        public Track AudioTrack => Project.Timeline.Tracks.First(t => t.Kind == TrackKind.Audio);

        /// <summary>Кліп на відеодоріжці: фрагмент джерела 0..length, що стоїть на таймлайні з позиції start.</summary>
        public Clip AddClip(double start, double length) =>
            Project.AddClip(VideoTrack.Id, Asset.Id, TestData.S(start), TestData.S(0), TestData.S(length));

        public Clip AddClip(double start, double sourceIn, double sourceOut) =>
            Project.AddClip(VideoTrack.Id, Asset.Id, TestData.S(start), TestData.S(sourceIn), TestData.S(sourceOut));
    }
}
