using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Tests.Reliability
{
    public class TrackEditingTests
    {
        [Fact]
        public void AddClip_ThrowsDomainExceptionOnOverlap()
        {
            var scene = new Scene();
            scene.AddVideo(0, 5);

            var act = () => scene.AddVideo(4, 3);

            act.Should().Throw<DomainException>();
            scene.VideoTrack.Clips.Should().HaveCount(1);
        }

        [Fact]
        public void AddClip_AcceptsAdjacentClips()
        {
            var scene = new Scene();
            scene.AddVideo(0, 5);

            scene.AddVideo(5, 3);

            scene.VideoTrack.Clips.Should().HaveCount(2);
        }

        [Fact]
        public void AddClip_KeepsClipsSortedByStart()
        {
            var scene = new Scene();
            scene.AddVideo(10, 1);
            scene.AddVideo(0, 1);
            scene.AddVideo(5, 1);

            scene.VideoTrack.Clips.Select(c => c.TimelineStart.TotalSeconds).Should().BeInAscendingOrder();
        }

        [Fact]
        public void MoveClip_KeepsOriginalPositionOnCollision()
        {
            var scene = new Scene();
            var a = scene.AddVideo(0, 2);
            scene.AddVideo(5, 2);

            var act = () => scene.VideoTrack.MoveClip(a.Id, S(4));

            act.Should().Throw<DomainException>();
            a.TimelineStart.Should().Be(S(0));
        }

        [Theory]
        [InlineData(0.001)]
        [InlineData(1)]
        [InlineData(4.999)]
        [InlineData(9.999)]
        public void SplitClip_PreservesTotalDuration(double offsetSeconds)
        {
            var scene = new Scene();
            var clip = scene.AddVideo(2, 10);
            var original = clip.Duration;

            var right = scene.VideoTrack.SplitClip(clip.Id, S(2 + offsetSeconds));

            (clip.Duration + right.Duration).Should().Be(original);
            clip.TimelineEnd.Should().Be(right.TimelineStart);
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(0)]
        [InlineData(10)]
        [InlineData(11)]
        public void SplitClip_ThrowsOutsideClipInterior(double offsetSeconds)
        {
            var scene = new Scene();
            var clip = scene.AddVideo(2, 10);

            var act = () => scene.VideoTrack.SplitClip(clip.Id, S(2 + offsetSeconds));

            act.Should().Throw<DomainException>();
            scene.VideoTrack.Clips.Should().HaveCount(1);
        }

        [Fact]
        public void TrackEdits_ThrowOnLockedTrack()
        {
            var scene = new Scene();
            var clip = scene.AddVideo(0, 5);
            var track = scene.VideoTrack;
            track.IsLocked = true;

            Action[] edits =
            [
                () => track.MoveClip(clip.Id, S(1)),
            () => track.RemoveClip(clip.Id),
            () => track.SplitClip(clip.Id, S(2)),
            () => track.DuplicateClip(clip.Id),
            () => track.SetClipVolume(clip.Id, 2),
            () => track.TrimClip(clip.Id, S(0), S(3))
            ];

            foreach (var edit in edits)
                edit.Should().Throw<DomainException>();

            track.Clips.Should().ContainSingle();
        }

        [Fact]
        public void MoveClips_RestoresEveryClipOnCollision()
        {
            var scene = new Scene();
            var a = scene.AddVideo(0, 2);
            var b = scene.AddVideo(3, 2);
            scene.AddVideo(6, 2);
            var track = scene.VideoTrack.Id;

            var act = () => scene.Project.MoveClips(
            [
                new ClipMove(track, a.Id, track, S(20)),
            new ClipMove(track, b.Id, track, S(6.5))
            ]);

            act.Should().Throw<DomainException>();
            scene.VideoTrack.Clips.Select(c => c.TimelineStart).Should().Equal(S(0), S(3), S(6));
        }

        [Fact]
        public void TrimClip_ThrowsBeyondMediaLength()
        {
            var scene = new Scene();
            var clip = scene.AddVideo(0, 5);

            var act = () => scene.Project.TrimClip(scene.VideoTrack.Id, clip.Id, S(0), S(700));

            act.Should().Throw<DomainException>();
            clip.Duration.Should().Be(S(5));
        }

        [Fact]
        public void CloseAllGaps_PacksClipsFromZero()
        {
            var scene = new Scene();
            scene.AddVideo(1, 1);
            scene.AddVideo(4, 1);
            scene.AddVideo(10, 2);

            var changed = scene.VideoTrack.CloseAllGaps();

            changed.Should().BeTrue();
            scene.VideoTrack.Clips.Select(c => c.TimelineStart).Should().Equal(S(0), S(1), S(2));
        }

        [Fact]
        public void CloseAllGaps_ReturnsFalseWhenNothingToClose()
        {
            var scene = new Scene().Fill(5);

            scene.VideoTrack.CloseAllGaps().Should().BeFalse();
        }

        [Fact]
        public void DuplicateClip_ShiftsFollowingClipsByCopyLength()
        {
            var scene = new Scene();
            var a = scene.AddVideo(0, 2);
            var b = scene.AddVideo(2, 2);

            var copy = scene.VideoTrack.DuplicateClip(a.Id);

            copy.TimelineStart.Should().Be(S(2));
            b.TimelineStart.Should().Be(S(4));
        }

        [Fact]
        public void RemoveAsset_ThrowsWhileUsedOnTimeline()
        {
            var scene = new Scene();
            scene.AddVideo(0, 2);

            var act = () => scene.Project.RemoveAsset(scene.Video.Id);

            act.Should().Throw<DomainException>();
        }
    }
}
