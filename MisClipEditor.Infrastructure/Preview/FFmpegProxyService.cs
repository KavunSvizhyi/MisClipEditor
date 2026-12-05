using MisClipEditor.Application.Abstractions;
using MisClipEditor.Domain.Media;
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Channels;

namespace MisClipEditor.Infrastructure.Preview
{
    public sealed class FFmpegProxyService : IProxyService, IDisposable
    {
        private const int MaxSide = 960;
        private const int Crf = 26;
        private const int KeyframeInterval = 12;

        private const string Profile = "h264-960-crf26-g12-v1";

        private const long HeavyPixels = 2_300_000;

        private static readonly TimeSpan MaxAge = TimeSpan.FromDays(30);

        private static readonly StringComparer PathComparer =
            OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

        private sealed class Entry(string sourcePath, string proxyPath, TimeSpan duration, bool heavy)
        {
            public string SourcePath { get; } = sourcePath;
            public string ProxyPath { get; } = proxyPath;
            public TimeSpan Duration { get; } = duration;
            public bool Heavy { get; } = heavy;

            public ProxyState State { get; set; }
            public double Percent { get; set; }
            public string? Error { get; set; }
            public CancellationTokenSource? Cts { get; set; }
        }

        private readonly object _gate = new();
        private readonly Dictionary<string, Entry> _entries = new(PathComparer);
        private readonly Channel<Entry> _queue = Channel.CreateUnbounded<Entry>();
        private readonly CancellationTokenSource _lifetime = new();
        private int _disposed;
        private readonly string _folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VideoEditor", "proxies");

        private ProxyMode _mode = ProxyMode.Off;
        private Entry? _current;

        public FFmpegProxyService()
        {
            _ = Task.Run(CleanOldFiles, _lifetime.Token);
            _ = Task.Run(() => WorkerAsync(_lifetime.Token), _lifetime.Token);
        }

        public event Action<string, ProxyState>? StatusChanged;

        public ProxyMode Mode
        {
            get { lock (_gate) return _mode; }
            set
            {
                lock (_gate)
                {
                    if (_mode == value) return;
                    _mode = value;

                    if (_current is { } current && !Allowed(current.Heavy))
                        current.Cts?.Cancel();
                }

                StatusChanged?.Invoke(string.Empty, ProxyState.None);
            }
        }

        public string? Resolve(MediaAsset asset)
        {
            if (!Wants(asset) || !TryFullPath(asset.FilePath, out var key)) return null;

            lock (_gate)
            {
                if (_entries.TryGetValue(key, out var entry)
                    && entry.State == ProxyState.Ready
                    && File.Exists(entry.ProxyPath))
                    return entry.ProxyPath;
            }

            return null;
        }

        public ProxyStatus GetStatus(MediaAsset asset)
        {
            if (!Wants(asset) || !TryFullPath(asset.FilePath, out var key))
                return new ProxyStatus(ProxyState.None);

            lock (_gate)
            {
                return _entries.TryGetValue(key, out var entry)
                    ? new ProxyStatus(entry.State, entry.Percent, entry.Error)
                    : new ProxyStatus(ProxyState.None);
            }
        }

        public void Ensure(MediaAsset asset)
        {
            if (asset.Kind != MediaKind.Video || asset.Width <= 0 || asset.Height <= 0) return;
            if (!TryFullPath(asset.FilePath, out var key)) return;

            var heavy = IsHeavy(asset);

            lock (_gate)
            {
                if (!Allowed(heavy)) return;
                if (_entries.TryGetValue(key, out var existing) && existing.State != ProxyState.None) return;
            }

            FileInfo info;
            try
            {
                info = new FileInfo(key);
                if (!info.Exists) return;
            }
            catch
            {
                return;
            }

            var proxyPath = Path.Combine(_folder, CacheName(key, info));
            var ready = File.Exists(proxyPath);
            var entry = new Entry(key, proxyPath, asset.Duration, heavy);

            lock (_gate)
            {
                if (_entries.TryGetValue(key, out var existing) && existing.State != ProxyState.None) return;

                entry.State = ready ? ProxyState.Ready : ProxyState.Queued;
                entry.Percent = ready ? 100 : 0;
                _entries[key] = entry;
            }

            if (ready)
            {
                try { File.SetLastWriteTimeUtc(proxyPath, DateTime.UtcNow); } catch { }
            }
            else
            {
                _queue.Writer.TryWrite(entry);
            }

            StatusChanged?.Invoke(key, entry.State);
        }

