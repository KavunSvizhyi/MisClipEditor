using System.Text.RegularExpressions;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MisClipEditor.Application.Abstractions;
using MisClipEditor.Desktop.Services;
using MisClipEditor.Desktop.Services.Contracts;

namespace MisClipEditor.Desktop.ViewModels.Settings
{
    public sealed partial class SettingsViewModel : ViewModelBase
    {
        private static readonly Regex HexPattern = new("^#?[0-9A-Fa-f]{6}$", RegexOptions.None, TimeSpan.FromSeconds(1));

        private const string DefaultExportText = "Project folder (or Videos)";

        private readonly ISettingsService _settings;
        private readonly IFFmpegToolchain _toolchain;
        private readonly IFilePickerService _files;
        private readonly IProxyService _proxies;
        private bool _syncing; 

        public SettingsViewModel(ISettingsService settings, IFFmpegToolchain toolchain, IFilePickerService files, IProxyService proxies)
        {
            _settings = settings;
            _toolchain = toolchain;
            _files = files;
            _proxies = proxies;

            var current = settings.Current;

            AutosaveIntervals =
            [
                new AutosaveIntervalOption(5, "5 seconds"),
                new AutosaveIntervalOption(15, "15 seconds"),
                new AutosaveIntervalOption(30, "30 seconds"),
                new AutosaveIntervalOption(60, "1 minute"),
                new AutosaveIntervalOption(120, "2 minutes"),
                new AutosaveIntervalOption(300, "5 minutes")
            ];
            _autosaveEnabled = current.AutosaveEnabled;
            _selectedAutosaveInterval = AutosaveIntervals
                .OrderBy(o => Math.Abs(o.Seconds - current.AutosaveIntervalSeconds))
                .First();

            Themes =
            [
                new ThemeOption(ThemeMode.Dark, "Dark"),
                new ThemeOption(ThemeMode.Light, "Light"),
                new ThemeOption(ThemeMode.System, "System")
            ];
            _selectedTheme = Themes.First(t => t.Mode == current.Theme);

            Accents =
            [
                new AccentOption("Default", null, Color.Parse("#4C8DFF")),
                new AccentOption("Purple", "#8B5CF6", Color.Parse("#8B5CF6")),
                new AccentOption("Teal", "#14B8A6", Color.Parse("#14B8A6")),
                new AccentOption("Green", "#22C55E", Color.Parse("#22C55E")),
                new AccentOption("Orange", "#F97316", Color.Parse("#F97316")),
                new AccentOption("Pink", "#EC4899", Color.Parse("#EC4899")),
                new AccentOption("Red", "#EF4444", Color.Parse("#EF4444"))
            ];
            _accentText = current.AccentColor ?? string.Empty;
            MarkSelectedAccent(current.AccentColor);

            PreviewQualities =
            [
                new PreviewQualityOption(PreviewQuality.Standard, "Standard (640 px)"),
                new PreviewQualityOption(PreviewQuality.High, "High (960 px)")
            ];
            _selectedPreviewQuality = PreviewQualities.First(o => o.Quality == current.PreviewQuality);
            ProxyModes =
            [
                new ProxyModeOption(ProxyMode.Off, "Disabled"),
                new ProxyModeOption(ProxyMode.Auto, "High-resolution videos only (above Full HD)"),
                new ProxyModeOption(ProxyMode.All, "All videos")
            ];
            _selectedProxyMode = ProxyModes.First(m => m.Mode == current.ProxyMode);
            _ = RefreshProxyCacheAsync();

            _ffmpegFolderText = FfmpegFolderDisplay();
            _hasCustomFfmpeg = current.FfmpegFolder is not null;
            _exportFolderText = current.ExportFolder ?? DefaultExportText;
            _hasExportFolder = current.ExportFolder is not null;

            _ = CheckFfmpegAsync(); 
        }

        public IReadOnlyList<PreviewQualityOption> PreviewQualities { get; }
        public IReadOnlyList<ThemeOption> Themes { get; }
        public IReadOnlyList<AccentOption> Accents { get; }
        public IReadOnlyList<ProxyModeOption> ProxyModes { get; }
        public IReadOnlyList<AutosaveIntervalOption> AutosaveIntervals { get; }


        [ObservableProperty]
        private PreviewQualityOption? _selectedPreviewQuality;

        [ObservableProperty]
        private ThemeOption? _selectedTheme;

        [ObservableProperty]
        private string _accentText;

        [ObservableProperty]
        private bool _hasAccentError;

        [ObservableProperty]
        private string _ffmpegFolderText;

        [ObservableProperty]
        private string _ffmpegStatus = "Checking…";

        [ObservableProperty]
        private bool _isFfmpegOk;

        [ObservableProperty]
        private bool _isFfmpegFailed;

        [ObservableProperty]
        private bool _hasCustomFfmpeg;

        [ObservableProperty]
        private string _exportFolderText;

        [ObservableProperty]
        private bool _hasExportFolder;

        [ObservableProperty]
        private ProxyModeOption? _selectedProxyMode;

        [ObservableProperty]
        private bool _autosaveEnabled;

        [ObservableProperty]
        private AutosaveIntervalOption? _selectedAutosaveInterval;


