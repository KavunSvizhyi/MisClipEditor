using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MisClipEditor.Desktop.Formatting;
using MisClipEditor.Domain.Effects;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.ViewModels.Workspace.Inspector
{
    public sealed partial class EffectItemViewModel : ViewModelBase
    {
        private readonly Func<ClipEffect, Task> _apply;
        private readonly Func<EffectItemViewModel, Task> _remove;
        private readonly List<Action<ClipEffect>> _refreshers = [];

        private ClipEffect _effect;

        public EffectItemViewModel(
            ClipEffect effect, bool isEditable,
            Func<ClipEffect, Task> apply, Func<EffectItemViewModel, Task> remove)
        {
            _effect = effect;
            _isEditable = isEditable;
            _apply = apply;
            _remove = remove;

            Name = EffectFormat.Name(effect);
            Parameters = BuildParameters();
        }

        public string Name { get; }
        public IReadOnlyList<EffectParameterViewModel> Parameters { get; }

        public ClipEffect Effect => _effect;

        [ObservableProperty]
        private bool _isEditable;

        [RelayCommand]
        private Task Remove() => _remove(this);

        public void Update(ClipEffect effect, bool isEditable)
        {
            _effect = effect;
            IsEditable = isEditable;

            foreach (var parameter in Parameters)
                parameter.IsEditable = isEditable;

            foreach (var refresh in _refreshers)
                refresh(effect);
        }

        private IReadOnlyList<EffectParameterViewModel> BuildParameters()
        {
            switch (_effect)
            {
                case FadeInEffect:
                    return [Fade(d => new FadeInEffect(d), e => ((FadeInEffect)e).Duration)];

                case FadeOutEffect:
                    return [Fade(d => new FadeOutEffect(d), e => ((FadeOutEffect)e).Duration)];

                case ColorAdjustEffect:
                    return
                    [
                        Percent("Brightness", EffectLimits.MinBrightness, EffectLimits.MaxBrightness,
                            0, signed: true, SliderDetents.Brightness, c => c.Brightness, (c, v) => c with { Brightness = v }),
                        Percent("Contrast", EffectLimits.MinContrast, EffectLimits.MaxContrast,
                            1, signed: false, SliderDetents.Contrast, c => c.Contrast, (c, v) => c with { Contrast = v }),
                        Percent("Saturation", EffectLimits.MinSaturation, EffectLimits.MaxSaturation,
                            1, signed: false, SliderDetents.Saturation, c => c.Saturation, (c, v) => c with { Saturation = v })
                    ];

                default:
                    return [];
            }
        }

        private EffectParameterViewModel Fade(Func<TimeSpan, ClipEffect> create, Func<ClipEffect, TimeSpan> duration) =>
            Parameter(
                "Duration", 0.1, EffectLimits.MaxFade.TotalSeconds, 0.1, 1, SliderDetents.Seconds, Seconds,
                read: e => Math.Round(duration(e).TotalSeconds, 2),
                write: (_, value) => create(TimeSpan.FromSeconds(Math.Round(value, 2))));

        private EffectParameterViewModel Percent(
            string label, double min, double max, double defaultValue, bool signed, IReadOnlyList<double> detents,
            Func<ColorAdjustEffect, double> get, Func<ColorAdjustEffect, double, ColorAdjustEffect> set) =>
            Parameter(
                label, min * 100, max * 100, 1, defaultValue * 100, detents, signed ? SignedPercent : PlainPercent,
                read: e => Math.Round(get((ColorAdjustEffect)e) * 100) + 0.0,   // «+ 0.0» прибирає від'ємний нуль
                write: (e, value) => set((ColorAdjustEffect)e, value / 100));

        private EffectParameterViewModel Parameter(
            string label, double min, double max, double step, double defaultValue, IReadOnlyList<double> detents,
            Func<double, string> format, Func<ClipEffect, double> read, Func<ClipEffect, double, ClipEffect> write)
        {
            var parameter = new EffectParameterViewModel(
                label, min, max, step, defaultValue, read(_effect), _isEditable, format,
                changed: value =>
                {
                    var updated = write(_effect, value);
                    if (updated == _effect) return;  

                    _effect = updated;
                    _ = _apply(updated);
                })
            { Detents = detents };

            _refreshers.Add(e => parameter.SetFromModel(read(e)));
            return parameter;
        }

        private static string Seconds(double value) => $"{value:0.0} s";
        private static string PlainPercent(double value) => $"{value:0}%";
        private static string SignedPercent(double value) => $"{value:+0;-0;0}%";
    }
}
