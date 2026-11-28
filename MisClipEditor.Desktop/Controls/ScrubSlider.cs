using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace MisClipEditor.Desktop.Controls
{
    public class ScrubSlider : Slider
    {
        public static readonly StyledProperty<bool> IsScrubbingProperty =
            AvaloniaProperty.Register<ScrubSlider, bool>(nameof(IsScrubbing), defaultBindingMode: BindingMode.TwoWay);

        public ScrubSlider()
        {
            AddHandler(PointerPressedEvent, (_, _) => IsScrubbing = true,
                RoutingStrategies.Tunnel, handledEventsToo: true);
            AddHandler(PointerReleasedEvent, (_, _) => IsScrubbing = false,
                RoutingStrategies.Bubble, handledEventsToo: true);
            AddHandler(PointerCaptureLostEvent, (_, _) => IsScrubbing = false,
                RoutingStrategies.Bubble, handledEventsToo: true);
        }

        protected override Type StyleKeyOverride => typeof(Slider);

        public bool IsScrubbing
        {
            get => GetValue(IsScrubbingProperty);
            set => SetValue(IsScrubbingProperty, value);
        }
    }
}
