using MisClipEditor.Application.Abstractions;
using MisClipEditor.Application.Rendering;
using MisClipEditor.Domain.Effects;
using MisClipEditor.Domain.Objects;
using MisClipEditor.Infrastructure.Rendering;
using Moq;
using System.Diagnostics;
using Xunit.Abstractions;

namespace MisClipEditor.Tests.Performance;

[Collection("Performance")]
[Trait("Category", "Integration")]
public class ExportBenchmarkTests(MediaLab lab, ITestOutputHelper output) : IClassFixture<MediaLab>
{
    private string Out(string name) => Path.Combine(lab.Folder, name + ".mp4");

    private static void Record(string metric, string param, object value, double number, string unit, int run = 0) =>
        Results.Add("Export", metric, param, value, run, number, unit);

    [FfmpegTheory]
    [InlineData(5)]
    [InlineData(10)]
    [InlineData(20)]
    public void Export_ProducesDurationWithin150MsOfTimeline(int seconds)
    {
        var project = LabProjects.Single(lab.Asset(lab.Video(1920, 1080, seconds)), seconds);

        var result = ExportRunner.Run(project, new RenderSettings(), Out($"dur_{seconds}"));
        var error = Math.Abs((Ffmpeg.Duration(result.Path) - project.Timeline.Duration).TotalMilliseconds);

        Record("export.time", "duration_s", seconds, result.Elapsed.TotalSeconds, "s");
        Record("export.realtime_factor", "duration_s", seconds, seconds / result.Elapsed.TotalSeconds, "x");
        Record("export.duration_error", "duration_s", seconds, error, "ms");
        Record("export.peak_memory", "duration_s", seconds, result.PeakMemoryMb, "MB");
        Record("export.cpu_seconds", "duration_s", seconds, result.CpuSeconds, "s");
        output.WriteLine($"{seconds} s: {result.Elapsed.TotalSeconds:0.0} s, error {error:0} ms");

        error.Should().BeLessThan(150);
    }

    [FfmpegTheory]
    [InlineData("baseline")]
    [InlineData("color")]
    [InlineData("fades")]
    [InlineData("scale+rotate")]
    [InlineData("keyframes")]
    [InlineData("speed2x")]
    [InlineData("text")]
    [InlineData("transition")]
    public void Export_ProducesValidFileForEveryFeature(string feature)
    {
        var source = lab.Asset(lab.Video(1920, 1080, 10));
        var objects = new Mock<IObjectImageProvider>();
        objects.Setup(o => o.GetImagePath(It.IsAny<ObjectContent>())).Returns(lab.Png(1600, 400));

        var project = FeatureProject(feature, source);

        for (var run = 0; run < 2; run++)
        {
            var result = ExportRunner.Run(project, new RenderSettings(), Out($"feature_{feature.Replace('+', '_')}_{run}"), objects.Object);
            var error = Math.Abs((Ffmpeg.Duration(result.Path) - project.Timeline.Duration).TotalMilliseconds);

            Record("export.feature_time", "feature", feature, result.Elapsed.TotalSeconds, "s", run);
            output.WriteLine($"{feature} run {run}: {result.Elapsed.TotalSeconds:0.0} s");

            error.Should().BeLessThan(250);
        }
    }

    private static VideoProject FeatureProject(string feature, MediaAsset source)
    {
        var project = new VideoProject("Lab", new ProjectSettings(1920, 1080, 30));
        var asset = project.ImportAsset(source);
        var track = project.Timeline.Tracks.First(t => t.Kind == TrackKind.Video);

        if (feature == "transition")
        {
            project.AddClip(track.Id, asset.Id, S(0), S(0), S(5));
            var second = project.AddClip(track.Id, asset.Id, S(5), S(5), S(10));
            project.AddTransition(track.Id, second.Id, TransitionType.CrossDissolve);
            return project;
        }

        var clip = project.AddClip(track.Id, asset.Id, S(0), S(0), S(10));

        switch (feature)
        {
            case "color":
                track.ApplyEffect(clip.Id, new ColorAdjustEffect(0.1, 1.2, 1.1));
                break;
            case "fades":
                track.ApplyEffect(clip.Id, new FadeInEffect(S(1)));
                track.ApplyEffect(clip.Id, new FadeOutEffect(S(1)));
                break;
            case "scale+rotate":
                clip.SetTransform(new ClipTransform(Scale: 0.5, Rotation: 30));
                break;
            case "keyframes":
                clip.SetTransform(ClipTransform.Identity, [Key(0), Key(10, x: 0.3, scale: 0.5, rotation: 90, opacity: 0.5)]);
                break;
            case "speed2x":
                project.SetClipSpeed(track.Id, clip.Id, 2);
                break;
            case "text":
                var text = project.Timeline.AddTrack(TrackKind.Text);
                project.AddObject(text.Id, new TextContent(1600, 400, "Benchmark"), S(0), S(10));
                break;
        }

        return project;
    }

