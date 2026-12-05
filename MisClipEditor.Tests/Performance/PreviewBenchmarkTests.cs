using MisClipEditor.Application.Abstractions;
using MisClipEditor.Infrastructure.Media;
using MisClipEditor.Infrastructure.Preview;
using Moq;
using System.Diagnostics;
using Xunit.Abstractions;

namespace MisClipEditor.Tests.Performance;

[Collection("Performance")]
[Trait("Category", "Integration")]
public class PreviewBenchmarkTests(MediaLab lab, ITestOutputHelper output) : IClassFixture<MediaLab>
{
    private static FFmpegPreviewService Service(IProxyService? proxies = null) =>
        new(Mock.Of<IObjectImageProvider>(), proxies ?? Mock.Of<IProxyService>());

    [FfmpegTheory]
    [InlineData(320)]
    [InlineData(640)]
    [InlineData(960)]
    [InlineData(1280)]
    [InlineData(1920)]
    public async Task RenderFrame_ReturnsFrameOfRequestedWidth(int width)
    {
        var project = LabProjects.Single(lab.Asset(lab.Video(1920, 1080, 10)), 10);
        var service = Service();
        var samples = new List<double>();
        PreviewFrame? frame = null;

        for (var run = 0; run < 6; run++)
        {
            var watch = Stopwatch.StartNew();
            frame = await service.RenderFrameAsync(project, S(3 + run * 0.5), width);
            watch.Stop();

            // Перший прогін прогріває файловий кеш і не береться до уваги
            if (run == 0) continue;

            samples.Add(watch.Elapsed.TotalMilliseconds);
            Results.Add("Preview", "preview.seek_latency", "width", width, run, samples[^1], "ms");
        }

        output.WriteLine($"{width}px: median {Stats.Median(samples):0} ms");

        frame!.Width.Should().Be(width & ~1);
        frame.Pixels.Length.Should().Be(frame.Width * frame.Height * 4);
        Stats.Median(samples).Should().BeLessThan(3000);
    }

    [FfmpegTheory]
    [InlineData(640)]
    [InlineData(960)]
    [InlineData(1280)]
    [InlineData(1920)]
    public async Task PlayAsync_DeliversRealtimeThroughputAtLowWidths(int width)
    {
        var project = LabProjects.Single(lab.Asset(lab.Video(1920, 1080, 10)), 10);
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(12));

        var total = Stopwatch.StartNew();
        Stopwatch? afterFirst = null;
        var firstFrameMs = 0.0;
        var frames = 0;

        try
        {
            await foreach (var _ in Service().PlayAsync(project, TimeSpan.Zero, width, cts.Token))
            {
                if (frames == 0)
                {
                    firstFrameMs = total.Elapsed.TotalMilliseconds;
                    afterFirst = Stopwatch.StartNew();
                }

                if (++frames >= 150) break;
            }
        }
        catch (OperationCanceledException)
        {
        }

        frames.Should().BeGreaterThan(1);

        // Кадри віддаються без очікування, тож це швидкість декодування, а не відтворення
        var fps = (frames - 1) / afterFirst!.Elapsed.TotalSeconds;

        Results.Add("Preview", "preview.first_frame", "width", width, 0, firstFrameMs, "ms");
        Results.Add("Preview", "preview.throughput", "width", width, 0, fps, "fps");
        Results.Add("Preview", "preview.realtime_factor", "width", width, 0, fps / 30, "x");
        output.WriteLine($"{width}px: {fps:0.0} fps, first frame {firstFrameMs:0} ms");

