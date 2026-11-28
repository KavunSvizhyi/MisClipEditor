using System.Globalization;
using Moq;
using MisClipEditor.Application.Abstractions;
using MisClipEditor.Application.Rendering;
using MisClipEditor.Domain.Objects;
using MisClipEditor.Infrastructure.Rendering;
using Xunit.Abstractions;

namespace MisClipEditor.Tests.Efficiency
{
    public class ExportGraphTests(ITestOutputHelper output)
    {
        private static FFmpegRenderPlan Plan(VideoProject project, RenderSettings? settings = null)
        {
            var objects = new Mock<IObjectImageProvider>();
            objects.Setup(o => o.GetImagePath(It.IsAny<ObjectContent>())).Returns(@"C:\tmp\obj.png");

            return new FFmpegFilterGraphBuilder(objects.Object)
                .Build(new RenderRequest(project, @"C:\out.mp4", settings ?? new RenderSettings()));
        }

        [Fact]
        public void Build_ThrowsOnEmptyTimeline()
        {
            var act = () => Plan(new Scene().Project);

            act.Should().Throw<InvalidOperationException>();
        }

        [Fact]
        public void Build_ThrowsOnOddResolution()
        {
            var scene = new Scene().Fill(1);

            var act = () => Plan(scene.Project, new RenderSettings(Width: 1921));

            act.Should().Throw<ArgumentException>();
        }

        [Fact]
        public void Build_ProducesBothOutputsAndTimelineDuration()
        {
            var scene = new Scene().Fill(3);

            var plan = Plan(scene.Project);

            plan.FilterComplex.Should().Contain("[vout]").And.Contain("[aout]");
            plan.TotalDuration.Should().Be(scene.Project.Timeline.Duration);
        }

        [Fact]
        public void Build_AddsOneVideoAndOneAudioInputPerClip()
        {
            var scene = new Scene().Fill(10);

            Plan(scene.Project).Inputs.Should().HaveCount(20);
        }

        [Fact]
        public void Build_SkipsAudioInputOfMutedTrackAndRemovedAudio()
        {
            var scene = new Scene().Fill(2);
            scene.VideoTrack.Clips[0].SetAudioRemoved(true);
            Plan(scene.Project).Inputs.Should().HaveCount(3);

            scene.VideoTrack.IsMuted = true;
            Plan(scene.Project).Inputs.Should().HaveCount(2);
        }

        [Fact]
        public void Build_UsesDecimalPointInAnyCulture()
        {
            var scene = new Scene();
            var clip = scene.AddVideo(0, 5);
            scene.VideoTrack.SetClipVolume(clip.Id, 0.5);
            scene.VideoTrack.SetClipSpeed(clip.Id, 0.5);

            var previous = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("uk-UA");

                Plan(scene.Project, new RenderSettings(FrameRate: 29.97)).FilterComplex
                    .Should().NotMatchRegex(@"\d,\d").And.Contain("29.97");
            }
            finally
            {
                CultureInfo.CurrentCulture = previous;
            }
        }

        [Fact]
        public void Build_GrowsLinearlyWithClipCount()
        {
            var small = Plan(new Scene().Fill(20).Project).FilterComplex.Length;
            var large = Plan(new Scene().Fill(40).Project).FilterComplex.Length;

            output.WriteLine($"20 clips: {small} chars, 40 clips: {large} chars");
            ((double)large / small).Should().BeInRange(1.8, 2.05);
        }

        [Fact]
        public void Build_FitsWindowsCommandLineFor40Clips()
        {
            var length = Plan(new Scene().Fill(40).Project).FilterComplex.Length;

            output.WriteLine($"40 clips: {length} chars, {length / 40.0:0} per clip (Windows limit is 32767 for the whole command line)");
            length.Should().BeLessThan(30_000);
        }
    }
}
