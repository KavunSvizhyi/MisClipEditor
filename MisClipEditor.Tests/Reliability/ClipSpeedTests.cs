using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Tests.Reliability
{
    public class ClipSpeedTests
    {
        [Theory]
        [InlineData(0.5, 20)]
        [InlineData(1, 10)]
        [InlineData(2, 5)]
        [InlineData(4, 2.5)]
        public void SetClipSpeed_ScalesDurationInversely(double speed, double expectedSeconds)
        {
            var scene = new Scene();
            var clip = scene.AddVideo(0, 10);

            scene.VideoTrack.SetClipSpeed(clip.Id, speed);

            clip.Duration.TotalSeconds.Should().BeApproximately(expectedSeconds, 1e-6);
        }

        [Fact]
        public void SetClipSpeed_ShiftsFollowingClipsOnSameTrack()
        {
            var scene = new Scene();
            var a = scene.AddVideo(0, 10);
            var b = scene.AddVideo(10, 10);

            scene.Project.SetClipSpeed(scene.VideoTrack.Id, a.Id, 2);

            a.Duration.Should().Be(S(5));
            b.TimelineStart.Should().Be(S(5));
        }

        [Theory]
        [InlineData(0.05)]
        [InlineData(4.5)]
        [InlineData(double.NaN)]
        [InlineData(double.PositiveInfinity)]
        public void SetClipSpeed_ThrowsOutsideSupportedRange(double speed)
        {
            var scene = new Scene();
            var clip = scene.AddVideo(0, 10);

            var act = () => scene.VideoTrack.SetClipSpeed(clip.Id, speed);

            act.Should().Throw<DomainException>();
            clip.Speed.Should().Be(1);
        }

        [Fact]
        public void SetSpeed_StretchesKeyframesTogetherWithClip()
        {
            var clip = new Scene().AddVideo(0, 10);
            clip.SetTransform(ClipTransform.Identity, [Key(0), Key(4, x: 0.5)]);

            clip.SetSpeed(2);

            clip.Keyframes[1].Time.Should().Be(S(2));
        }

        [Fact]
        public void SplitClip_KeepsSourceRangeContinuousAtDoubleSpeed()
        {
            var scene = new Scene();
            var clip = scene.AddVideo(0, 10);
            scene.VideoTrack.SetClipSpeed(clip.Id, 2);

            var right = scene.VideoTrack.SplitClip(clip.Id, S(2));

            right.SourceIn.Should().Be(clip.SourceOut);
            clip.Duration.Should().Be(S(2));
            right.Duration.Should().Be(S(3));
            right.Speed.Should().Be(2);
        }
    }
}
