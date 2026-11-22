using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MisClipEditor.Application.Projects;
using MisClipEditor.Application.Rendering;
using MisClipEditor.Application.Services;
using MisClipEditor.Desktop.Formatting;
using MisClipEditor.Desktop.Services;
using MisClipEditor.Desktop.Services.Contracts;
using MisClipEditor.Domain.Projects;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Text;

namespace MisClipEditor.Desktop.ViewModels.Export
{
    public sealed partial class ExportViewModel : ViewModelBase
    {
        private const int MaxErrorLength = 1500;

        private static readonly FormatOption[] AllFormats =
        [
            new(OutputFormat.Mp4, "MP4 (H.264)", "mp4"),
            new(OutputFormat.Mkv, "MKV (H.264)", "mkv"),
            new(OutputFormat.WebM, "WebM (VP9, slower)", "webm")
        ];

        private static readonly QualityOption[] AllQualities =
        [
            new("High (CRF 18)", 18),
            new("Standard (CRF 23)", 23),
            new("Smaller file (CRF 28)", 28)
        ];

        private readonly ProjectService _projects;
        private readonly IFilePickerService _files;
        private readonly IShellService _shell;
        private readonly Stopwatch _stopwatch = new();

        private CancellationTokenSource? _cts;
        private string? _lastOutputPath;
        private readonly ISettingsService _settings;
        private readonly ProjectSession _session;

        public ExportViewModel(
            ProjectService projects, 
            ProjectSession session, 
            IFilePickerService files, 
            IShellService shell,
            ISettingsService settings)
        {
            _projects = projects;
            _files = files;
            _shell = shell;
            _settings = settings;
            _session = session;

            var project = session.Require();
            Summary = $"{project.Name} · {TimeFormat.Short(project.Timeline.Duration)}";

            Formats = AllFormats;
            Qualities = AllQualities;
            Resolutions = BuildResolutions(project.Settings);
            FrameRates = new[] { 24d, 25, 30, 50, 60 }
                .Append(project.Settings.FrameRate)
                .Distinct()
                .Order()
                .Select(v => new FrameRateOption(v))
                .ToList();

            SelectedResolution = Resolutions[0];
            SelectedFrameRate = FrameRates.First(f => Math.Abs(f.Value - project.Settings.FrameRate) < 1e-9);
            SelectedQuality = Qualities[1];

            var fileName = $"{SafeFileName(project.Name)}.{SelectedFormat.Extension}";
            OutputPath = UniquePath(Path.Combine(DefaultFolder(session, settings.Current), fileName));
        }

        public event Action? Finished;

        public string Summary { get; }
        public IReadOnlyList<FormatOption> Formats { get; }
        public IReadOnlyList<ResolutionOption> Resolutions { get; }
        public IReadOnlyList<FrameRateOption> FrameRates { get; }
        public IReadOnlyList<QualityOption> Qualities { get; }

        [ObservableProperty]
        private FormatOption _selectedFormat = AllFormats[0];

        [ObservableProperty]
        private ResolutionOption _selectedResolution = null!;

        [ObservableProperty]
        private FrameRateOption _selectedFrameRate = null!;

