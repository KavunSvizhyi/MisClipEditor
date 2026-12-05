using MisClipEditor.Domain.Projects;

namespace MisClipEditor.Application.Rendering
{
    public enum OutputFormat { Mp4, Mkv, WebM }

    public static class ExportMetadata
    {
        public const string Author = "MisClip Editor";
    }

    public sealed record RenderSettings(
        OutputFormat Format = OutputFormat.Mp4,
        int Width = 1920,
        int Height = 1080,
        double FrameRate = 30,
        int Crf = 23);

    public sealed record RenderRequest(VideoProject Project, string OutputPath, RenderSettings Settings);

    public sealed record RenderProgress(double Percent, TimeSpan Processed);
}
