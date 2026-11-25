using MisClipEditor.Application.Abstractions;
using MisClipEditor.Infrastructure.Preview;
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace MisClipEditor.Infrastructure.Media
{
    public sealed class FFmpegAudioExtractor : IAudioExtractor
    {
        private static readonly string Folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VideoEditor", "extracted-audio");

        public async Task<string> ExtractAsync(string videoPath, CancellationToken ct = default)
        {
            var info = new FileInfo(videoPath);
            if (!info.Exists)
                throw new FileNotFoundException("The video file was not found.", videoPath);

            var key = Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(
                $"{info.FullName.ToLowerInvariant()}|{info.Length}|{info.LastWriteTimeUtc.Ticks}")))[..16];

            var directory = Path.Combine(Folder, key);
            var target = Path.Combine(directory, SafeName(Path.GetFileNameWithoutExtension(videoPath)) + " (audio).mka");

            if (File.Exists(target) && new FileInfo(target).Length > 0)
                return target;

            Directory.CreateDirectory(directory);
            var temp = target + ".tmp";

            try
            {
                string[] args =
                [
                    "-hide_banner", "-loglevel", "error", "-nostdin", "-y",
                "-i", videoPath,
                "-vn", "-sn", "-dn", "-map", "0:a:0", "-c:a", "copy",
                "-f", "matroska", temp
                ];

                using var run = FFmpegRun.Start(args);
                using var kill = ct.Register(run.Kill);

                await run.WaitForExitAsync(CancellationToken.None);
                ct.ThrowIfCancellationRequested();

                if (run.ExitCode != 0)
                    throw new InvalidOperationException(run.Describe());

                File.Move(temp, target, overwrite: true);
            }
            finally
            {
                try { File.Delete(temp); } catch { }
            }

            return target;
        }

        private static string SafeName(string name)
        {
            var invalid = Path.GetInvalidFileNameChars();
            var cleaned = new string(name.Select(c => invalid.Contains(c) ? '_' : c).ToArray()).Trim();
            return cleaned.Length == 0 ? "Audio" : cleaned;
        }
    }
}