        [ObservableProperty]
        private QualityOption _selectedQuality = null!;

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(StartCommand))]
        private string _outputPath = string.Empty;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsRendering))]
        [NotifyPropertyChangedFor(nameof(IsSucceeded))]
        [NotifyPropertyChangedFor(nameof(IsFailed))]
        [NotifyPropertyChangedFor(nameof(CanEditSettings))]
        [NotifyPropertyChangedFor(nameof(ShowProgress))]
        [NotifyPropertyChangedFor(nameof(HasResult))]
        [NotifyPropertyChangedFor(nameof(IsIndeterminate))]
        [NotifyCanExecuteChangedFor(nameof(StartCommand))]
        private ExportState _state = ExportState.Idle;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(ProgressText))]
        [NotifyPropertyChangedFor(nameof(IsIndeterminate))]
        private double _percent;

        [ObservableProperty]
        private string _timingText = string.Empty;

        [ObservableProperty]
        private string _resultText = string.Empty;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasError))]
        private string _errorDetails = string.Empty;

        public bool IsRendering => State == ExportState.Rendering;
        public bool IsSucceeded => State == ExportState.Succeeded;
        public bool IsFailed => State == ExportState.Failed;
        public bool CanEditSettings => State != ExportState.Rendering;
        public bool ShowProgress => State is ExportState.Rendering or ExportState.Succeeded;
        public bool HasResult => State is ExportState.Succeeded or ExportState.Failed or ExportState.Cancelled;
        public bool IsIndeterminate => IsRendering && Percent <= 0;
        public bool HasError => !string.IsNullOrEmpty(ErrorDetails);
        public string ProgressText => $"{Percent:0}%";

        partial void OnSelectedFormatChanged(FormatOption value)
        {
            if (string.IsNullOrEmpty(OutputPath)) return;
            OutputPath = UniquePath(Path.ChangeExtension(OutputPath, value.Extension));
        }

        [RelayCommand]
        private async Task BrowseAsync()
        {
            var path = await _files.PickExportPathAsync(
                Path.GetFileName(OutputPath),
                SelectedFormat.Extension,
                SelectedFormat.Title,
                Path.GetDirectoryName(OutputPath));

            if (path is not null)
                OutputPath = path;   
        }

        private bool CanStart() => State != ExportState.Rendering && !string.IsNullOrWhiteSpace(OutputPath);

        [RelayCommand(CanExecute = nameof(CanStart))]
        private async Task StartAsync()
        {
            var path = OutputPath;
            var project = _session.Require();
            
            var used = project.Timeline.Tracks
                .SelectMany(t => t.Clips)
                .Where(c => !c.IsObject)
                .Select(c => c.AssetId)
                .ToHashSet();

            var missing = project.Assets
                .Where(a => used.Contains(a.Id) && !File.Exists(a.FilePath))
                .Select(a => a.FilePath)
                .ToList();

            if (missing.Count > 0)
            {
                ResultText = "Media files used by the project were not found.";
                ErrorDetails = string.Join(Environment.NewLine, missing) +
                               $"{Environment.NewLine}{Environment.NewLine}" +
                               "Find them in the main window’s Media tab, then try exporting again.";
                State = ExportState.Failed;
                return;
            }

            var settings = new RenderSettings(
                SelectedFormat.Format,
                SelectedResolution.Width,
                SelectedResolution.Height,
                SelectedFrameRate.Value,
                SelectedQuality.Crf);

            ResultText = string.Empty;
            ErrorDetails = string.Empty;
            TimingText = "Preparing…";
            Percent = 0;
            State = ExportState.Rendering;
            _stopwatch.Restart();
            _cts = new CancellationTokenSource();

            var progress = new Progress<RenderProgress>(OnProgress);

            try
            {
                await _projects.RenderAsync(path, settings, progress, _cts.Token);

                _lastOutputPath = path;
                Percent = 100;
                ResultText = $"Done: {Path.GetFileName(path)}";
                State = ExportState.Succeeded;

                OutputPath = UniquePath(path);
            }
            catch (OperationCanceledException)
            {
                ResultText = "Export canceled.";
                State = ExportState.Cancelled;
            }
            catch (Exception e)
            {
                ResultText = "Export failed.";
                ErrorDetails = Describe(e);
                State = ExportState.Failed;
            }
            finally
            {
                _stopwatch.Stop();
                _cts?.Dispose();
                _cts = null;
                Finished?.Invoke();
            }
        }

        [RelayCommand]
        private void Cancel() => _cts?.Cancel();

        [RelayCommand]
        private void Reveal()
        {
            if (_lastOutputPath is not null)
                _shell.RevealInFolder(_lastOutputPath);
        }

        private void OnProgress(RenderProgress p)
        {
            if (!IsRendering) return;

            Percent = p.Percent;

            var elapsed = _stopwatch.Elapsed;
            TimingText = p.Percent >= 2
                ? $"Elapsed {TimeFormat.Short(elapsed)} · remaining ≈ {TimeFormat.Short(elapsed * ((100 - p.Percent) / p.Percent))}"
                : $"Elapsed {TimeFormat.Short(elapsed)}";
        }

        private static string Describe(Exception e)
        {
            var message = e.Message;
            if (message.Length > MaxErrorLength)
                message = "…" + message[^MaxErrorLength..];

            return e is Win32Exception or FileNotFoundException
                ? $"{message}{Environment.NewLine}{Environment.NewLine}" +
                  "Make sure ffmpeg.exe is in the ffmpeg folder next to the application or available on PATH."
                : message;
        }

        private static IReadOnlyList<ResolutionOption> BuildResolutions(ProjectSettings settings)
        {
            static int Even(int value) => value & ~1;

            var asProject = new ResolutionOption(
                $"Project setting ({Even(settings.Width)}×{Even(settings.Height)})",
                Even(settings.Width), Even(settings.Height));

            ResolutionOption[] presets =
            [
                new("4K (3840×2160)", 3840, 2160),
            new("Full HD (1920×1080)", 1920, 1080),
            new("HD (1280×720)", 1280, 720),
            new("SD (854×480)", 854, 480)
            ];

            return [asProject, .. presets.Where(p => (p.Width, p.Height) != (asProject.Width, asProject.Height))];
        }

        private static string DefaultFolder(ProjectSession session, AppSettings settings)
        {
            if (settings.ExportFolder is { Length: > 0 } custom && Directory.Exists(custom))
                return custom;

            if (session.FilePath is { } projectPath &&
                Path.GetDirectoryName(Path.GetFullPath(projectPath)) is { Length: > 0 } folder &&
                Directory.Exists(folder))
                return folder;

            var videos = Environment.GetFolderPath(Environment.SpecialFolder.MyVideos);
            return Directory.Exists(videos)
                ? videos
                : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        }

        private static string SafeFileName(string name)
        {
            var invalid = Path.GetInvalidFileNameChars();
            var cleaned = new string(name.Select(c => invalid.Contains(c) ? '_' : c).ToArray()).Trim();
            return cleaned.Length == 0 ? "Video" : cleaned;
        }

        private static string UniquePath(string path)
        {
            if (!File.Exists(path)) return path;

            var folder = Path.GetDirectoryName(path) ?? string.Empty;
            var name = Path.GetFileNameWithoutExtension(path);
            var extension = Path.GetExtension(path);

            for (var i = 2; ; i++)
            {
                var candidate = Path.Combine(folder, $"{name} ({i}){extension}");
                if (!File.Exists(candidate)) return candidate;
            }
        }
    }
}
