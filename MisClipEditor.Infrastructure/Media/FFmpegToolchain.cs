using MisClipEditor.Application.Abstractions;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Text;

namespace MisClipEditor.Infrastructure.Media
{
    public sealed class FFmpegToolchain : IFFmpegToolchain
    {
        private static readonly string[] Tools = ["ffmpeg", "ffprobe"];

        public string? Folder => FFmpegLocation.Folder;

        public void UseFolder(string? folder) => FFmpegLocation.Apply(folder);

        public async Task<FFmpegCheckResult> CheckAsync(string? folder, CancellationToken ct = default)
        {
            if (!string.IsNullOrWhiteSpace(folder) && !Directory.Exists(folder))
                return new FFmpegCheckResult(false, "Папку не знайдено.");

            var versions = new List<string>();

            foreach (var tool in Tools)
            {
                var exe = FFmpegLocation.Executable(tool, folder);

                if (!string.IsNullOrWhiteSpace(folder) && !File.Exists(exe))
                    return new FFmpegCheckResult(false, $"У папці немає {Path.GetFileName(exe)}.");

                var version = await ReadVersionAsync(exe, ct);
                if (version is null)
                {
                    return new FFmpegCheckResult(false, string.IsNullOrWhiteSpace(folder)
                        ? $"{tool} не знайдено в системному PATH або він не запускається."
                        : $"{tool} не запускається.");
                }

                versions.Add($"{tool} {version}");
            }

            return new FFmpegCheckResult(true, string.Join(" · ", versions));
        }

        private static async Task<string?> ReadVersionAsync(string exe, CancellationToken ct)
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(5));

            Process? process = null;
            try
            {
                process = Process.Start(new ProcessStartInfo(exe, "-version")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true
                });
                if (process is null) return null;

                var line = await process.StandardOutput.ReadLineAsync(timeout.Token);
                await process.WaitForExitAsync(timeout.Token);

                if (process.ExitCode != 0 || line is null) return null;

                var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                var index = Array.IndexOf(parts, "version");
                return index >= 0 && index + 1 < parts.Length ? parts[index + 1] : "(версію не визначено)";
            }
            catch (Win32Exception)
            {
                return null;   
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                return null;   
            }
            finally
            {
                if (process is not null)
                {
                    try { if (!process.HasExited) process.Kill(entireProcessTree: true); } catch { }
                    process.Dispose();
                }
            }
        }
    }
}
