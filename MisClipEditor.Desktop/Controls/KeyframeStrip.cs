using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using MisClipEditor.Domain.Projects;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.Controls
{
    public class KeyframeStrip : Control
    {
        public static readonly StyledProperty<IReadOnlyList<Keyframe>?> KeyframesProperty =
            AvaloniaProperty.Register<KeyframeStrip, IReadOnlyList<Keyframe>?>(nameof(Keyframes));

        public static readonly StyledProperty<double> PixelsPerSecondProperty =
            AvaloniaProperty.Register<KeyframeStrip, double>(nameof(PixelsPerSecond), 50);

        public static readonly StyledProperty<IBrush?> FillProperty =
            AvaloniaProperty.Register<KeyframeStrip, IBrush?>(nameof(Fill));

        public static readonly StyledProperty<double> SizeProperty =
            AvaloniaProperty.Register<KeyframeStrip, double>(nameof(Size), 8);

        static KeyframeStrip()
        {
            AffectsRender<KeyframeStrip>(KeyframesProperty, PixelsPerSecondProperty, FillProperty, SizeProperty);
        }

        public IReadOnlyList<Keyframe>? Keyframes { get => GetValue(KeyframesProperty); set => SetValue(KeyframesProperty, value); }
        public double PixelsPerSecond { get => GetValue(PixelsPerSecondProperty); set => SetValue(PixelsPerSecondProperty, value); }
        public IBrush? Fill { get => GetValue(FillProperty); set => SetValue(FillProperty, value); }
        public double Size { get => GetValue(SizeProperty); set => SetValue(SizeProperty, value); }

        public override void Render(DrawingContext context)
        {
            if (Keyframes is not { Count: > 0 } keys || Fill is null) return;

            var half = Size / 2;
            var y = Bounds.Height / 2;

            foreach (var key in keys)
            {
                var x = key.Time.TotalSeconds * PixelsPerSecond;
                if (x < -half || x > Bounds.Width + half) continue;

                var diamond = new StreamGeometry();
                using (var g = diamond.Open())
                {
                    g.BeginFigure(new Point(x, y - half), true);
                    g.LineTo(new Point(x + half, y));
                    g.LineTo(new Point(x, y + half));
                    g.LineTo(new Point(x - half, y));
                    g.EndFigure(true);
                }

                context.DrawGeometry(Fill, null, diamond);
            }
        }

        public int IndexAt(Point point)
        {
            if (Keyframes is not { Count: > 0 } keys) return -1;
            if (point.Y < -3 || point.Y > Bounds.Height + 3) return -1;

            var reach = Size / 2 + 3;
            var best = -1;
            var bestDistance = double.MaxValue;

            for (var i = 0; i < keys.Count; i++)
            {
                var distance = Math.Abs(point.X - keys[i].Time.TotalSeconds * PixelsPerSecond);
                if (distance > reach || distance >= bestDistance) continue;

                best = i;
                bestDistance = distance;
            }

            return best;
        }
    }
}
