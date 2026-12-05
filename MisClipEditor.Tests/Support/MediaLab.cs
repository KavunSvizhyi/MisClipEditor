using MisClipEditor.Infrastructure.Media;
using System.Globalization;

namespace MisClipEditor.Tests.Support;

public sealed class MediaLab : IDisposable
{
    public string Folder { get; } = Path.Combine(Path.GetTempPath(), "misclip_lab_" + Guid.NewGuid().ToString("N"));

    public MediaLab() => Directory.CreateDirectory(Folder);

    public string Video(int width, int height, double seconds, int fps = 30, bool audio = true)
    {
        var name = $"v_{width}x{height}_{seconds.ToString(CultureInfo.InvariantCulture)}_{fps}_{(audio ? "a" : "n")}.mp4";
        var path = Path.Combine(Folder, name);
        if (File.Exists(path)) return path;

        var duration = seconds.ToString(CultureInfo.InvariantCulture);
        var args = new List<string>
        {
            "-hide_banner", "-loglevel", "error", "-y",
            "-f", "lavfi", "-i", $"testsrc2=size={width}x{height}:rate={fps}:duration={duration}"
        };

        if (audio)
            args.AddRange(["-f", "lavfi", "-i", $"sine=frequency=440:sample_rate=48000:duration={duration}"]);

        // Ключовий кадр щосекунди: перемотування в джерелі не залежить від довжини GOP
        args.AddRange(["-c:v", "libx264", "-preset", "ultrafast", "-pix_fmt", "yuv420p", "-g", fps.ToString(CultureInfo.InvariantCulture)]);

        if (audio) args.AddRange(["-c:a", "aac"]);

        args.Add(path);
        Ffmpeg.Run(args);
        return path;
    }

    public string Png(int width, int height)
    {
        var path = Path.Combine(Folder, $"obj_{width}x{height}.png");
        if (File.Exists(path)) return path;

        Ffmpeg.Run(["-hide_banner", "-loglevel", "error", "-y", "-f", "lavfi", "-i",
            $"color=c=orange:s={width}x{height}", "-frames:v", "1", path]);
        return path;
    }

    public MediaAsset Asset(string path)
    {
        var info = new FFMpegCoreMediaAnalyzer().AnalyzeAsync(path).GetAwaiter().GetResult();
        return new MediaAsset(path, info.Kind, info.Duration, info.Width, info.Height, info.FrameRate, info.HasAudio);
    }

    public void Dispose()
    {
        try { Directory.Delete(Folder, recursive: true); } catch { /* файл може бути зайнятий */ }
    }
}

internal static class LabProjects
{
    public static VideoProject Single(MediaAsset asset, double seconds)
    {
        var project = new VideoProject("Lab", new ProjectSettings(1920, 1080, 30));
        var imported = project.ImportAsset(asset);
        var track = project.Timeline.Tracks.First(t => t.Kind == TrackKind.Video);

        project.AddClip(track.Id, imported.Id, S(0), S(0), S(seconds));
        return project;
    }
}