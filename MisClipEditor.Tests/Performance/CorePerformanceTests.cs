using Moq;
using MisClipEditor.Application.Abstractions;
using MisClipEditor.Application.Rendering;
using MisClipEditor.Domain.Objects;
using MisClipEditor.Infrastructure.Persistence;
using MisClipEditor.Infrastructure.Preview;
using MisClipEditor.Infrastructure.Rendering;
using Xunit.Abstractions;

namespace MisClipEditor.Tests.Performance
{
    [CollectionDefinition("Performance", DisableParallelization = true)]
    public class PerformanceCollection;

    [Collection("Performance")]
    [Trait("Category", "Performance")]
    public class CorePerformanceTests(ITestOutputHelper output)
    {
        private readonly JsonProjectSnapshotter _snapshotter = new();

        private double Measure(string name, int items, Action action, int warmup = 2, int runs = 7)
        {
            var ms = PerfHarness.MedianMs(name, items, action, warmup, runs);
            output.WriteLine($"{name} ({items} items): {ms:0.0} ms");
            return ms;
        }

        [Fact]
        public void AddClip_Builds2000ClipTimelineWithin3Seconds()
        {
            Measure("AddClip.2000", 2000, () => new Scene().Fill(2000), warmup: 1, runs: 3).Should().BeLessThan(3000);
        }

        [Fact]
        public void CloseAllGaps_Packs3000ClipsWithin500Ms()
        {
            var scene = new Scene().Fill(3000, length: 1, gap: 1);

            Measure("CloseAllGaps.3000", 3000, () => scene.VideoTrack.CloseAllGaps(), warmup: 0, runs: 1)
                .Should().BeLessThan(500);
        }

        [Fact]
        public void Capture_Serializes1000ClipsWithin250Ms()
        {
            var project = new Scene().Fill(1000).Project;

            Measure("Snapshot.Capture.1000", 1000, () => _snapshotter.Capture(project)).Should().BeLessThan(250);
        }

        [Fact]
        public void Restore_Deserializes1000ClipsWithin250Ms()
        {
            var snapshot = _snapshotter.Capture(new Scene().Fill(1000).Project);

            Measure("Snapshot.Restore.1000", 1000, () => _snapshotter.Restore(snapshot)).Should().BeLessThan(250);
        }

        [Fact]
        public void SaveAsync_RoundTrips1000ClipsWithin1500Ms()
        {
            var project = new Scene().Fill(1000).Project;
            var path = Path.Combine(Path.GetTempPath(), $"ve_perf_{Guid.NewGuid():N}.mce");
            var repository = new JsonProjectRepository();

            try
            {
                Measure("File.RoundTrip.1000", 1000, () =>
                {
                    repository.SaveAsync(project, path).GetAwaiter().GetResult();
                    repository.LoadAsync(path).GetAwaiter().GetResult();
                }).Should().BeLessThan(1500);
            }
            finally
            {
                File.Delete(path);
            }
        }

        [Fact]
        public void Build_ComposesExportGraphFor100ClipsWithin250Ms()
        {
            var project = new Scene().Fill(100).Project;
            var objects = new Mock<IObjectImageProvider>();
            objects.Setup(o => o.GetImagePath(It.IsAny<ObjectContent>())).Returns(@"C:\tmp\obj.png");
            var builder = new FFmpegFilterGraphBuilder(objects.Object);
            var request = new RenderRequest(project, @"C:\out.mp4", new RenderSettings());

            Measure("Export.Build.100", 100, () => builder.Build(request)).Should().BeLessThan(250);
        }

        [Fact]
        public void Plan_BuildsPreviewPlanFor1000ClipsWithin500Ms()
        {
            var project = new Scene().Fill(1000).Project;
            var objects = Mock.Of<IObjectImageProvider>();
            var proxies = Mock.Of<IProxyService>();

            Measure("Preview.Plan.1000", 1000, () =>
                PreviewPlanner.Plan(project, TimeSpan.Zero, project.Timeline.Duration, objects, proxies))
                .Should().BeLessThan(500);
        }

        [Fact]
        public void Evaluate_Runs100000EvaluationsWithin200Ms()
        {
            var keys = Enumerable.Range(0, 30).Select(i => Key(i, x: i / 30.0, easing: Easing.EaseInOut)).ToList();

            Measure("Keyframes.Evaluate.100k", 100_000, () =>
            {
                for (var i = 0; i < 100_000; i++)
                    KeyframeMath.Evaluate(ClipTransform.Identity, keys, S(i % 29 + 0.5));
            }).Should().BeLessThan(200);
        }

        [Fact]
        public void Undo_Reverts100EditsOf200ClipProjectWithin3Seconds()
        {
            var ws = new Workspace(clipCount: 200);
            var ids = ws.VideoTrack.Clips.Take(100).Select(c => c.Id).ToList();

            Measure("History.Undo.100x200", 100, () =>
            {
                for (var i = 0; i < ids.Count; i++)
                    ws.Clips.Move(ws.VideoTrackId, ids[i], S(1000 + i * 2));

                while (ws.History.CanUndo) ws.History.Undo();
            }, warmup: 0, runs: 1).Should().BeLessThan(3000);
        }
    }
}