        public void Retry(MediaAsset asset)
        {
            if (TryFullPath(asset.FilePath, out var key))
            {
                lock (_gate)
                {
                    if (_entries.TryGetValue(key, out var entry) && entry.State == ProxyState.Failed)
                        _entries.Remove(key);
                }
            }

            Ensure(asset);
        }

        public long GetCacheSize()
        {
            long total = 0;

            try
            {
                if (!Directory.Exists(_folder)) return 0;

                foreach (var file in Directory.EnumerateFiles(_folder))
                {
                    try { total += new FileInfo(file).Length; } catch { }
                }
            }
            catch
            {
                
            }

            return total;
        }

        public void ClearCache()
        {
            lock (_gate)
            {
                _current?.Cts?.Cancel();

                foreach (var entry in _entries.Values)
                    entry.State = ProxyState.None;

                _entries.Clear();
            }

            try
            {
                if (Directory.Exists(_folder))
                {
                    foreach (var file in Directory.EnumerateFiles(_folder))
                        TryDelete(file);
                }
            }
            catch
            {
                
            }

            StatusChanged?.Invoke(string.Empty, ProxyState.None);
        }


        private bool Allowed(bool heavy) => _mode switch
        {
            ProxyMode.All => true,
            ProxyMode.Auto => heavy,
            _ => false
        };

        private static bool IsHeavy(MediaAsset asset) => (long)asset.Width * asset.Height > HeavyPixels;

        private bool Wants(MediaAsset asset)
        {
            if (asset.Kind != MediaKind.Video || asset.Width <= 0 || asset.Height <= 0) return false;

            lock (_gate) return Allowed(IsHeavy(asset));
        }

