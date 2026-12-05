namespace MisClipEditor.Application.Abstractions
{
    public interface IMediaAnalyzer
    {
        Task<MediaInfo> AnalyzeAsync(string filePath, CancellationToken ct = default);
    }
}
