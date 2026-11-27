using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace MisClipEditor.Desktop.Controls
{
    public class DetentSlider : Slider
    {
        public const double ThumbWidth = 18;

        private const double SnapPixels = 6;
        private const double FallbackFraction = 0.02;

        public static readonly StyledProperty<IReadOnlyList<double>?> DetentsProperty =
            AvaloniaProperty.Register<DetentSlider, IReadOnlyList<double>?>(nameof(Detents));

        private bool _pointerActive;
        private bool _bypass;

        static DetentSlider()
        {
            ValueProperty.OverrideMetadata<DetentSlider>(
                new StyledPropertyMetadata<double>(defaultBindingMode: BindingMode.TwoWay, coerce: CoerceValue));
        }

        public DetentSlider()
        {
            AddHandler(PointerPressedEvent, (_, e) =>
            {
                _pointerActive = true;
                _bypass = e.KeyModifiers.HasFlag(KeyModifiers.Alt);
            }, RoutingStrategies.Tunnel, handledEventsToo: true);

            AddHandler(PointerMovedEvent, (_, e) => _bypass = e.KeyModifiers.HasFlag(KeyModifiers.Alt),
                RoutingStrategies.Tunnel, handledEventsToo: true);

            AddHandler(PointerReleasedEvent, (_, _) => _pointerActive = false,
                RoutingStrategies.Bubble, handledEventsToo: true);
        }

        protected override Type StyleKeyOverride => typeof(Slider);

        public IReadOnlyList<double>? Detents
        {
            get => GetValue(DetentsProperty);
            set => SetValue(DetentsProperty, value);
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            _pointerActive = false;
            base.OnDetachedFromVisualTree(e);
        }

        private static double CoerceValue(AvaloniaObject sender, double value)
        {
            var slider = (DetentSlider)sender;
            var clamped = Math.Max(slider.Minimum, Math.Min(slider.Maximum, value));

            if (!slider._pointerActive || slider._bypass) return clamped;
            if (slider.Detents is not { Count: > 0 } detents) return clamped;

            var range = slider.Maximum - slider.Minimum;
            if (range <= 0) return clamped;

            var track = slider.Bounds.Width - ThumbWidth;
            var radius = track > 0 ? range * SnapPixels / track : range * FallbackFraction;

            var best = clamped;
            var bestDistance = radius;

            foreach (var detent in detents)
            {
                if (detent < slider.Minimum || detent > slider.Maximum) continue;

                var distance = Math.Abs(detent - clamped);
                if (distance > bestDistance) continue;

                best = detent;
                bestDistance = distance;
            }

            return best;
        }
    }
}
