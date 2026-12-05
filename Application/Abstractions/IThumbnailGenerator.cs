namespace MisClipEditor.Application.Abstractions
{
    public interface IThumbnailGenerator
    {
        Task<byte[]> GenerateAsync(string filePath, TimeSpan at, int width, CancellationToken ct = default);
    }
}