        private async Task WorkerAsync(CancellationToken lifetime)
        {
            try
            {
                await foreach (var entry in _queue.Reader.ReadAllAsync(lifetime))
                {
                    CancellationToken token = default;
                    var skip = false;

                    lock (_gate)
                    {
                        if (entry.State != ProxyState.Queued) continue;  

                        if (!Allowed(entry.Heavy))
                        {
                            entry.State = ProxyState.None; 
                            skip = true;
                        }
                        else
                        {
                            entry.State = ProxyState.Building;
                            entry.Cts = CancellationTokenSource.CreateLinkedTokenSource(lifetime);
                            token = entry.Cts.Token;
                            _current = entry;
                        }
                    }

                    Raise(entry);
                    if (skip) continue;

                    await BuildAsync(entry, token);
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception e)
            {
                Trace.WriteLine($"Proxy queue failed: {e}");
            }
        }

        private async Task BuildAsync(Entry entry, CancellationToken ct)
        {
            var temp = entry.ProxyPath + ".tmp.mp4";
            ProxyState result;
            string? error = null;

            try
            {
                Directory.CreateDirectory(_folder);
                await EncodeAsync(entry, temp, ct);
                File.Move(temp, entry.ProxyPath, overwrite: true);
                result = ProxyState.Ready;
            }
            catch (OperationCanceledException)
            {
                result = ProxyState.None;
            }
            catch (Exception e)
            {
                Trace.WriteLine($"Could not create proxy for {entry.SourcePath}: {e.Message}");
                result = ProxyState.Failed;
                error = e.Message;
            }

            TryDelete(temp);

            lock (_gate)
            {
                entry.State = result;
                entry.Percent = result == ProxyState.Ready ? 100 : 0;
                entry.Error = error;

                entry.Cts?.Dispose();
                entry.Cts = null;

                if (ReferenceEquals(_current, entry)) _current = null;
            }

            Raise(entry);
        }

        private async Task EncodeAsync(Entry entry, string output, CancellationToken ct)
        {
            var scale = $"scale='min(iw,{MaxSide})':'min(ih,{MaxSide})'" +
                        ":force_original_aspect_ratio=decrease:force_divisible_by=2";

            var args = new List<string>
            {
                "-hide_banner", "-loglevel", "error", "-nostdin", "-y",
                "-i", entry.SourcePath,
                "-map", "0:v:0", "-an", "-sn", "-dn",
                "-vf", scale,
                "-c:v", "libx264", "-preset", "veryfast", "-crf", Crf.ToString(CultureInfo.InvariantCulture),
                "-g", KeyframeInterval.ToString(CultureInfo.InvariantCulture), "-bf", "0",
                "-pix_fmt", "yuv420p",
                "-threads", Math.Max(1, Environment.ProcessorCount / 2).ToString(CultureInfo.InvariantCulture),
                "-movflags", "+faststart",
                "-progress", "pipe:1", "-nostats",
                "-f", "mp4", output
            };

            using var run = FFmpegRun.Start(args);
            run.SetLowPriority();

            using var kill = ct.Register(run.Kill);
            using var reader = new StreamReader(run.Output);

            var total = Math.Max(entry.Duration.TotalSeconds, 0.001);
            var lastWhole = -1;

            while (await reader.ReadLineAsync() is { } line)
            {
                if (!line.StartsWith("out_time_us=", StringComparison.Ordinal)) continue;
                if (!long.TryParse(line.AsSpan("out_time_us=".Length), NumberStyles.Integer,
                        CultureInfo.InvariantCulture, out var micros) || micros < 0)
                    continue;

                var percent = Math.Clamp(micros / 1_000_000.0 / total * 100, 0, 99);
                if ((int)percent == lastWhole) continue; 
                lastWhole = (int)percent;

                lock (_gate) entry.Percent = percent;
                Raise(entry);
            }

            ct.ThrowIfCancellationRequested();

            await run.WaitForExitAsync(CancellationToken.None);
            if (run.ExitCode != 0)
                throw new InvalidOperationException(run.Describe());

            if (!File.Exists(output) || new FileInfo(output).Length == 0)
                throw new InvalidOperationException("FFmpeg did not create the proxy file.");
        }

        private void Raise(Entry entry) => StatusChanged?.Invoke(entry.SourcePath, entry.State);

        private static bool TryFullPath(string path, out string full)
        {
            try
            {
                full = Path.GetFullPath(path);
                return true;
            }
            catch
            {
                full = string.Empty;
                return false;
            }
        }

        private static string CacheName(string fullPath, FileInfo info)
        {
            var path = OperatingSystem.IsWindows() ? fullPath.ToLowerInvariant() : fullPath;
            var text = $"{path}|{info.Length}|{info.LastWriteTimeUtc.Ticks}|{Profile}";

            return Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(text)))[..24] + ".mp4";
        }

        private void CleanOldFiles()
        {
            try
            {
                if (!Directory.Exists(_folder)) return;

                foreach (var file in Directory.EnumerateFiles(_folder))
                {
                    try
                    {
                        var leftover = file.EndsWith(".tmp.mp4", StringComparison.OrdinalIgnoreCase);
                        if (leftover || File.GetLastWriteTimeUtc(file) < DateTime.UtcNow - MaxAge)
                            File.Delete(file);
                    }
                    catch
                    {
                        
                    }
                }
            }
            catch
            {
                
            }
        }

        private static void TryDelete(string path)
        {
            try { File.Delete(path); } catch { }
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0) return;

            try
            {
                _lifetime.Cancel();
            }
            finally
            {
                _queue.Writer.TryComplete();
                _lifetime.Dispose();
            }
        }
    }
}
