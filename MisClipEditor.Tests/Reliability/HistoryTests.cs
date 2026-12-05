using MisClipEditor.Domain.Effects;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Tests.Reliability
{
    public class HistoryTests
    {
        public static IEnumerable<object[]> Seeds => Enumerable.Range(1, 15).Select(i => new object[] { i });

        [Fact]
        public void Undo_RemovesAddedClip()
        {
            var ws = new Workspace();
            ws.Clips.Add(ws.VideoTrackId, ws.VideoId, S(0), S(0), S(2));

            ws.History.Undo();

            ws.VideoTrack.Clips.Should().BeEmpty();
            ws.History.CanUndo.Should().BeFalse();
        }

        [Fact]
        public void Redo_ReappliesUndoneEdit()
        {
            var ws = new Workspace();
            ws.Clips.Add(ws.VideoTrackId, ws.VideoId, S(0), S(0), S(2));
            ws.History.Undo();

            ws.History.Redo();

            ws.VideoTrack.Clips.Should().HaveCount(1);
        }

        [Fact]
        public void Undo_ClearsDirtyFlagWhenReturningToSavedState()
        {
            var ws = new Workspace();
            ws.Clips.Add(ws.VideoTrackId, ws.VideoId, S(0), S(0), S(2));
            ws.Session.MarkSaved(@"C:\p.mce");
            ws.Clips.Add(ws.VideoTrackId, ws.VideoId, S(5), S(0), S(2));

            ws.History.Undo();

            ws.Session.IsDirty.Should().BeFalse();
        }

        [Fact]
        public void SetVolume_MergesRapidDragIntoOneUndoStep()
        {
            var ws = new Workspace();
            var clip = ws.Clips.Add(ws.VideoTrackId, ws.VideoId, S(0), S(0), S(2));
            for (var i = 1; i <= 20; i++)
                ws.Clips.SetVolume(ws.VideoTrackId, clip.Id, i / 10.0);

            var steps = 0;
            while (ws.History.CanUndo)
            {
                ws.History.Undo();
                steps++;
            }

            steps.Should().Be(2);
        }

        [Fact]
        public void NotifyChanged_KeepsAtMost100UndoSteps()
        {
            var ws = new Workspace();
            for (var i = 0; i < 150; i++)
            {
                ws.Session.Require().Rename($"P{i}");
                ws.Session.NotifyChanged(description: "Rename");
            }

            var steps = 0;
            while (ws.History.CanUndo)
            {
                ws.History.Undo();
                steps++;
            }

            steps.Should().Be(100);
        }

        [Theory]
        [MemberData(nameof(Seeds))]
        public void Undo_RestoresInitialSnapshotAfterRandomEdits(int seed)
        {
            var ws = new Workspace();
            var initial = ws.Snapshotter.Capture(ws.Session.Require()).Data;

            RandomEdits(ws, new Random(seed), 80);
            while (ws.History.CanUndo) ws.History.Undo();

            ws.Snapshotter.Capture(ws.Session.Require()).Data.Should().Be(initial);
        }

        [Theory]
        [MemberData(nameof(Seeds))]
        public void Redo_RestoresFinalSnapshotAfterFullUndo(int seed)
        {
            var ws = new Workspace();
            RandomEdits(ws, new Random(seed), 80);
            var final = ws.Snapshotter.Capture(ws.Session.Require()).Data;

            while (ws.History.CanUndo) ws.History.Undo();
            while (ws.History.CanRedo) ws.History.Redo();

            ws.Snapshotter.Capture(ws.Session.Require()).Data.Should().Be(final);
        }

        private static void RandomEdits(Workspace ws, Random random, int count)
        {
            for (var i = 0; i < count; i++)
            {
                var clips = ws.VideoTrack.Clips;
                var clip = clips.Count == 0 ? null : clips[random.Next(clips.Count)];

                try
                {
                    switch (clip is null ? 0 : random.Next(6))
                    {
                        case 0:
                            ws.Clips.Add(ws.VideoTrackId, ws.VideoId, S(random.Next(0, 100)), S(0), S(random.Next(1, 4)));
                            break;
                        case 1:
                            ws.Clips.Move(ws.VideoTrackId, clip!.Id, S(random.Next(0, 100)));
                            break;
                        case 2:
                            ws.Clips.Remove(ws.VideoTrackId, clip!.Id);
                            break;
                        case 3:
                            ws.Clips.SetVolume(ws.VideoTrackId, clip!.Id, random.Next(0, 401) / 100.0);
                            break;
                        case 4:
                            ws.Clips.ApplyEffect(ws.VideoTrackId, clip!.Id, new FadeInEffect(S(random.Next(1, 40) / 10.0)));
                            break;
                        default:
                            {
                                var ms = (int)clip!.Duration.TotalMilliseconds;
                                if (ms > 2)
                                    ws.Clips.Split(ws.VideoTrackId, clip.Id, clip.TimelineStart + TimeSpan.FromMilliseconds(random.Next(1, ms)));
                                break;
                            }
                    }
                }
                catch (DomainException)
                {
                }
            }
        }
    }
}
