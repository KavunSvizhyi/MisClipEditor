using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Application.Abstractions
{
    public sealed record FFmpegCheckResult(bool Found, string Message);

    public interface IFFmpegToolchain
    {
        string? Folder { get; }

        void UseFolder(string? folder);

        Task<FFmpegCheckResult> CheckAsync(string? folder, CancellationToken ct = default);
    }
}
