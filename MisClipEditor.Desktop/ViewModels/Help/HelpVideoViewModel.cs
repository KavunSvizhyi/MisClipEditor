using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MisClipEditor.Application.Abstractions;
using MisClipEditor.Desktop.Formatting;
using MisClipEditor.Desktop.ViewModels.Workspace.Player;
using System.Diagnostics;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace MisClipEditor.Desktop.ViewModels.Help
{
    public sealed partial class HelpVideoViewModel(
    string path, IMediaAnalyzer analyzer, IVideoFrameStreamer streamer) : ViewModelBase, IDisposable
    {
        private const int MaxWidth = 800;
        private static readonly TimeSpan SeekDelay = TimeSpan.FromMilliseconds(40);

        private readonly FrameBitmapBuffer _buffer = new();

        private CancellationTokenSource? _cts;
        private Task<bool>? _loadTask;
        private bool _loaded;
        private bool _userPaused;
        private bool _syncing;  
        private bool _disposed;
        private int _width;
        private int _height;
        private double _fps = 25;

        [ObservableProperty]
        private IImage? _frame;

        [ObservableProperty]
        private bool _isPlaying;

        [ObservableProperty]
        private bool _isLoading = true;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(TimeText))]
        private double _position;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(TimeText))]
        private double _length = 1;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasError))]
        private string _error = string.Empty;

        [ObservableProperty]
        private bool _isScrubbing;

        public bool HasError => Error.Length > 0;

        public string TimeText =>
            $"{TimeFormat.Precise(TimeSpan.FromSeconds(Position))} / {TimeFormat.Precise(TimeSpan.FromSeconds(Length))}";

        public void Activate()
        {
            if (_disposed) return;

            _userPaused = false;
            _ = ActivateAsync();
        }

        public void Deactivate()
        {
            _cts?.Cancel();
            _cts = null;
            IsPlaying = false;
        }

        public void Dispose()
        {
            _disposed = true;
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;
        }

        private async Task ActivateAsync()
        {
            _loadTask ??= LoadAsync();
            if (!await _loadTask || _disposed) return;

            Start(TimeSpan.Zero, continuous: true, delay: false);
        }

        private async Task<bool> LoadAsync()
        {
            try
            {
                var info = await analyzer.AnalyzeAsync(path);
                if (info.Width <= 0 || info.Height <= 0)
                    throw new InvalidDataException("The file has no video stream.");

                _width = Math.Max(2, Math.Min(MaxWidth, info.Width) & ~1);
                _height = Math.Max(2, (int)Math.Round(_width * (double)info.Height / info.Width) & ~1);
                _fps = info.FrameRate > 0 ? Math.Min(info.FrameRate, 30) : 25;

                Length = Math.Max(0.1, info.Duration.TotalSeconds);
                _loaded = true;
                IsLoading = false;
                return true;
            }
            catch (Exception e)
            {
                IsLoading = false;
                Error = $"Could not open the video: {e.Message}";
                return false;
            }
        }

        [RelayCommand]
        private void TogglePlay()
        {
            if (!_loaded) return;

            if (IsPlaying)
            {
                _userPaused = true;
                _cts?.Cancel();
                IsPlaying = false;
                return;
            }

            _userPaused = false;
            Start(TimeSpan.FromSeconds(Position), continuous: true, delay: false);
        }

        partial void OnPositionChanged(double value)
        {
            if (_syncing || !_loaded) return;

            Start(TimeSpan.FromSeconds(value), continuous: !_userPaused && !IsScrubbing, delay: true);
        }

        partial void OnIsScrubbingChanged(bool value)
        {
            if (value || !_loaded || _userPaused) return;

            Start(TimeSpan.FromSeconds(Position), continuous: true, delay: false);
        }

        private void Start(TimeSpan from, bool continuous, bool delay)
        {
            _cts?.Cancel();

            var cts = _cts = new CancellationTokenSource();
            IsPlaying = continuous;

            _ = RunAsync(from, continuous, delay, cts);
        }

        private async Task RunAsync(TimeSpan from, bool continuous, bool delay, CancellationTokenSource cts)
        {
            var ct = cts.Token;

            try
            {
                if (delay) await Task.Delay(SeekDelay, ct);

                var start = from;

                while (true)
                {
                    var clock = Stopwatch.StartNew();
                    var got = 0;

                    await foreach (var frame in streamer.StreamAsync(
                                       path, start, _width, _height, _fps, continuous ? null : 1, ct))
                    {
                        if (continuous)
                        {
                            var wait = frame.Time - start - clock.Elapsed;
                            if (wait > TimeSpan.Zero) await Task.Delay(wait, ct);
                        }

                        Frame = _buffer.Write(frame);
                        ShowPosition(frame.Time);
                        got++;
                    }

                    if (!continuous) return;
                    if (got == 0 && start == TimeSpan.Zero) return;   

                    start = TimeSpan.Zero;   
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception e)
            {
                if (!ct.IsCancellationRequested)
                    Error = $"Could not play the video: {e.Message}";
            }
            finally
            {
                if (ReferenceEquals(_cts, cts) && !ct.IsCancellationRequested)
                    IsPlaying = false;
            }
        }

        private void ShowPosition(TimeSpan time)
        {
            if (IsScrubbing) return;

            _syncing = true;
            try
            {
                Position = Math.Min(time.TotalSeconds, Length);
            }
            finally
            {
                _syncing = false;
            }
        }
    }
}
