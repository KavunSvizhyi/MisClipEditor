using System.Text.RegularExpressions;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace MisClipEditor.Desktop.ViewModels.Workspace.Inspector
{
    public sealed record ColorSwatch(string Hex, IBrush Brush);

    public sealed partial class ColorFieldViewModel : ViewModelBase
    {
        private static readonly Regex HexPattern = new("^#?([0-9A-Fa-f]{6})$", RegexOptions.None, TimeSpan.FromSeconds(1));

        private static readonly string[] Presets =
            ["#FFFFFF", "#000000", "#FF3B30", "#FF9500", "#FFCC00", "#34C759", "#4C8DFF", "#AF52DE"];

        private readonly Action<string?> _changed;
        private bool _syncing;  

        public ColorFieldViewModel(string label, bool allowEmpty, Action<string?> changed)
        {
            Label = label;
            AllowEmpty = allowEmpty;
            _changed = changed;
            Swatches = Presets.Select(h => new ColorSwatch(h, new SolidColorBrush(Color.Parse(h)))).ToList();
        }

        public string Label { get; }

        public bool AllowEmpty { get; }

        public IReadOnlyList<ColorSwatch> Swatches { get; }

        [ObservableProperty]
        private string _text = string.Empty;

        [ObservableProperty]
        private bool _hasError;

        [ObservableProperty]
        private bool _isEditable;

        [ObservableProperty]
        private IBrush? _preview;

        partial void OnTextChanged(string value)
        {
            if (_syncing) return;

            var text = (value ?? string.Empty).Trim();

            if (text.Length == 0)
            {
                HasError = !AllowEmpty;
                if (!AllowEmpty) return;

                Preview = null;
                _changed(null);
                return;
            }

            var match = HexPattern.Match(text);
            if (!match.Success)
            {
                HasError = true;   
                return;
            }

            HasError = false;
            var hex = "#" + match.Groups[1].Value.ToUpperInvariant();
            Preview = new SolidColorBrush(Color.Parse(hex));
            _changed(hex);
        }

        [RelayCommand]
        private void Pick(string hex) => Text = hex;

        [RelayCommand]
        private void Clear() => Text = string.Empty;

        public void SetFromModel(string? hex)
        {
            _syncing = true;
            try
            {
                var text = hex ?? string.Empty;
                if (Text != text) Text = text;

                HasError = false;
                Preview = hex is not null && Color.TryParse(hex, out var color) ? new SolidColorBrush(color) : null;
            }
            finally
            {
                _syncing = false;
            }
        }
    }
}
