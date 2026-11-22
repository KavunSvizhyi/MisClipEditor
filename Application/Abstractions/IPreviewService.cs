using MisClipEditor.Domain.Projects;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Application.Abstractions
{
    public sealed record PreviewLayers(PreviewFrame Background, PreviewFrame? Clip);
    public sealed record PreviewFrame(TimeSpan Time, int Width, int Height, byte[] Pixels)
    {
        public static PreviewFrame Black(TimeSpan time, int width, int height)
        {
            var pixels = new byte[width * height * 4];
            for (var i = 3; i < pixels.Length; i += 4)
                pixels[i] = byte.MaxValue;

            return new PreviewFrame(time, width, height, pixels);
        }
    }

    public interface IPreviewService
    {
        Task<PreviewFrame> RenderFrameAsync(
            VideoProject project, TimeSpan time, int width, CancellationToken ct = default);
        IAsyncEnumerable<PreviewFrame> PlayAsync(
            VideoProject project, TimeSpan from, int width, CancellationToken ct = default);
        Task<PreviewLayers> RenderLayersAsync(
            VideoProject project, TimeSpan time, Guid clipId, int width, CancellationToken ct = default);
    }
}
