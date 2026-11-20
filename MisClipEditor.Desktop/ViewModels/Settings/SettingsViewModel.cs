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
        private static readonly Regex HexPattern = new("^#?[0-9A-Fa-f]{6}$");

        private const string DefaultExportText = "Папка проєкту (або «Відео»)";

        private readonly ISettingsService _settings;
        private readonly IFFmpegToolchain _toolchain;
        private readonly IFilePickerService _files;
        private bool _syncing; 

        public SettingsViewModel(
            ISettingsService settings, IFFmpegToolchain toolchain, IFilePickerService files)
        {
            _settings = settings;
            _toolchain = toolchain;
            _files = files;

            var current = settings.Current;

            Themes =
            [
                new ThemeOption(ThemeMode.Dark, "Темна"),
            new ThemeOption(ThemeMode.Light, "Світла"),
            new ThemeOption(ThemeMode.System, "Як у системі")
            ];
            _selectedTheme = Themes.First(t => t.Mode == current.Theme);

            Accents =
            [
                new AccentOption("Стандартний", null, Color.Parse("#4C8DFF")),
                new AccentOption("Фіолетовий", "#8B5CF6", Color.Parse("#8B5CF6")),
                new AccentOption("Бірюзовий", "#14B8A6", Color.Parse("#14B8A6")),
                new AccentOption("Зелений", "#22C55E", Color.Parse("#22C55E")),
                new AccentOption("Помаранчевий", "#F97316", Color.Parse("#F97316")),
                new AccentOption("Рожевий", "#EC4899", Color.Parse("#EC4899")),
                new AccentOption("Червоний", "#EF4444", Color.Parse("#EF4444"))
            ];
            _accentText = current.AccentColor ?? string.Empty;
            MarkSelectedAccent(current.AccentColor);

            _ffmpegFolderText = FfmpegFolderDisplay();
            _hasCustomFfmpeg = current.FfmpegFolder is not null;
            _exportFolderText = current.ExportFolder ?? DefaultExportText;
            _hasExportFolder = current.ExportFolder is not null;

            _ = CheckFfmpegAsync(); 
        }

        public IReadOnlyList<ThemeOption> Themes { get; }
        public IReadOnlyList<AccentOption> Accents { get; }

        [ObservableProperty]
        private ThemeOption? _selectedTheme;

        partial void OnSelectedThemeChanged(ThemeOption? value)
        {
            if (value is null) return;
            _settings.Update(s => s with { Theme = value.Mode });
        }

        [ObservableProperty]
        private string _accentText;

        [ObservableProperty]
        private bool _hasAccentError;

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

        [ObservableProperty]
        private string _ffmpegFolderText;

        [ObservableProperty]
        private string _ffmpegStatus = "Перевірка…";

        [ObservableProperty]
        private bool _isFfmpegOk;

        [ObservableProperty]
        private bool _isFfmpegFailed;

        [ObservableProperty]
        private bool _hasCustomFfmpeg;

        [RelayCommand]
        private async Task BrowseFfmpegAsync()
        {
            var folder = await _files.PickFolderAsync("Папка з ffmpeg та ffprobe", _toolchain.Folder);
            if (folder is null) return;

            BeginFfmpegCheck();
            var result = await _toolchain.CheckAsync(folder);

            if (!result.Found)
            {
                SetFfmpegStatus(false, $"Не застосовано: {result.Message}");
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

        private string FfmpegFolderDisplay() =>
            _toolchain.Folder ?? "Системний PATH";

        private void BeginFfmpegCheck()
        {
            FfmpegStatus = "Перевірка…";
            IsFfmpegOk = false;
            IsFfmpegFailed = false;
        }

        private void SetFfmpegStatus(bool ok, string text)
        {
            FfmpegStatus = text;
            IsFfmpegOk = ok;
            IsFfmpegFailed = !ok;
        }

        [ObservableProperty]
        private string _exportFolderText;

        [ObservableProperty]
        private bool _hasExportFolder;

        [RelayCommand]
        private async Task BrowseExportFolderAsync()
        {
            var folder = await _files.PickFolderAsync(
                "Папка для експорту за замовчуванням", _settings.Current.ExportFolder);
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
    }
}