        if (width <= 640)
            fps.Should().BeGreaterThan(30);
    }

    [FfmpegFact]
    public async Task PlayAsync_KeepsMaxFrameGapUnder500MsAtClipBoundary()
    {
        var first = lab.Asset(lab.Video(1920, 1080, 6));
        var second = lab.Asset(lab.Video(1280, 720, 6));

        var project = new VideoProject("Lab", new ProjectSettings(1920, 1080, 30));
        var track = project.Timeline.Tracks.First(t => t.Kind == TrackKind.Video);
        project.AddClip(track.Id, project.ImportAsset(first).Id, S(0), S(0), S(3));
        project.AddClip(track.Id, project.ImportAsset(second).Id, S(3), S(0), S(3));

        var gaps = new List<double>();
        var watch = Stopwatch.StartNew();
        var previous = TimeSpan.Zero;

        await foreach (var _ in Service().PlayAsync(project, TimeSpan.Zero, 960))
        {
            var now = watch.Elapsed;
            if (gaps.Count > 0 || previous != TimeSpan.Zero)
                gaps.Add((now - previous).TotalMilliseconds);

            previous = now;
        }

        for (var i = 0; i < gaps.Count; i++)
            Results.Add("Preview", "preview.frame_gap", "frame", i, 0, gaps[i], "ms");

        Results.Add("Preview", "preview.gap_stats", "percentile", "p50", 0, Stats.Percentile(gaps, 50), "ms");
        Results.Add("Preview", "preview.gap_stats", "percentile", "p95", 0, Stats.Percentile(gaps, 95), "ms");
        Results.Add("Preview", "preview.gap_stats", "percentile", "max", 0, gaps.Max(), "ms");
        output.WriteLine($"max gap {gaps.Max():0} ms, p95 {Stats.Percentile(gaps, 95):0} ms");

        gaps.Max().Should().BeLessThan(500);
    }

    [FfmpegTheory]
    [InlineData(1280, 720)]
    [InlineData(1920, 1080)]
    [InlineData(2560, 1440)]
    [InlineData(3840, 2160)]
    public async Task Proxy_BuildsUsableFileForEverySourceResolution(int width, int height)
    {
        // Проксі кладуться в реальний кеш користувача (LocalAppData\VideoEditor\proxies): це невеликі файли
        var asset = lab.Asset(lab.Video(width, height, 5));
        using var proxies = new FFmpegProxyService { Mode = ProxyMode.All };

        var watch = Stopwatch.StartNew();
        proxies.Ensure(asset);
        var state = await WaitAsync(proxies, asset, TimeSpan.FromMinutes(3));
        watch.Stop();

        state.Should().Be(ProxyState.Ready);

        var proxyPath = proxies.Resolve(asset)!;
        var proxyVideo = FFMpegCore.FFProbe.Analyse(proxyPath).PrimaryVideoStream!;

        Results.Add("Proxy", "proxy.build_time", "source_width", width, 0, watch.Elapsed.TotalSeconds, "s");
        Results.Add("Proxy", "proxy.size", "source_width", width, 0, new FileInfo(proxyPath).Length / 1048576.0, "MB");

        Math.Max((int)proxyVideo.Width!, (int)proxyVideo.Height!).Should().BeLessThanOrEqualTo(1280);
    }

    [FfmpegFact]
    public async Task Proxy_ReducesFirstFrameLatencyFor4KSource()
    {
        var asset = lab.Asset(lab.Video(3840, 2160, 10));
        var project = LabProjects.Single(asset, 10);
        using var proxies = new FFmpegProxyService { Mode = ProxyMode.All };
        var service = Service(proxies);

        async Task<double> MedianLatencyAsync(string label)
        {
            var samples = new List<double>();

            for (var run = 0; run < 6; run++)
            {
                var watch = Stopwatch.StartNew();
                await service.RenderFrameAsync(project, S(3 + run * 0.5), 960);
                watch.Stop();

                if (run == 0) continue;
                samples.Add(watch.Elapsed.TotalMilliseconds);
                Results.Add("Proxy", "proxy.seek_latency", "source", label, run, samples[^1], "ms");
            }

            return Stats.Median(samples);
        }

        // Спершу без проксі: воно ще не створене
        var original = await MedianLatencyAsync("original");

        proxies.Ensure(asset);
        (await WaitAsync(proxies, asset, TimeSpan.FromMinutes(3))).Should().Be(ProxyState.Ready);

        var proxy = await MedianLatencyAsync("proxy");
        output.WriteLine($"original {original:0} ms, proxy {proxy:0} ms");

        proxy.Should().BeLessThan(original);
    }

    [FfmpegTheory]
    [InlineData(10)]
    [InlineData(30)]
    [InlineData(60)]
    public async Task ExtractAsync_CreatesAudioOnlyFileQuickly(int seconds)
    {
        var video = lab.Video(640, 360, seconds);

        var watch = Stopwatch.StartNew();
        var path = await new FFmpegAudioExtractor().ExtractAsync(video);
        watch.Stop();

        var info = FFMpegCore.FFProbe.Analyse(path);
        Results.Add("Audio", "extract.time", "duration_s", seconds, 0, watch.Elapsed.TotalSeconds, "s");

        info.PrimaryAudioStream.Should().NotBeNull();
        info.PrimaryVideoStream.Should().BeNull();
        watch.Elapsed.TotalSeconds.Should().BeLessThan(5);
    }

    private static async Task<ProxyState> WaitAsync(IProxyService service, MediaAsset asset, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;

        while (DateTime.UtcNow < deadline)
        {
            var state = service.GetStatus(asset).State;
            if (state is ProxyState.Ready or ProxyState.Failed) return state;

            await Task.Delay(100);
        }

        return ProxyState.Building;
    }
}