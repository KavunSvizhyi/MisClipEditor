using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MisClipEditor.Application.Abstractions;
using MisClipEditor.Application.Projects;
using MisClipEditor.Desktop.Formatting;
using MisClipEditor.Desktop.Services;
using MisClipEditor.Desktop.Services.Contracts;
using MisClipEditor.Desktop.ViewModels.Workspace.Timeline;
using MisClipEditor.Domain.Projects;
using System.Diagnostics;

namespace MisClipEditor.Desktop.ViewModels.Workspace.Player
{
    public sealed partial class PlayerViewModel : ViewModelBase
    {
        private readonly ISettingsService _settings;
        private PreviewQuality _quality;

        private int StillWidth => _settings.Current.PreviewQuality.StillWidth();
        private int PlaybackWidth => _settings.Current.PreviewQuality.PlaybackWidth();

        private static readonly TimeSpan ClockInterval = TimeSpan.FromMilliseconds(33);

        private static readonly TimeSpan LateThreshold = TimeSpan.FromMilliseconds(80);

        private static readonly TimeSpan MaxFrameGap = TimeSpan.FromMilliseconds(100);

        private readonly TimelineViewModel _timeline;
        private readonly ProjectSession _session;
        private readonly IPreviewService _preview;
        private readonly IAudioPreviewService _audio;
        private readonly FrameBitmapBuffer _buffer = new();

        private CancellationTokenSource? _playCts;    
        private CancellationTokenSource? _liveCts;   
        private bool _movingPlayhead;              
        private bool _frameBusy;                     
        private bool _framePending;                
        private bool _interacting;              

        public PlayerViewModel(
            TimelineViewModel timeline, ProjectSession session, IPreviewService preview,
            IAudioPreviewService audio, ClipTransformViewModel transform, ISettingsService settings)
        {
            _timeline = timeline;
            _session = session;
            _preview = preview;
            _audio = audio;
            Transform = transform;
            _settings = settings;
            _quality = settings.Current.PreviewQuality;

            _settings.Changed += () =>
            {
                if (_quality == _settings.Current.PreviewQuality) return;

                _quality = _settings.Current.PreviewQuality;
                RequestFrame();
            };

            _timeline.PropertyChanged += (_, e) =>
            {
                switch (e.PropertyName)
                {
                    case nameof(TimelineViewModel.Playhead): OnPlayheadChanged(); break;
                    case nameof(TimelineViewModel.Duration): RefreshAvailability(); break;
                }
            };
            _timeline.Synced += OnSynced;
        }

        public ClipTransformViewModel Transform { get; }

        [ObservableProperty]
        private IImage? _frame;

