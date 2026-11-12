using MisClipEditor.Domain.Common;
using MisClipEditor.Domain.Effects;
using MisClipEditor.Domain.Projects;
using MisClipEditor.Domain.Tests.Data;

namespace MisClipEditor.Domain.Tests;

public class TrackTests
{
    [Fact]
    public void AddClip_KeepsClipsSortedByStart()
    {
        var s = new Scene();

        var late = s.AddClip(start: 5, length: 2);
        var early = s.AddClip(start: 0, length: 2);

        Assert.Equal(new[] { early, late }, s.VideoTrack.Clips);
    }

    [Fact]
    public void AddClip_OverlappingExistingClip()
    {
        var s = new Scene();
        s.AddClip(0, 5);

        Assert.Throws<DomainException>(() => s.AddClip(start: 4, length: 3));
        Assert.Single(s.VideoTrack.Clips);
    }

    [Fact]
    public void AddClip_AdjacentToExistingClipIsAllowed()
    {
        var s = new Scene();
        s.AddClip(0, 5);

        s.AddClip(start: 5, length: 3);

        Assert.Equal(2, s.VideoTrack.Clips.Count);
    }

    [Fact]
    public void Duration_IsZero()
    {
        var s = new Scene();

        Assert.Equal(TimeSpan.Zero, s.VideoTrack.Duration);
    }

    [Fact]
    public void MoveClip_KeepsOrder()
    {
        var s = new Scene();
        var a = s.AddClip(0, 5);
        var b = s.AddClip(10, 5);

        s.VideoTrack.MoveClip(a.Id, TestData.S(20));

        Assert.Equal(TestData.S(20), a.TimelineStart);
        Assert.Equal(new[] { b, a }, s.VideoTrack.Clips);
    }

    [Fact]
    public void MoveClip_OntoAnotherClip()
    {
        var s = new Scene();
        var a = s.AddClip(0, 5);
        s.AddClip(10, 5);

        Assert.Throws<DomainException>(() => s.VideoTrack.MoveClip(a.Id, TestData.S(8)));

        Assert.Equal(TestData.S(0), a.TimelineStart);
    }

    [Fact]
    public void MoveClip_OverlapItsPreviousPosition()
    {
        var s = new Scene();
        var clip = s.AddClip(0, 5);

        s.VideoTrack.MoveClip(clip.Id, TestData.S(2));

        Assert.Equal(TestData.S(2), clip.TimelineStart);
    }

    [Fact]
    public void MoveClip_to_negative_position_throws()
    {
        var s = new Scene();
        var clip = s.AddClip(0, 5);

        Assert.Throws<DomainException>(() => s.VideoTrack.MoveClip(clip.Id, TestData.S(-1)));
    }

    [Fact]
    public void RemoveClip_RemovesFromTrack()
    {
        var s = new Scene();
        var clip = s.AddClip(0, 5);

        s.VideoTrack.RemoveClip(clip.Id);

        Assert.Empty(s.VideoTrack.Clips);
    }

    [Fact]
    public void Operations_UnknownClipId()
    {
        var s = new Scene();

        Assert.Throws<DomainException>(() => s.VideoTrack.RemoveClip(Guid.NewGuid()));
        Assert.Throws<DomainException>(() => s.VideoTrack.MoveClip(Guid.NewGuid(), TestData.S(1)));
        Assert.Throws<DomainException>(() => s.VideoTrack.GetClip(Guid.NewGuid()));
    }

    [Fact]
    public void TrimClip_ShortensClip()
    {
        var s = new Scene();
        var clip = s.AddClip(start: 3, length: 6);

        s.VideoTrack.TrimClip(clip.Id, TestData.S(1), TestData.S(4));

        Assert.Equal(TestData.S(3), clip.TimelineStart);
        Assert.Equal(TestData.S(3), clip.Duration);
        Assert.Equal(TestData.S(1), clip.SourceIn);
        Assert.Equal(TestData.S(4), clip.SourceOut);
    }

    [Fact]
    public void TrimClip_ExtendingIntoNextClip()
    {
        var s = new Scene();
        var first = s.AddClip(0, 3);
        s.AddClip(4, 3);

        Assert.Throws<DomainException>(() => s.VideoTrack.TrimClip(first.Id, TestData.S(0), TestData.S(6)));

        Assert.Equal(TestData.S(3), first.Duration);
    }

    [Fact]
    public void TrimClip_ExtendingUpToNextClip()
    {
        var s = new Scene();
        var first = s.AddClip(0, 3);
        s.AddClip(4, 3);

        s.VideoTrack.TrimClip(first.Id, TestData.S(0), TestData.S(4));

        Assert.Equal(TestData.S(4), first.TimelineEnd);
    }

    [Fact]
    public void TrimClip_EmptyOrReversedRange()
    {
        var s = new Scene();
        var clip = s.AddClip(0, 5);

        Assert.Throws<DomainException>(() => s.VideoTrack.TrimClip(clip.Id, TestData.S(3), TestData.S(3)));
        Assert.Throws<DomainException>(() => s.VideoTrack.TrimClip(clip.Id, TestData.S(4), TestData.S(2)));
    }

    [Fact]
    public void SetClipVolume_EffectsAppliedToRightClip()
    {
        var s = new Scene();
        var a = s.AddClip(0, 2);
        var b = s.AddClip(5, 2);
        var effect = new FadeOutEffect(TestData.S(1));

        s.VideoTrack.SetClipVolume(a.Id, 0.5);
        s.VideoTrack.AddEffect(a.Id, effect);

        Assert.Equal(0.5, a.Volume);
        Assert.Contains(effect, a.Effects);
        Assert.Equal(1.0, b.Volume);
        Assert.Empty(b.Effects);

        s.VideoTrack.RemoveEffect(a.Id, effect);
        Assert.Empty(a.Effects);
    }

    [Fact]
    public void LockedTrack_RejectsModification()
    {
        var s = new Scene();
        var clip = s.AddClip(0, 5);
        var track = s.VideoTrack;
        track.IsLocked = true;

        Action[] operations =
        [
            () => track.AddClip(new Clip(s.Asset.Id, TestData.S(100), TestData.S(0), TestData.S(1))),
            () => track.RemoveClip(clip.Id),
            () => track.MoveClip(clip.Id, TestData.S(1)),
            () => track.SplitClip(clip.Id, TestData.S(2)),
            () => track.TrimClip(clip.Id, TestData.S(0), TestData.S(3)),
            () => track.SetClipVolume(clip.Id, 2),
            () => track.AddEffect(clip.Id, new FadeInEffect(TestData.S(1))),
            () => track.RemoveEffect(clip.Id, new FadeInEffect(TestData.S(1))),
        ];

        foreach (var operation in operations)
            Assert.Throws<DomainException>(operation);

        Assert.Single(track.Clips);
        Assert.Equal(TestData.S(5), clip.Duration);
    }

    [Fact]
    public void UnlockingTrack_AllowsChanges()
    {
        var s = new Scene();
        var clip = s.AddClip(0, 5);
        s.VideoTrack.IsLocked = true;
        s.VideoTrack.IsLocked = false;

        s.VideoTrack.MoveClip(clip.Id, TestData.S(1));

        Assert.Equal(TestData.S(1), clip.TimelineStart);
    }
}