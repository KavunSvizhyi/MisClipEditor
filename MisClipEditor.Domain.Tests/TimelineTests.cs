using MisClipEditor.Domain.Common;
using MisClipEditor.Domain.Projects;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Domain.Tests
{
    public class TimelineTests
    {
        [Fact]
        public void NewTimeline_Empty()
        {
            var timeline = new Timeline();

            Assert.Empty(timeline.Tracks);
            Assert.Equal(TimeSpan.Zero, timeline.Duration);
        }

        [Fact]
        public void RemoveTrack_RemovesTrack()
        {
            var timeline = new Timeline();
            var track = timeline.AddTrack(TrackKind.Video);

            timeline.RemoveTrack(track.Id);

            Assert.Empty(timeline.Tracks);
        }

        [Fact]
        public void Operations_UnknownTrackId()
        {
            var timeline = new Timeline();

            Assert.Throws<DomainException>(() => timeline.GetTrack(Guid.NewGuid()));
            Assert.Throws<DomainException>(() => timeline.RemoveTrack(Guid.NewGuid()));
        }
    }
}