        partial void OnSelectedPreviewQualityChanged(PreviewQualityOption? value)
        {
            if (value is null) return;
            _settings.Update(s => s with { PreviewQuality = value.Quality });
        }

        partial void OnSelectedThemeChanged(ThemeOption? value)
        {
            if (value is null) return;
            _settings.Update(s => s with { Theme = value.Mode });
        }

        partial void OnAccentTextChanged(string value)
        {
            if (_syncing) return;

            var text = (value ?? string.Empty).Trim();

            if (text.Length == 0)
            {
                ApplyAccent(null);
            }
            else if (HexPattern.IsMatch(text))
            {
                ApplyAccent("#" + text.TrimStart('#').ToUpperInvariant());
            }
            else
            {
                HasAccentError = true;
            }
        }

        [RelayCommand]
        private void PickAccent(AccentOption option)
        {
            _syncing = true;
            try
            {
                AccentText = option.Hex ?? string.Empty;
            }
            finally
            {
                _syncing = false;
            }

            ApplyAccent(option.Hex);
        }

        private void ApplyAccent(string? hex)
        {
            HasAccentError = false;
            _settings.Update(s => s with { AccentColor = hex });
            MarkSelectedAccent(hex);
        }

        private void MarkSelectedAccent(string? hex)
        {
            foreach (var option in Accents)
                option.IsSelected = string.Equals(option.Hex, hex, StringComparison.OrdinalIgnoreCase);
        }

        [RelayCommand]
        private async Task BrowseFfmpegAsync()
        {
            var folder = await _files.PickFolderAsync("Folder containing ffmpeg and ffprobe", _toolchain.Folder);
            if (folder is null) return;

            BeginFfmpegCheck();
            var result = await _toolchain.CheckAsync(folder);

            if (!result.Found)
            {
                SetFfmpegStatus(false, $"Not applied: {result.Message}");
                return;
            }

            _toolchain.UseFolder(folder);
            _settings.Update(s => s with { FfmpegFolder = folder });

            FfmpegFolderText = FfmpegFolderDisplay();
            HasCustomFfmpeg = true;
            SetFfmpegStatus(true, result.Message);
        }

        [RelayCommand]
        private async Task ResetFfmpegAsync()
        {
            _toolchain.UseFolder(AppPaths.BundledFfmpegFolder);
            _settings.Update(s => s with { FfmpegFolder = null });

            FfmpegFolderText = FfmpegFolderDisplay();
            HasCustomFfmpeg = false;
            await CheckFfmpegAsync();
        }

        [RelayCommand]
        private async Task CheckFfmpegAsync()
        {
            BeginFfmpegCheck();
            var result = await _toolchain.CheckAsync(_toolchain.Folder);
            SetFfmpegStatus(result.Found, result.Message);
        }

        private string FfmpegFolderDisplay() => _toolchain.Folder ?? "System PATH";

        private void BeginFfmpegCheck()
        {
            FfmpegStatus = "Checking…";
            IsFfmpegOk = false;
            IsFfmpegFailed = false;
        }

        private void SetFfmpegStatus(bool ok, string text)
        {
            FfmpegStatus = text;
            IsFfmpegOk = ok;
            IsFfmpegFailed = !ok;
        }

        [RelayCommand]
        private async Task BrowseExportFolderAsync()
        {
            var folder = await _files.PickFolderAsync(
                "Default export folder", _settings.Current.ExportFolder);
            if (folder is null) return;

            _settings.Update(s => s with { ExportFolder = folder });
            ExportFolderText = folder;
            HasExportFolder = true;
        }

        [RelayCommand]
        private void ClearExportFolder()
        {
            _settings.Update(s => s with { ExportFolder = null });
            ExportFolderText = DefaultExportText;
            HasExportFolder = false;
        }

        partial void OnSelectedProxyModeChanged(ProxyModeOption? value)
        {
            if (value is null) return;
            _settings.Update(s => s with { ProxyMode = value.Mode });
        }

        [ObservableProperty]
        private string _proxyCacheText = "Cache size: calculating…";

        [RelayCommand]
        private async Task ClearProxyCacheAsync()
        {
            await Task.Run(_proxies.ClearCache);
            await RefreshProxyCacheAsync();
        }

        private async Task RefreshProxyCacheAsync()
        {
            var size = await Task.Run(_proxies.GetCacheSize);
            ProxyCacheText = $"Proxy cache size: {FormatSize(size)}";
        }

        private static string FormatSize(long bytes)
        {
            return bytes switch
            {
                < 1024 * 1024 => $"{bytes / 1024.0:0} KB",
                < 1024L * 1024 * 1024 => $"{bytes / (1024.0 * 1024):0.#} MB",
                _ => $"{bytes / (1024.0 * 1024 * 1024):0.##} GB"
            };
        }

        partial void OnAutosaveEnabledChanged(bool value)
        {
            _settings.Update(s => s with { AutosaveEnabled = value });
        }

        partial void OnSelectedAutosaveIntervalChanged(AutosaveIntervalOption? value)
        {
            if (value is null) return;
            _settings.Update(s => s with { AutosaveIntervalSeconds = value.Seconds });
        }
    }
}