        [ObservableProperty]
        private bool _isPlaying;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasMessage))]
        private string _message = string.Empty;

        [ObservableProperty]
        private bool _isSoundMuted;

        [ObservableProperty]
        private IImage? _liveBackground;

        [ObservableProperty]
        private IImage? _liveClip;

        public bool HasMessage => Message.Length > 0;
        public bool HasContent => _timeline.Duration > TimeSpan.Zero;

        public bool ShowOverlay => HasContent && !IsPlaying;

        public string TimeText =>
            $"{TimeFormat.Precise(_timeline.Playhead)} / {TimeFormat.Precise(_timeline.Duration)}";

        private TimeSpan FrameStep =>
            TimeSpan.FromSeconds(1.0 / Math.Max(1, _session.Current?.Settings.FrameRate ?? 30));

        partial void OnIsPlayingChanged(bool value) => OnPropertyChanged(nameof(ShowOverlay));

        private bool CanControl() => HasContent;

        [RelayCommand(CanExecute = nameof(CanControl))]
        private void TogglePlay()
        {
            if (IsPlaying) Stop();
            else _ = PlayAsync();
        }

        [RelayCommand(CanExecute = nameof(CanControl))]
        private void StepBack() => Seek(_timeline.Playhead - FrameStep);

        [RelayCommand(CanExecute = nameof(CanControl))]
        private void StepForward() => Seek(_timeline.Playhead + FrameStep);

        [RelayCommand(CanExecute = nameof(CanControl))]
        private void GoToStart() => Seek(TimeSpan.Zero);

        [RelayCommand(CanExecute = nameof(CanControl))]
        private void GoToEnd() => Seek(_timeline.Duration);

        [RelayCommand]
        private void ToggleSound() => IsSoundMuted = !IsSoundMuted;

        partial void OnIsSoundMutedChanged(bool value)
        {
            if (IsPlaying) _ = PlayAsync();
        }

        private void Seek(TimeSpan position)
        {
            Stop();

            var limit = _timeline.Duration;
            _timeline.Playhead = position < TimeSpan.Zero ? TimeSpan.Zero : position > limit ? limit : position;
        }

        private void OnPlayheadChanged()
        {
            OnPropertyChanged(nameof(TimeText));
            if (_movingPlayhead) return;  

            if (IsPlaying) _ = PlayAsync();
            else RequestFrame();
        }

        private void OnSynced()
        {
            RefreshAvailability();

            if (IsPlaying)
            {
                Stop();
                return;
            }

            if (_interacting && LiveBackground is not null) return;

            RequestFrame();
        }

        private void RefreshAvailability()
        {
            OnPropertyChanged(nameof(HasContent));
            OnPropertyChanged(nameof(ShowOverlay));
            OnPropertyChanged(nameof(TimeText));
            TogglePlayCommand.NotifyCanExecuteChanged();
            StepBackCommand.NotifyCanExecuteChanged();
            StepForwardCommand.NotifyCanExecuteChanged();
            GoToStartCommand.NotifyCanExecuteChanged();
            GoToEndCommand.NotifyCanExecuteChanged();
        }

        private void RequestFrame()
        {
            if (IsPlaying) return;

            _framePending = true;
            if (!_frameBusy) _ = FrameLoopAsync();
        }

        private async Task FrameLoopAsync()
        {
            _frameBusy = true;
            try
            {
                while (_framePending)
                {
                    _framePending = false;
                    if (IsPlaying) return;

                    if (_session.Current is not { } project)
                    {
                        Frame = null;
                        Message = string.Empty;
                        ClearLive();
                        return;
                    }

                    try
                    {
                        var frame = await _preview.RenderFrameAsync(project, _timeline.Playhead, StillWidth);

                        if (IsPlaying || !ReferenceEquals(_session.Current, project)) continue;

                        Frame = _buffer.Write(frame);
                        Message = string.Empty;

                        if (!_interacting) ClearLive();
                    }
                    catch (Exception e)
                    {
                        Message = $"Could not display frame: {e.Message}";
                    }
                }
            }
            finally
            {
                _frameBusy = false;
            }
        }

        public async Task BeginLiveAsync()
        {
            _interacting = true;

            if (IsPlaying
                || _session.Current is not { } project
                || _timeline.SelectedClip is not { IsVideo: true } clip)
                return;

            _liveCts?.Cancel();
            var cts = _liveCts = new CancellationTokenSource();

            try
            {
                var layers = await _preview.RenderLayersAsync(
                    project, _timeline.Playhead, clip.Id, StillWidth, cts.Token);

                if (cts.IsCancellationRequested || !_interacting) return;

                LiveClip = layers.Clip is null ? null : FrameBitmapBuffer.Create(layers.Clip, hasAlpha: true);
                LiveBackground = FrameBitmapBuffer.Create(layers.Background, hasAlpha: false);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception e)
            {
                Trace.WriteLine($"Could not prepare preview layers: {e.Message}");
            }
        }

        public void EndLive()
        {
            _interacting = false;

            _liveCts?.Cancel();
            _liveCts = null;

            RequestFrame();
        }

        private void ClearLive()
        {
            LiveClip = null;
            LiveBackground = null;
        }

        private async Task PlayAsync()
        {
            if (_session.Current is not { } project || !HasContent) return;

            _interacting = false;
            _liveCts?.Cancel();
            ClearLive();

            var previous = _playCts;
            var cts = _playCts = new CancellationTokenSource();
            previous?.Cancel();

            var end = _timeline.Duration;
            var from = _timeline.Playhead >= end ? TimeSpan.Zero : _timeline.Playhead;

            Message = string.Empty;
            IsPlaying = true;
            SetPlayhead(from);

            var audioStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var clock = new Stopwatch();
            var clockReady = StartClockAsync(audioStarted.Task, clock, cts.Token);

            try
            {
                await Task.WhenAll(
                    PlayAudioAsync(project, from, audioStarted, cts.Token),
                    ShowFramesAsync(project, from, clock, clockReady, cts),
                    RunClockAsync(from, end, clock, clockReady, cts));
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                if (!cts.IsCancellationRequested)
                    Message = $"Could not play: {e.Message}";
            }
            finally
            {
                if (ReferenceEquals(_playCts, cts))
                {
                    _playCts = null;
                    IsPlaying = false;
                    RequestFrame();
                }

                cts.Dispose();
            }
        }

        private static async Task StartClockAsync(Task audioStarted, Stopwatch clock, CancellationToken ct)
        {
            await audioStarted.WaitAsync(ct);
            clock.Start();
        }

        private async Task PlayAudioAsync(
            VideoProject project, TimeSpan from, TaskCompletionSource started, CancellationToken ct)
        {
            try
            {
                if (IsSoundMuted) return;

                await _audio.PlayAsync(project, from, () => started.TrySetResult(), ct);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception e)
            {
                if (!ct.IsCancellationRequested)
                    Message = $"Could not play audio: {e.Message}";
            }
            finally
            {
                started.TrySetResult(); 
            }
        }

        private async Task ShowFramesAsync(
            VideoProject project, TimeSpan from, Stopwatch clock, Task clockReady, CancellationTokenSource cts)
        {
            var lastShown = TimeSpan.FromSeconds(-1);   

            try
            {
                await foreach (var frame in _preview.PlayAsync(project, from, PlaybackWidth, cts.Token))
                {
                    await clockReady; 

                    var wait = frame.Time - from - clock.Elapsed;
                    if (wait > TimeSpan.Zero)
                    {
                        await Task.Delay(wait, cts.Token);
                    }
                    else if (-wait > LateThreshold && clock.Elapsed - lastShown < MaxFrameGap)
                    {
                        continue;
                    }

                    Frame = _buffer.Write(frame);
                    lastShown = clock.Elapsed;
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception e)
            {
                if (cts.IsCancellationRequested) return;

                Message = $"Could not play: {e.Message}";
                cts.Cancel();
            }
        }

        private async Task RunClockAsync(
            TimeSpan from, TimeSpan end, Stopwatch clock, Task clockReady, CancellationTokenSource cts)
        {
            try
            {
                await clockReady;

                using var timer = new PeriodicTimer(ClockInterval);

                while (await timer.WaitForNextTickAsync(cts.Token))
                {
                    var position = from + clock.Elapsed;
                    if (position >= end)
                    {
                        SetPlayhead(end);
                        cts.Cancel();
                        return;
                    }

                    SetPlayhead(position);
                }
            }
            catch (OperationCanceledException)
            {
            }
        }

        private void Stop()
        {
            if (_playCts is not { } cts) return;

            _playCts = null;
            IsPlaying = false;
            cts.Cancel();   
            RequestFrame();
        }

        private void SetPlayhead(TimeSpan position)
        {
            _movingPlayhead = true;
            try
            {
                _timeline.Playhead = position;
            }
            finally
            {
                _movingPlayhead = false;
            }
        }
    }
}
