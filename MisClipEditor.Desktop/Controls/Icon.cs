using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.Controls
{
    public class Icon : Control
    {
        private const double Grid = 24;

        public static readonly StyledProperty<Geometry?> DataProperty =
            AvaloniaProperty.Register<Icon, Geometry?>(nameof(Data));

        public static readonly StyledProperty<IBrush?> StrokeProperty =
            AvaloniaProperty.Register<Icon, IBrush?>(nameof(Stroke));

        public static readonly StyledProperty<double> StrokeThicknessProperty =
            AvaloniaProperty.Register<Icon, double>(nameof(StrokeThickness), 2);

        public static readonly StyledProperty<double> SizeProperty =
            AvaloniaProperty.Register<Icon, double>(nameof(Size), 20);

        static Icon()
        {
            AffectsRender<Icon>(DataProperty, StrokeProperty, StrokeThicknessProperty);
            AffectsMeasure<Icon>(SizeProperty);
        }

        public Geometry? Data
        {
            get => GetValue(DataProperty);
            set => SetValue(DataProperty, value);
        }

        public IBrush? Stroke
        {
            get => GetValue(StrokeProperty);
            set => SetValue(StrokeProperty, value);
        }

        public double StrokeThickness
        {
            get => GetValue(StrokeThicknessProperty);
            set => SetValue(StrokeThicknessProperty, value);
        }

        public double Size
        {
            get => GetValue(SizeProperty);
            set => SetValue(SizeProperty, value);
        }

        protected override Size MeasureOverride(Size availableSize) => new(Size, Size);

        public override void Render(DrawingContext context)
        {
            if (Data is null || Stroke is null) return;

            var side = Math.Min(Bounds.Width, Bounds.Height);
            if (side <= 0) return;

            var scale = side / Grid;
            var offsetX = (Bounds.Width - side) / 2;
            var offsetY = (Bounds.Height - side) / 2;

            var pen = new Pen(Stroke, StrokeThickness, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);
            var transform = Matrix.CreateScale(scale, scale) * Matrix.CreateTranslation(offsetX, offsetY);

            using (context.PushTransform(transform))
                context.DrawGeometry(null, pen, Data);
        }
    }
}
