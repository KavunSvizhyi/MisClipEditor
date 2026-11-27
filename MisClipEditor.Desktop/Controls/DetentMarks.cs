using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.Controls
{
    public class DetentMarks : Control
    {
        public static readonly StyledProperty<IReadOnlyList<double>?> DetentsProperty =
            AvaloniaProperty.Register<DetentMarks, IReadOnlyList<double>?>(nameof(Detents));

        public static readonly StyledProperty<double> MinimumProperty =
            AvaloniaProperty.Register<DetentMarks, double>(nameof(Minimum));

        public static readonly StyledProperty<double> MaximumProperty =
            AvaloniaProperty.Register<DetentMarks, double>(nameof(Maximum), 100);

        public static readonly StyledProperty<double> ValueProperty =
            AvaloniaProperty.Register<DetentMarks, double>(nameof(Value));

        public static readonly StyledProperty<IBrush?> TickBrushProperty =
            AvaloniaProperty.Register<DetentMarks, IBrush?>(nameof(TickBrush));

        public static readonly StyledProperty<IBrush?> ActiveBrushProperty =
            AvaloniaProperty.Register<DetentMarks, IBrush?>(nameof(ActiveBrush));

        static DetentMarks()
        {
            AffectsRender<DetentMarks>(
                DetentsProperty, MinimumProperty, MaximumProperty, ValueProperty, TickBrushProperty, ActiveBrushProperty);
        }

        public IReadOnlyList<double>? Detents { get => GetValue(DetentsProperty); set => SetValue(DetentsProperty, value); }
        public double Minimum { get => GetValue(MinimumProperty); set => SetValue(MinimumProperty, value); }
        public double Maximum { get => GetValue(MaximumProperty); set => SetValue(MaximumProperty, value); }
        public double Value { get => GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
        public IBrush? TickBrush { get => GetValue(TickBrushProperty); set => SetValue(TickBrushProperty, value); }
        public IBrush? ActiveBrush { get => GetValue(ActiveBrushProperty); set => SetValue(ActiveBrushProperty, value); }

        public override void Render(DrawingContext context)
        {
            if (Detents is not { Count: > 0 } detents) return;

            var range = Maximum - Minimum;
            var track = Bounds.Width - DetentSlider.ThumbWidth;
            if (range <= 0 || track <= 0) return;

            var tickPen = TickBrush is null ? null : new Pen(TickBrush, 1);
            var activePen = ActiveBrush is null ? null : new Pen(ActiveBrush, 2);

            foreach (var detent in detents)
            {
                if (detent < Minimum || detent > Maximum) continue;

                var x = Math.Round(DetentSlider.ThumbWidth / 2 + (detent - Minimum) / range * track) + 0.5;
                var active = Math.Abs(Value - detent) <= range * 0.002;
                var pen = active ? activePen : tickPen;
                if (pen is null) continue;

                context.DrawLine(pen, new Point(x, active ? 0 : 1), new Point(x, Bounds.Height));
            }
        }
    }
}
