using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace MisClipEditor.Desktop.ViewModels.Workspace.Inspector
{
    public sealed partial class EffectParameterViewModel : ViewModelBase
    {
        private readonly Func<double, string> _format;
        private readonly Action<double> _changed;
        private bool _syncing;
        private IReadOnlyList<double>? _snapPoints;

        public EffectParameterViewModel(
            string label, double minimum, double maximum, double step, double defaultValue,
            double value, bool isEditable, Func<double, string> format, Action<double> changed)
        {
            Label = label;
            Minimum = minimum;
            Step = step;
            DefaultValue = defaultValue;
            _maximum = maximum;
            _format = format;
            _changed = changed;
            _value = value;
            _isEditable = isEditable;
        }

        public string Label { get; }
        public double Minimum { get; }
        public double Step { get; }
        public double DefaultValue { get; }

        public string DefaultText => _format(DefaultValue);
        public string ValueText => _format(Value);

        public bool ShowReset { get; init; } = true;
        public IReadOnlyList<double> Detents { get; init; } = [];
        public IReadOnlyList<double> SnapPoints => _snapPoints ??=
            (ShowReset ? Detents.Append(DefaultValue) : Detents).Distinct().Order().ToList();

        [ObservableProperty]
        private double _maximum;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(ValueText))]
        private double _value;

        [ObservableProperty]
        private bool _isEditable;

        public void SetMaximum(double maximum)
        {
            _syncing = true;
            try
            {
                Maximum = maximum;
            }
            finally
            {
                _syncing = false;
            }
        }

        partial void OnValueChanged(double value)
        {
            if (!_syncing) _changed(value);
        }

        public void SetFromModel(double value)
        {
            if (Math.Abs(Value - value) < 1e-9) return;

            _syncing = true;
            try
            {
                Value = value;
            }
            finally
            {
                _syncing = false;
            }
        }

        [RelayCommand]
        private void Reset() => Value = DefaultValue;
    }
}
