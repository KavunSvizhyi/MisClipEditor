using MisClipEditor.Application.Abstractions;
using MisClipEditor.Application.Rendering;
using MisClipEditor.Infrastructure.Rendering;
using Moq;
using System.Diagnostics;

namespace MisClipEditor.Tests.Support;

internal sealed record ExportMeasurement(string Path, TimeSpan Elapsed, double PeakMemoryMb, double CpuSeconds, long FileBytes);

// Опитує процеси ffmpeg кожні 100 мс. Рахує всі ffmpeg на машині, тож інші кодування під час вимірювань вимкніть
internal sealed class ProcessMonitor : IDisposable
{
    private readonly CancellationTokenSource _cts = new();
    private readonly Task _loop;
    private readonly Dictionary<int, double> _cpuByProcess = [];
    private long _peakBytes;

    private ProcessMonitor() => _loop = Task.Run(PollAsync);

    public static ProcessMonitor Start() => new();

    private async Task PollAsync()
    {
        while (!_cts.IsCancellationRequested)
        {
            long total = 0;

            foreach (var process in Process.GetProcessesByName("ffmpeg"))
            {
                try
                {
                    total += process.WorkingSet64;
                    _cpuByProcess[process.Id] = Math.Max(
                        _cpuByProcess.GetValueOrDefault(process.Id), process.TotalProcessorTime.TotalSeconds);
                }
                catch
                {
                    // процес завершився між перевірками
                }
                finally
                {
                    process.Dispose();
                }
            }

            _peakBytes = Math.Max(_peakBytes, total);

            try { await Task.Delay(100, _cts.Token); }
            catch (OperationCanceledException) { }
        }
    }

    public (double PeakMb, double CpuSeconds) Stop()
    {
        _cts.Cancel();
        _loop.Wait();
        return (_peakBytes / 1048576.0, _cpuByProcess.Values.Sum());
    }

    public void Dispose() => _cts.Cancel();
}

internal static class ExportRunner
{
    public static ExportMeasurement Run(
        VideoProject project, RenderSettings settings, string outputPath, IObjectImageProvider? objects = null)
    {
        if (File.Exists(outputPath)) File.Delete(outputPath);

        var renderer = new FFMpegCoreVideoRenderer(new FFmpegFilterGraphBuilder(objects ?? Mock.Of<IObjectImageProvider>()));

        using var monitor = ProcessMonitor.Start();
        var watch = Stopwatch.StartNew();

        renderer.RenderAsync(new RenderRequest(project, outputPath, settings)).GetAwaiter().GetResult();

        watch.Stop();
        var (peak, cpu) = monitor.Stop();

        return new ExportMeasurement(outputPath, watch.Elapsed, peak, cpu, new FileInfo(outputPath).Length);
    }
}