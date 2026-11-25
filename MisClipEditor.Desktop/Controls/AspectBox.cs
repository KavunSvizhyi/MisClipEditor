using Avalonia;
using Avalonia.Controls;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.Controls
{
    public class AspectBox : Decorator
    {
        public static readonly StyledProperty<double> RatioProperty =
            AvaloniaProperty.Register<AspectBox, double>(nameof(Ratio), 16.0 / 9);

        static AspectBox()
        {
            AffectsMeasure<AspectBox>(RatioProperty);
        }

        public double Ratio { get => GetValue(RatioProperty); set => SetValue(RatioProperty, value); }

        protected override Size MeasureOverride(Size availableSize)
        {
            var width = double.IsInfinity(availableSize.Width) ? 160 : availableSize.Width;
            var size = new Size(width, width / Math.Max(Ratio, 0.01));

            Child?.Measure(size);
            return size;
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            var size = new Size(finalSize.Width, finalSize.Width / Math.Max(Ratio, 0.01));

            Child?.Arrange(new Rect(size));
            return size;
        }
    }
}
