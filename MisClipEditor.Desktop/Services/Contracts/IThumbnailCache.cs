using Avalonia.Media;
using MisClipEditor.Domain.Media;

namespace MisClipEditor.Desktop.Services.Contracts
{
    public interface IThumbnailCache
    {
        Task<IImage?> GetAsync(MediaAsset asset);
    }
}
