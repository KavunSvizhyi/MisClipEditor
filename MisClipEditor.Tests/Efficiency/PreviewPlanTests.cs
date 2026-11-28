using MisClipEditor.Application.Abstractions;
using MisClipEditor.Infrastructure.Preview;
using Moq;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Tests.Efficiency
{
    public class PreviewPlanTests
    {
        private static IReadOnlyList<PreviewSegment> Plan(
            VideoProject project, double from, double to, IProxyService? proxies = null) =>
            PreviewPlanner.Plan(project, S(from), S(to), Mock.Of<IObjectImageProvider>(), proxies ?? Mock.Of<IProxyService>());

        [Fact]
        public void Plan_ReturnsEmptyForEmptyRange()
        {
            Plan(new Scene().Fill(3).Project, 2, 2).Should().BeEmpty();
        }

        [Fact]
        public void Plan_CoversRangeWithoutGapsOrOverlaps()
        {
            var scene = new Scene().Fill(50, length: 1, gap: 0.5);
            var end = scene.Project.Timeline.Duration.TotalSeconds;

            var segments = Plan(scene.Project, 0, end);

            segments[0].Start.Should().Be(S(0));
            segments[^1].End.Should().Be(S(end));
            for (var i = 1; i < segments.Count; i++)
                segments[i].Start.Should().Be(segments[i - 1].End);
        }

        [Fact]
        public void Plan_CreatesOneSegmentPerClipWhenClipsAreAdjacent()
        {
            var scene = new Scene().Fill(50);

            Plan(scene.Project, 0, 50).Should().HaveCount(50);
        }

        [Fact]
        public void Plan_CreatesOnlyNeededSegmentsAroundGaps()
        {
            var scene = new Scene().Fill(50, length: 1, gap: 0.5);

            Plan(scene.Project, 0, scene.Project.Timeline.Duration.TotalSeconds).Should().HaveCount(99);
        }

        [Fact]
        public void Plan_UsesProxyWhenOneIsReady()
        {
            var scene = new Scene();
            scene.AddVideo(0, 1);
            var proxies = new Mock<IProxyService>();
            proxies.Setup(p => p.Resolve(It.IsAny<MediaAsset>())).Returns(@"C:\proxy.mp4");

            var segments = Plan(scene.Project, 0, 1, proxies.Object);

            segments.Single().Pieces.Single().Path.Should().Be(@"C:\proxy.mp4");
        }
    }
}
