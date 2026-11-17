using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Media;
using MisClipEditor.Desktop.Formatting;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace MisClipEditor.Desktop.Controls
{
    public class TimelineRuler : Control
    {
        private static readonly double[] MajorSteps = [1, 2, 5, 10, 15, 30, 60, 120, 300, 600, 1800, 3600];
        private const double MinMajorSpacing = 80;
        private const double MinMinorSpacing = 6;
        private const int MinorDivisions = 5;

        public static readonly StyledProperty<double> PixelsPerSecondProperty =
            AvaloniaProperty.Register<TimelineRuler, double>(nameof(PixelsPerSecond), 50);

        public static readonly StyledProperty<TimeSpan> PlayheadProperty =
            AvaloniaProperty.Register<TimelineRuler, TimeSpan>(
                nameof(Playhead), defaultBindingMode: BindingMode.TwoWay);

        public static readonly StyledProperty<IBrush?> TickBrushProperty =
            AvaloniaProperty.Register<TimelineRuler, IBrush?>(nameof(TickBrush));

        public static readonly StyledProperty<IBrush?> LabelBrushProperty =
            AvaloniaProperty.Register<TimelineRuler, IBrush?>(nameof(LabelBrush));

        public static readonly StyledProperty<IBrush?> PlayheadBrushProperty =
            AvaloniaProperty.Register<TimelineRuler, IBrush?>(nameof(PlayheadBrush));

        public static readonly StyledProperty<double> MajorTickHeightProperty =
            AvaloniaProperty.Register<TimelineRuler, double>(nameof(MajorTickHeight), 14);

        public static readonly StyledProperty<double> MinorTickHeightProperty =
            AvaloniaProperty.Register<TimelineRuler, double>(nameof(MinorTickHeight), 7);

        public static readonly StyledProperty<double> MarkerSizeProperty =
            AvaloniaProperty.Register<TimelineRuler, double>(nameof(MarkerSize), 10);

        public static readonly StyledProperty<double> FontSizeProperty =
            TextElement.FontSizeProperty.AddOwner<TimelineRuler>();

        public static readonly StyledProperty<FontFamily> FontFamilyProperty =
            TextElement.FontFamilyProperty.AddOwner<TimelineRuler>();

        static TimelineRuler()
        {
            AffectsRender<TimelineRuler>(
                PixelsPerSecondProperty, PlayheadProperty, TickBrushProperty, LabelBrushProperty,
                PlayheadBrushProperty, MajorTickHeightProperty, MinorTickHeightProperty,
                MarkerSizeProperty, FontSizeProperty, FontFamilyProperty);
        }

        public double PixelsPerSecond { get => GetValue(PixelsPerSecondProperty); set => SetValue(PixelsPerSecondProperty, value); }
        public TimeSpan Playhead { get => GetValue(PlayheadProperty); set => SetValue(PlayheadProperty, value); }
        public IBrush? TickBrush { get => GetValue(TickBrushProperty); set => SetValue(TickBrushProperty, value); }
        public IBrush? LabelBrush { get => GetValue(LabelBrushProperty); set => SetValue(LabelBrushProperty, value); }
        public IBrush? PlayheadBrush { get => GetValue(PlayheadBrushProperty); set => SetValue(PlayheadBrushProperty, value); }
        public double MajorTickHeight { get => GetValue(MajorTickHeightProperty); set => SetValue(MajorTickHeightProperty, value); }
        public double MinorTickHeight { get => GetValue(MinorTickHeightProperty); set => SetValue(MinorTickHeightProperty, value); }
        public double MarkerSize { get => GetValue(MarkerSizeProperty); set => SetValue(MarkerSizeProperty, value); }
        public double FontSize { get => GetValue(FontSizeProperty); set => SetValue(FontSizeProperty, value); }
        public FontFamily FontFamily { get => GetValue(FontFamilyProperty); set => SetValue(FontFamilyProperty, value); }

        public override void Render(DrawingContext context)
        {
            var bounds = new Rect(Bounds.Size);

            context.DrawRectangle(Brushes.Transparent, null, bounds);

            var pps = PixelsPerSecond;
            if (pps <= 0 || bounds.Width <= 0) return;

            DrawTicks(context, bounds, pps);
            DrawPlayheadMarker(context, bounds, pps);
        }

        private void DrawTicks(DrawingContext context, Rect bounds, double pps)
        {
            var tickPen = TickBrush is null ? null : new Pen(TickBrush, 1);
            var typeface = new Typeface(FontFamily);

            var major = MajorSteps.FirstOrDefault(s => s * pps >= MinMajorSpacing, MajorSteps[^1]);
            var minor = major / MinorDivisions;
            var showMinor = minor * pps >= MinMinorSpacing;

            var step = showMinor ? minor : major;
            var perMajor = showMinor ? MinorDivisions : 1;
            var count = (int)Math.Ceiling(bounds.Width / pps / step);

            for (var i = 0; i <= count; i++)
            {
                var seconds = i * step;
                var x = Math.Round(seconds * pps) + 0.5;
                if (x > bounds.Width) break;

                var isMajor = i % perMajor == 0;
                var height = isMajor ? MajorTickHeight : MinorTickHeight;

                if (tickPen is not null)
                    context.DrawLine(tickPen, new Point(x, bounds.Height - height), new Point(x, bounds.Height));

                if (isMajor && LabelBrush is not null)
                {
                    var label = new FormattedText(
                        TimeFormat.Short(TimeSpan.FromSeconds(seconds)),
                        CultureInfo.CurrentUICulture,
                        FlowDirection.LeftToRight,
                        typeface,
                        FontSize,
                        LabelBrush);

                    context.DrawText(label, new Point(x + 4, 2));
                }
            }
        }

        private void DrawPlayheadMarker(DrawingContext context, Rect bounds, double pps)
        {
            if (PlayheadBrush is not { } brush) return;

            var x = Math.Round(Playhead.TotalSeconds * pps) + 0.5;
            var half = MarkerSize / 2;

            var triangle = new StreamGeometry();
            using (var g = triangle.Open())
            {
                g.BeginFigure(new Point(x - half, 0), true);
                g.LineTo(new Point(x + half, 0));
                g.LineTo(new Point(x, MarkerSize));
                g.EndFigure(true);
            }

            context.DrawGeometry(brush, null, triangle);
            context.DrawLine(new Pen(brush, 1), new Point(x, MarkerSize), new Point(x, bounds.Height));
        }

        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            base.OnPointerPressed(e);
            if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;

            e.Pointer.Capture(this);
            Seek(e.GetPosition(this).X);
            e.Handled = true;
        }

        protected override void OnPointerMoved(PointerEventArgs e)
        {
            base.OnPointerMoved(e);
            if (ReferenceEquals(e.Pointer.Captured, this))
                Seek(e.GetPosition(this).X);
        }

        protected override void OnPointerReleased(PointerReleasedEventArgs e)
        {
            base.OnPointerReleased(e);
            if (ReferenceEquals(e.Pointer.Captured, this))
                e.Pointer.Capture(null);
        }

        private void Seek(double x)
        {
            if (PixelsPerSecond <= 0) return;

            var seconds = Math.Clamp(x / PixelsPerSecond, 0, Bounds.Width / PixelsPerSecond);
            Playhead = TimeSpan.FromSeconds(seconds);
        }
    }
}