    [FfmpegTheory]
    [InlineData(1280, 720)]
    [InlineData(1920, 1080)]
    [InlineData(2560, 1440)]
    public void Export_ProducesRequestedResolution(int width, int height)
    {
        var project = LabProjects.Single(lab.Asset(lab.Video(1920, 1080, 10)), 10);

        var result = ExportRunner.Run(project, new RenderSettings(Width: width, Height: height), Out($"res_{width}"));
        var video = FFMpegCore.FFProbe.Analyse(result.Path).PrimaryVideoStream!;

        Record("export.resolution_time", "width", width, result.Elapsed.TotalSeconds, "s");
        Record("export.resolution_size", "width", width, result.FileBytes / 1048576.0, "MB");

        (video.Width, video.Height).Should().Be((width, height));
    }

    [FfmpegFact]
    public void Export_QualityDecreasesMonotonicallyWithCrf()
    {
        var sourcePath = lab.Video(1920, 1080, 10);
        var project = LabProjects.Single(lab.Asset(sourcePath), 10);
        var rows = new List<(int Crf, double Ssim, double Psnr, long Bytes)>();

        foreach (var crf in new[] { 18, 23, 28, 33 })
        {
            var result = ExportRunner.Run(project, new RenderSettings(Crf: crf), Out($"crf_{crf}"));
            var (ssim, psnr) = Ffmpeg.Quality(result.Path, sourcePath);

            rows.Add((crf, ssim, psnr, result.FileBytes));
            Record("quality.ssim", "crf", crf, ssim, "ssim");
            Record("quality.psnr", "crf", crf, psnr, "dB");
            Record("quality.size", "crf", crf, result.FileBytes / 1048576.0, "MB");
            Record("quality.time", "crf", crf, result.Elapsed.TotalSeconds, "s");
        }

        rows.Select(r => r.Ssim).Should().BeInDescendingOrder();
        rows.Select(r => r.Bytes).Should().BeInDescendingOrder();
    }

    [FfmpegTheory]
    [InlineData(1)]
    [InlineData(5)]
    [InlineData(10)]
    [InlineData(20)]
    public void Export_PeakMemoryStaysUnder4GbForManyInputs(int clips)
    {
        // Кожен кліп це окремий вхід FFmpeg, тож пам'ять має рости разом із їх кількістю
        var source = lab.Asset(lab.Video(1920, 1080, 4));
        var project = new VideoProject("Lab", new ProjectSettings(1920, 1080, 30));
        var asset = project.ImportAsset(source);
        var track = project.Timeline.Tracks.First(t => t.Kind == TrackKind.Video);

        for (var i = 0; i < clips; i++)
            project.AddClip(track.Id, asset.Id, S(i * 2), S(0), S(2));

        var result = ExportRunner.Run(project, new RenderSettings(), Out($"inputs_{clips}"));

        Record("export.inputs_memory", "clips", clips, result.PeakMemoryMb, "MB");
        Record("export.inputs_time", "clips", clips, result.Elapsed.TotalSeconds, "s");

        result.PeakMemoryMb.Should().BeLessThan(4096);
    }

    [FfmpegFact]
    public async Task Export_CancelStopsWithin3SecondsAndRemovesOutput()
    {
        var project = LabProjects.Single(lab.Asset(lab.Video(1920, 1080, 60)), 60);
        var path = Out("cancel");
        var renderer = new FFMpegCoreVideoRenderer(new FFmpegFilterGraphBuilder(Mock.Of<IObjectImageProvider>()));

        using var cts = new CancellationTokenSource();
        var task = renderer.RenderAsync(new RenderRequest(project, path, new RenderSettings()), null, cts.Token);

        await Task.Delay(1500);
        var watch = Stopwatch.StartNew();
        cts.Cancel();

        var act = async () => await task;
        await act.Should().ThrowAsync<OperationCanceledException>();
        watch.Stop();

        Record("export.cancel_time", "case", "cancel_after_1.5s", watch.Elapsed.TotalMilliseconds, "ms");

        watch.ElapsedMilliseconds.Should().BeLessThan(3000);
        File.Exists(path).Should().BeFalse();
    }

    [FfmpegFact]
    public void Export_RepeatedRunsKeepStableTimeAndLeaveNoProcesses()
    {
        var project = LabProjects.Single(lab.Asset(lab.Video(1920, 1080, 5)), 5);
        var processesBefore = Process.GetProcessesByName("ffmpeg").Length;
        var times = new List<double>();

        for (var i = 1; i <= 8; i++)
        {
            var result = ExportRunner.Run(project, new RenderSettings(), Out($"soak_{i}"));
            times.Add(result.Elapsed.TotalSeconds);

            var managedMb = GC.GetTotalMemory(forceFullCollection: true) / 1048576.0;
            var handles = Process.GetCurrentProcess().HandleCount;

            Record("soak.time", "iteration", i, result.Elapsed.TotalSeconds, "s");
            Record("soak.managed_memory", "iteration", i, managedMb, "MB");
            Record("soak.handles", "iteration", i, handles, "handles");
        }

        Thread.Sleep(500);

        Stats.Median(times.TakeLast(3).ToList()).Should().BeLessThan(Stats.Median(times.Take(3).ToList()) * 1.5);
        Process.GetProcessesByName("ffmpeg").Length.Should().Be(processesBefore);
    }
}