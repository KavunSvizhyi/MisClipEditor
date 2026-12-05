using FFMpegCore;
using MisClipEditor.Infrastructure;
using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;

namespace MisClipEditor.Tests.Support;

internal static class Ffmpeg
{
    // Повертає stderr: там FFmpeg друкує статистику (ssim, psnr)
    public static string Run(IEnumerable<string> arguments, int timeoutMs = 300_000)
    {
        var info = new ProcessStartInfo(FFmpegLocation.Executable("ffmpeg"))
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardError = true,
            RedirectStandardOutput = true
        };

        foreach (var argument in arguments)
            info.ArgumentList.Add(argument);

        using var process = Process.Start(info)!;
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();

        if (!process.WaitForExit(timeoutMs))
        {
            process.Kill(entireProcessTree: true);
            throw new TimeoutException("ffmpeg did not finish in time.");
        }

        Task.WaitAll(stdout, stderr);
        if (process.ExitCode != 0)
            throw new InvalidOperationException(stderr.Result);

        return stderr.Result;
    }

    public static TimeSpan Duration(string path) => FFProbe.Analyse(path).Duration;

    public static (double Ssim, double Psnr) Quality(string exported, string reference)
    {
        var log = Run(
        [
            "-hide_banner", "-i", exported, "-i", reference,
            "-lavfi", "[0:v]split[a1][a2];[1:v]split[b1][b2];[a1][b1]ssim;[a2][b2]psnr",
            "-f", "null", "-"
        ]);

        var ssim = double.Parse(Regex.Match(log, @"SSIM .*All:([0-9.]+)").Groups[1].Value, CultureInfo.InvariantCulture);

        var psnrText = Regex.Match(log, @"PSNR .*average:([0-9.]+|inf)").Groups[1].Value;
        var psnr = psnrText == "inf" ? 100 : double.Parse(psnrText, CultureInfo.InvariantCulture);

        return (ssim, psnr);
    }
}