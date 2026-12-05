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
    [Collection("Performance")]
    [Trait("Category", "Scalability")]
    public class ScalabilityTests(ITestOutputHelper output)
    {
        private static readonly int[] Sizes = [50, 100, 200, 400, 800, 1600, 3200];
        private const double LinearLimit = 2;

        private readonly JsonProjectSnapshotter _snapshotter = new();

        private void Report(string metric, double slope) => output.WriteLine($"{metric}: exponent {slope:0.00}");

        [Fact]
        public void AddClip_GrowsSlowerThanCubicWithClipCount()
        {
            // Кожне додавання перевіряє перетин і сортує список, тож очікується до n² log n; тут лише межа від гіршого
            var slope = Sweep.Run("Scalability", "project.build", Sizes, n => () => new Scene().Fill(n), runs: 3);

            Report("project.build", slope);
            slope.Should().BeLessThan(2.6);
        }

        [Fact]
        public void Capture_ScalesLinearlyWithClipCount()
        {
            var slope = Sweep.Run("Scalability", "snapshot.capture", Sizes, n =>
            {
                var project = new Scene().Fill(n).Project;
                return () => _snapshotter.Capture(project);
            });

            Report("snapshot.capture", slope);
            slope.Should().BeLessThan(LinearLimit);
        }

        [Fact]
        public void Restore_ScalesLinearlyWithClipCount()
        {
            var slope = Sweep.Run("Scalability", "snapshot.restore", Sizes, n =>
            {
                var snapshot = _snapshotter.Capture(new Scene().Fill(n).Project);
                return () => _snapshotter.Restore(snapshot);
            });

            Report("snapshot.restore", slope);
            slope.Should().BeLessThan(LinearLimit);
        }

        [Fact]
        public void SaveAsync_ScalesLinearlyWithClipCount()
        {
            var repository = new JsonProjectRepository();
            var path = Path.Combine(Path.GetTempPath(), $"ve_sweep_{Guid.NewGuid():N}.mce");

            try
            {
                var slope = Sweep.Run("Scalability", "file.roundtrip", Sizes, n =>
                {
                    var project = new Scene().Fill(n).Project;
                    return () =>
                    {
                        repository.SaveAsync(project, path).GetAwaiter().GetResult();
                        repository.LoadAsync(path).GetAwaiter().GetResult();
                    };
                });

                Report("file.roundtrip", slope);
                slope.Should().BeLessThan(LinearLimit);
            }
            finally
            {
                File.Delete(path);
            }
        }

        [Fact]
        public void Build_ScalesLinearlyWithClipCount()
        {
            var objects = new Mock<IObjectImageProvider>();
            objects.Setup(o => o.GetImagePath(It.IsAny<ObjectContent>())).Returns(@"C:\tmp\obj.png");

            var slope = Sweep.Run("Scalability", "export.graph.build", Sizes, n =>
            {
                var project = new Scene().Fill(n).Project;
                var builder = new FFmpegFilterGraphBuilder(objects.Object);
                var request = new RenderRequest(project, @"C:\out.mp4", new RenderSettings());

                // Довжина графа ідеться командним рядком FFmpeg, тож її зростання теж результат вимірювання
                var plan = builder.Build(request);
                Results.Add("Scalability", "export.graph.chars", "clips", n, 0, plan.FilterComplex.Length, "chars");
                Results.Add("Scalability", "export.graph.inputs", "clips", n, 0, plan.Inputs.Count, "inputs");

                return () => builder.Build(request);
            });

            Report("export.graph.build", slope);
            slope.Should().BeLessThan(LinearLimit);
        }

        [Fact]
        public void Plan_GrowsAtMostQuadraticallyWithClipCount()
        {
            // Для кожної точки розриву планувальник перебирає всі шматки, тож очікується близько n²
            var objects = Mock.Of<IObjectImageProvider>();
            var proxies = Mock.Of<IProxyService>();

            var slope = Sweep.Run("Scalability", "preview.plan", Sizes, n =>
            {
                var project = new Scene().Fill(n).Project;
                return () => PreviewPlanner.Plan(project, TimeSpan.Zero, project.Timeline.Duration, objects, proxies);
            });

            Report("preview.plan", slope);
            slope.Should().BeLessThan(2.3);
        }

        [Fact]
        public void Move_LatencyGrowsAtMostLinearlyWithClipCount()
        {
            // Кожна правка знімає повний знімок проєкту для історії, тож затримка правки має бути O(n)
            var slope = Sweep.Run("Scalability", "edit.latency", Sizes, n =>
            {
                var ws = new Workspace(n);
                var id = ws.VideoTrack.Clips[0].Id;
                var flip = false;

                return () =>
                {
                    flip = !flip;
                    ws.Clips.Move(ws.VideoTrackId, id, S(flip ? 1_000_000 : 1_000_010));
                };
            });

            Report("edit.latency", slope);
            slope.Should().BeLessThan(LinearLimit);
        }

        [Fact]
        public void Undo_LatencyGrowsAtMostLinearlyWithClipCount()
        {
            var slope = Sweep.Run("Scalability", "history.undo_redo", Sizes, n =>
            {
                var ws = new Workspace(n);
                ws.Clips.Move(ws.VideoTrackId, ws.VideoTrack.Clips[0].Id, S(1_000_000));

                return () =>
                {
                    ws.History.Undo();
                    ws.History.Redo();
                };
            });

            Report("history.undo_redo", slope);
            slope.Should().BeLessThan(LinearLimit);
        }

        [Fact]
        public void Move_HistoryMemoryGrowsAtMostLinearlyWithClipCount()
        {
            var points = new List<(double, double)>();

            foreach (var n in new[] { 100, 200, 400, 800, 1600 })
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                var before = GC.GetTotalMemory(forceFullCollection: true);

                var ws = new Workspace(n);
                var id = ws.VideoTrack.Clips[0].Id;
                for (var i = 0; i < 100; i++)
                    ws.Clips.Move(ws.VideoTrackId, id, S(1_000_000 + i));

                var megabytes = (GC.GetTotalMemory(forceFullCollection: true) - before) / 1048576.0;
                Results.Add("Scalability", "history.memory", "clips", n, 0, megabytes, "MB");
                points.Add((n, megabytes));

                GC.KeepAlive(ws);
            }

            var slope = Stats.LogLogSlope(points);
            Results.Add("Scalability", "history.memory.slope", "all", "all", 0, slope, "exponent");

            Report("history.memory", slope);
            slope.Should().BeLessThan(LinearLimit);
            points[^1].Item2.Should().BeLessThan(500, "100 history steps of a 1600-clip project must not exceed 500 MB");
        }
    }
}
