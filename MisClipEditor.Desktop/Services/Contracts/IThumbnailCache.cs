using Avalonia.Media;
using MisClipEditor.Domain.Media;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.Services.Contracts
{
    public interface IThumbnailCache
    {
        Task<IImage?> GetAsync(MediaAsset asset);
    }
}
