using MisClipEditor.Infrastructure;
using System.Diagnostics;

namespace MisClipEditor.Tests.Support;

internal static class FfmpegEnv
{
    public static readonly bool Available;

    static FfmpegEnv()
    {
        // MISCLIP_FFMPEG: папка з ffmpeg і ffprobe; без неї береться PATH
        FFmpegLocation.Apply(Environment.GetEnvironmentVariable("MISCLIP_FFMPEG"));

        try
        {
            using var process = Process.Start(new ProcessStartInfo(FFmpegLocation.Executable("ffmpeg"), "-version")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true
            });

            process?.StandardOutput.ReadToEnd();
            process?.WaitForExit(5000);
            Available = process is { ExitCode: 0 };
        }
        catch
        {
            Available = false;
        }
    }
}

public sealed class FfmpegFactAttribute : FactAttribute
{
    public FfmpegFactAttribute()
    {
        if (!FfmpegEnv.Available)
            Skip = "ffmpeg was not found. Set MISCLIP_FFMPEG to the folder with ffmpeg and ffprobe.";
    }
}

public sealed class FfmpegTheoryAttribute : TheoryAttribute
{
    public FfmpegTheoryAttribute()
    {
        if (!FfmpegEnv.Available)
            Skip = "ffmpeg was not found. Set MISCLIP_FFMPEG to the folder with ffmpeg and ffprobe.";
    }
}