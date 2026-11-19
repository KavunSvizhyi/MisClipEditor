using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using FFMpegCore;

namespace MisClipEditor.Infrastructure.Preview
{
    internal sealed class FFmpegRun : IDisposable
    {
        private const int MaxErrorLength = 1500;

        private readonly Process _process;
        private readonly StringBuilder _errors = new();

        private FFmpegRun(Process process) => _process = process;

        public Stream Output => _process.StandardOutput.BaseStream;
        public int ExitCode => _process.ExitCode;

        public static FFmpegRun Start(IEnumerable<string> arguments)
        {
            var info = new ProcessStartInfo(Executable())
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            foreach (var argument in arguments)
                info.ArgumentList.Add(argument); 

            var process = new Process { StartInfo = info };
            var run = new FFmpegRun(process);
            process.ErrorDataReceived += (_, e) => run.AppendError(e.Data);

            try
            {
                process.Start();
            }
            catch (Win32Exception e)
            {
                process.Dispose();
                throw new FileNotFoundException(
                    "Не вдалося запустити ffmpeg. Покладіть ffmpeg.exe у папку ffmpeg поруч із застосунком " +
                    "або додайте його в PATH.", e);
            }

            process.BeginErrorReadLine(); 
            return run;
        }

        public async Task<bool> ReadFrameAsync(byte[] buffer, CancellationToken ct)
        {
            var read = 0;
            while (read < buffer.Length)
            {
                var count = await Output.ReadAsync(buffer.AsMemory(read), ct);
                if (count == 0) return false;
                read += count;
            }

            return true;
        }

        public Task WaitForExitAsync(CancellationToken ct) => _process.WaitForExitAsync(ct);

        public string Describe()
        {
            string text;
            lock (_errors) text = _errors.ToString().Trim();

            if (text.Length == 0)
                return $"FFmpeg завершився з кодом {ExitCode}.";

            return text.Length > MaxErrorLength ? "…" + text[^MaxErrorLength..] : text;
        }

        public void Kill()
        {
            try
            {
                if (!_process.HasExited) _process.Kill(entireProcessTree: true);
            }
            catch
            {
            }
        }

        public void Dispose()
        {
            Kill();
            _process.Dispose();
        }

        private void AppendError(string? line)
        {
            if (line is null) return;
            lock (_errors) _errors.AppendLine(line);
        }

        private static string Executable()
        {
            var folder = GlobalFFOptions.Current.BinaryFolder;
            var name = OperatingSystem.IsWindows() ? "ffmpeg.exe" : "ffmpeg";
            return string.IsNullOrWhiteSpace(folder) ? name : Path.Combine(folder, name);
        }
    }
}
