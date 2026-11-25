using Avalonia;
using Avalonia.Controls;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.Controls
{
    public class AdaptiveGridPanel : Panel
    {
        public static readonly StyledProperty<double> MinItemWidthProperty =
            AvaloniaProperty.Register<AdaptiveGridPanel, double>(nameof(MinItemWidth), 80);

        public static readonly StyledProperty<int> MaxColumnsProperty =
            AvaloniaProperty.Register<AdaptiveGridPanel, int>(nameof(MaxColumns), 3);

        public static readonly StyledProperty<double> SpacingProperty =
            AvaloniaProperty.Register<AdaptiveGridPanel, double>(nameof(Spacing), 0);

        static AdaptiveGridPanel()
        {
            AffectsMeasure<AdaptiveGridPanel>(MinItemWidthProperty, MaxColumnsProperty, SpacingProperty);
        }

        public double MinItemWidth { get => GetValue(MinItemWidthProperty); set => SetValue(MinItemWidthProperty, value); }
        public int MaxColumns { get => GetValue(MaxColumnsProperty); set => SetValue(MaxColumnsProperty, value); }
        public double Spacing { get => GetValue(SpacingProperty); set => SetValue(SpacingProperty, value); }

        private (int Columns, double ItemWidth) Compute(double width)
        {
            var count = Children.Count;
            if (count == 0) return (1, MinItemWidth);

            if (double.IsInfinity(width))
                return (Math.Min(MaxColumns, count), MinItemWidth);

            var fit = (int)Math.Floor((width + Spacing) / (MinItemWidth + Spacing));
            var columns = Math.Clamp(fit, 1, Math.Max(1, MaxColumns));
            columns = Math.Min(columns, count);

            return (columns, Math.Max(1, (width - Spacing * (columns - 1)) / columns));
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            var (columns, itemWidth) = Compute(availableSize.Width);
            var height = 0.0;
            var rowHeight = 0.0;

            for (var i = 0; i < Children.Count; i++)
            {
                Children[i].Measure(new Size(itemWidth, double.PositiveInfinity));
                rowHeight = Math.Max(rowHeight, Children[i].DesiredSize.Height);

                if (i % columns == columns - 1 || i == Children.Count - 1)
                {
                    height += rowHeight + (height > 0 ? Spacing : 0);
                    rowHeight = 0;
                }
            }

            var width = double.IsInfinity(availableSize.Width) ? columns * itemWidth + Spacing * (columns - 1) : availableSize.Width;
            return new Size(width, height);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            var (columns, itemWidth) = Compute(finalSize.Width);
            var y = 0.0;

            for (var start = 0; start < Children.Count; start += columns)
            {
                var end = Math.Min(start + columns, Children.Count);
                var rowHeight = 0.0;

                for (var i = start; i < end; i++)
                    rowHeight = Math.Max(rowHeight, Children[i].DesiredSize.Height);

                for (var i = start; i < end; i++)
                {
                    var x = (i - start) * (itemWidth + Spacing);
                    Children[i].Arrange(new Rect(x, y, itemWidth, rowHeight));
                }

                y += rowHeight + Spacing;
            }

            return finalSize;
        }
    }
}
