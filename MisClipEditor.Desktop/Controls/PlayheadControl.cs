using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.Controls
{
    public class PlayheadControl : Control
    {
        public static readonly StyledProperty<double> PixelsPerSecondProperty =
            AvaloniaProperty.Register<PlayheadControl, double>(nameof(PixelsPerSecond), 50);

        public static readonly StyledProperty<TimeSpan> PositionProperty =
            AvaloniaProperty.Register<PlayheadControl, TimeSpan>(nameof(Position));

        public static readonly StyledProperty<IBrush?> StrokeProperty =
            AvaloniaProperty.Register<PlayheadControl, IBrush?>(nameof(Stroke));

        public static readonly StyledProperty<double> StrokeThicknessProperty =
            AvaloniaProperty.Register<PlayheadControl, double>(nameof(StrokeThickness), 1);

        static PlayheadControl()
        {
            AffectsRender<PlayheadControl>(
                PixelsPerSecondProperty, PositionProperty, StrokeProperty, StrokeThicknessProperty);
        }

        public PlayheadControl() => IsHitTestVisible = false;

        public double PixelsPerSecond { get => GetValue(PixelsPerSecondProperty); set => SetValue(PixelsPerSecondProperty, value); }
        public TimeSpan Position { get => GetValue(PositionProperty); set => SetValue(PositionProperty, value); }
        public IBrush? Stroke { get => GetValue(StrokeProperty); set => SetValue(StrokeProperty, value); }
        public double StrokeThickness { get => GetValue(StrokeThicknessProperty); set => SetValue(StrokeThicknessProperty, value); }

        public override void Render(DrawingContext context)
        {
            if (Stroke is null || Bounds.Height <= 0) return;

            var x = Math.Round(Position.TotalSeconds * PixelsPerSecond) + 0.5;
            context.DrawLine(new Pen(Stroke, StrokeThickness), new Point(x, 0), new Point(x, Bounds.Height));
        }
    }
}
