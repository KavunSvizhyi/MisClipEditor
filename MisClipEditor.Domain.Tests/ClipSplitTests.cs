using MisClipEditor.Domain.Common;
using MisClipEditor.Domain.Effects;
using MisClipEditor.Domain.Tests.Data;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Domain.Tests
{
    public class ClipSplitTests
    {
        [Fact]
        public void Split_CreatesTwoAdjacentClips()
        {
            var s = new Scene();
            var clip = s.AddClip(start: 0, length: 10);

            var right = s.VideoTrack.SplitClip(clip.Id, TestData.S(4));

            Assert.Equal(TestData.S(4), clip.Duration);
            Assert.Equal(TestData.S(6), right.Duration);
            Assert.Equal(clip.TimelineEnd, right.TimelineStart);
        }

        [Fact]
        public void Split_CorrectSourceOffsets()
        {
            var s = new Scene();
            var clip = s.AddClip(start: 5, sourceIn: 2, sourceOut: 8);

            var right = s.VideoTrack.SplitClip(clip.Id, TestData.S(7));

            Assert.Equal(TestData.S(2), clip.SourceIn);
            Assert.Equal(TestData.S(4), clip.SourceOut);
            Assert.Equal(TestData.S(7), clip.TimelineEnd);

            Assert.Equal(TestData.S(7), right.TimelineStart);
            Assert.Equal(TestData.S(4), right.SourceIn);
            Assert.Equal(TestData.S(8), right.SourceOut);
        }

        [Fact]
        public void Split_AddsRightPartToTrackInOrder()
        {
            var s = new Scene();
            var clip = s.AddClip(0, 10);

            var right = s.VideoTrack.SplitClip(clip.Id, TestData.S(4));

            Assert.Equal(new[] { clip, right }, s.VideoTrack.Clips);
            Assert.Equal(clip.AssetId, right.AssetId);
            Assert.NotEqual(clip.Id, right.Id);
        }

        [Theory]
        [InlineData(-1)]   // до кліпа
        [InlineData(0)]    // рівно на початку
        [InlineData(10)]   // рівно в кінці
        [InlineData(11)]   // після кліпа
        public void Split_OutsideClipInterior(double position)
        {
            var s = new Scene();
            var clip = s.AddClip(0, 10);

            Assert.Throws<DomainException>(() => s.VideoTrack.SplitClip(clip.Id, TestData.S(position)));

            Assert.Single(s.VideoTrack.Clips);
            Assert.Equal(TestData.S(10), clip.Duration);
        }

        [Fact]
        public void Split_CopiesVolumeToRightPart()
        {
            var s = new Scene();
            var clip = s.AddClip(0, 10);
            s.VideoTrack.SetClipVolume(clip.Id, 2.5);

            var right = s.VideoTrack.SplitClip(clip.Id, TestData.S(4));

            Assert.Equal(2.5, right.Volume);
        }

        [Fact]
        public void Split_DistributesEffectsBetweenParts()
        {
            var s = new Scene();
            var clip = s.AddClip(0, 10);
            var fadeIn = new FadeInEffect(TestData.S(1));
            var fadeOut = new FadeOutEffect(TestData.S(1));
            var color = new ColorAdjustEffect(Brightness: 0.2);
            s.VideoTrack.AddEffect(clip.Id, fadeIn);
            s.VideoTrack.AddEffect(clip.Id, fadeOut);
            s.VideoTrack.AddEffect(clip.Id, color);

            var right = s.VideoTrack.SplitClip(clip.Id, TestData.S(4));

            Assert.Equal(new ClipEffect[] { fadeIn, color }, clip.Effects);
            Assert.Equal(new ClipEffect[] { fadeOut, color }, right.Effects);
        }
    }
}
