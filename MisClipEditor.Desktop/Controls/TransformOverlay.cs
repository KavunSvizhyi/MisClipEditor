using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace MisClipEditor.Desktop.Controls
{
    public class TransformOverlay : Control
    {
        private enum Mode { None, Move, Scale }

        private const double ScaleSnapTolerance = 0.03;

        public static readonly StyledProperty<double> FrameAspectProperty =
            AvaloniaProperty.Register<TransformOverlay, double>(nameof(FrameAspect), 16.0 / 9);

        public static readonly StyledProperty<double> PositionXProperty =
            AvaloniaProperty.Register<TransformOverlay, double>(nameof(PositionX));

        public static readonly StyledProperty<double> PositionYProperty =
            AvaloniaProperty.Register<TransformOverlay, double>(nameof(PositionY));

        public static readonly StyledProperty<double> ScaleFactorProperty =
            AvaloniaProperty.Register<TransformOverlay, double>(nameof(ScaleFactor), 1);

        public static readonly StyledProperty<double> BoxWidthProperty =
            AvaloniaProperty.Register<TransformOverlay, double>(nameof(BoxWidth));

        public static readonly StyledProperty<double> BoxHeightProperty =
            AvaloniaProperty.Register<TransformOverlay, double>(nameof(BoxHeight));

        public static readonly StyledProperty<bool> IsEditableProperty =
            AvaloniaProperty.Register<TransformOverlay, bool>(nameof(IsEditable));

        public static readonly StyledProperty<IBrush?> StrokeProperty =
            AvaloniaProperty.Register<TransformOverlay, IBrush?>(nameof(Stroke));

        public static readonly StyledProperty<IBrush?> HandleFillProperty =
            AvaloniaProperty.Register<TransformOverlay, IBrush?>(nameof(HandleFill));

        public static readonly StyledProperty<IBrush?> GuideBrushProperty =
            AvaloniaProperty.Register<TransformOverlay, IBrush?>(nameof(GuideBrush));

        public static readonly StyledProperty<double> HandleSizeProperty =
            AvaloniaProperty.Register<TransformOverlay, double>(nameof(HandleSize), 10);

        public static readonly StyledProperty<double> SnapDistanceProperty =
            AvaloniaProperty.Register<TransformOverlay, double>(nameof(SnapDistance), 6);

        static TransformOverlay()
        {
            AffectsRender<TransformOverlay>(
                FrameAspectProperty, PositionXProperty, PositionYProperty, ScaleFactorProperty,
                BoxWidthProperty, BoxHeightProperty, IsEditableProperty, StrokeProperty,
                HandleFillProperty, GuideBrushProperty, HandleSizeProperty);
        }

        public double FrameAspect { get => GetValue(FrameAspectProperty); set => SetValue(FrameAspectProperty, value); }
        public double PositionX { get => GetValue(PositionXProperty); set => SetValue(PositionXProperty, value); }
        public double PositionY { get => GetValue(PositionYProperty); set => SetValue(PositionYProperty, value); }
        public double ScaleFactor { get => GetValue(ScaleFactorProperty); set => SetValue(ScaleFactorProperty, value); }
        public double BoxWidth { get => GetValue(BoxWidthProperty); set => SetValue(BoxWidthProperty, value); }
        public double BoxHeight { get => GetValue(BoxHeightProperty); set => SetValue(BoxHeightProperty, value); }
        public bool IsEditable { get => GetValue(IsEditableProperty); set => SetValue(IsEditableProperty, value); }
        public IBrush? Stroke { get => GetValue(StrokeProperty); set => SetValue(StrokeProperty, value); }
        public IBrush? HandleFill { get => GetValue(HandleFillProperty); set => SetValue(HandleFillProperty, value); }
        public IBrush? GuideBrush { get => GetValue(GuideBrushProperty); set => SetValue(GuideBrushProperty, value); }
        public double HandleSize { get => GetValue(HandleSizeProperty); set => SetValue(HandleSizeProperty, value); }
        public double SnapDistance { get => GetValue(SnapDistanceProperty); set => SetValue(SnapDistanceProperty, value); }

        public event Action<double, double, double>? TransformRequested;

        private Mode _mode;
        private Point _startPoint;
        private double _startX, _startY, _startScale, _startDistance;
        private double? _guideX, _guideY;        
        private StandardCursorType? _cursorType;

        private Rect FrameRect()
        {
            if (FrameAspect <= 0 || Bounds.Width <= 0 || Bounds.Height <= 0) return default;

            var width = Bounds.Width;
            var height = width / FrameAspect;
            if (height > Bounds.Height)
            {
                height = Bounds.Height;
                width = height * FrameAspect;
            }

            return new Rect((Bounds.Width - width) / 2, (Bounds.Height - height) / 2, width, height);
        }

        private Rect BoxRect(Rect frame)
        {
            var width = BoxWidth * frame.Width;
            var height = BoxHeight * frame.Height;
            var centerX = frame.X + (0.5 + PositionX) * frame.Width;
            var centerY = frame.Y + (0.5 + PositionY) * frame.Height;

            return new Rect(centerX - width / 2, centerY - height / 2, width, height);
        }

        private static Point[] Corners(Rect box) => [box.TopLeft, box.TopRight, box.BottomRight, box.BottomLeft];

        private int HandleAt(Rect box, Point point)
        {
            var corners = Corners(box);
            var reach = HandleSize / 2 + 3;

            for (var i = 0; i < corners.Length; i++)
            {
                if (Math.Abs(point.X - corners[i].X) <= reach && Math.Abs(point.Y - corners[i].Y) <= reach)
                    return i;
            }

            return -1;
        }

        private static double Distance(Point a, Point b) =>
            Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));

        public override void Render(DrawingContext context)
        {
            var frame = FrameRect();
            if (frame.Width <= 0) return;

            var box = BoxRect(frame);
            var half = HandleSize / 2;

            context.DrawRectangle(Brushes.Transparent, null, box.Inflate(half));

            if (Stroke is { } stroke)
            {
                context.DrawRectangle(null, new Pen(stroke, 1.5, IsEditable ? null : DashStyle.Dash), box);

                if (IsEditable && HandleFill is { } fill)
                {
                    var handlePen = new Pen(stroke, 1.5);
                    foreach (var corner in Corners(box))
                    {
                        context.DrawRectangle(
                            fill, handlePen, new Rect(corner.X - half, corner.Y - half, HandleSize, HandleSize));
                    }
                }
            }

            if (GuideBrush is { } guide)
            {
                var guidePen = new Pen(guide, 1, DashStyle.Dash);

                if (_guideX is { } gx)
                {
                    var x = frame.X + gx * frame.Width;
                    context.DrawLine(guidePen, new Point(x, frame.Top), new Point(x, frame.Bottom));
                }

                if (_guideY is { } gy)
                {
                    var y = frame.Y + gy * frame.Height;
                    context.DrawLine(guidePen, new Point(frame.Left, y), new Point(frame.Right, y));
                }
            }
        }

        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            base.OnPointerPressed(e);

            if (!IsEditable || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;

            var frame = FrameRect();
            if (frame.Width <= 0) return;

            var box = BoxRect(frame);
            var point = e.GetPosition(this);
            var corner = HandleAt(box, point);
            if (corner < 0 && !box.Contains(point)) return;

            _mode = corner >= 0 ? Mode.Scale : Mode.Move;
            _startPoint = point;
            _startX = PositionX;
            _startY = PositionY;
            _startScale = ScaleFactor;
            _startDistance = Math.Max(Distance(point, box.Center), 1);

            e.Pointer.Capture(this);
            e.Handled = true;
        }

        protected override void OnPointerMoved(PointerEventArgs e)
        {
            base.OnPointerMoved(e);

            var frame = FrameRect();
            if (frame.Width <= 0) return;

            var point = e.GetPosition(this);

            if (_mode == Mode.None)
            {
                UpdateCursor(frame, point);
                return;
            }

            var snap = !e.KeyModifiers.HasFlag(KeyModifiers.Alt);

            if (_mode == Mode.Move)
            {
                var x = _startX + (point.X - _startPoint.X) / frame.Width;
                var y = _startY + (point.Y - _startPoint.Y) / frame.Height;

                _guideX = _guideY = null;
                if (snap)
                {
                    (x, _guideX) = Snap(x, BoxWidth, SnapDistance / frame.Width);
                    (y, _guideY) = Snap(y, BoxHeight, SnapDistance / frame.Height);
                }

                TransformRequested?.Invoke(x, y, ScaleFactor);
            }
            else
            {
                var center = BoxRect(frame).Center;
                var scale = _startScale * Distance(point, center) / _startDistance;

                if (snap && Math.Abs(scale - 1) < ScaleSnapTolerance)
                    scale = 1;

                TransformRequested?.Invoke(PositionX, PositionY, scale);
            }

            InvalidateVisual();
        }

        protected override void OnPointerReleased(PointerReleasedEventArgs e)
        {
            base.OnPointerReleased(e);
            if (_mode == Mode.None) return;

            _mode = Mode.None;
            _guideX = _guideY = null;
            e.Pointer.Capture(null);
            InvalidateVisual();
        }

        protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
        {
            base.OnPointerCaptureLost(e);
            _mode = Mode.None;
            _guideX = _guideY = null;
            InvalidateVisual();
        }

        private void UpdateCursor(Rect frame, Point point)
        {
            StandardCursorType? type = null;

            if (IsEditable)
            {
                var box = BoxRect(frame);
                type = HandleAt(box, point) switch
                {
                    0 => StandardCursorType.TopLeftCorner,
                    1 => StandardCursorType.TopRightCorner,
                    2 => StandardCursorType.BottomRightCorner,
                    3 => StandardCursorType.BottomLeftCorner,
                    _ => StandardCursorType.SizeAll
                };
            }

            if (type == _cursorType) return;

            _cursorType = type;
            Cursor = type is { } t ? new Cursor(t) : null;
        }

        private static (double Value, double? Guide) Snap(double value, double size, double threshold)
        {
            (double Target, double Guide)[] points = [(0, 0.5), (-0.5 + size / 2, 0), (0.5 - size / 2, 1)];

            var best = value;
            double? guide = null;
            var bestDistance = threshold;

            foreach (var (target, line) in points)
            {
                var distance = Math.Abs(value - target);
                if (distance > bestDistance) continue;

                best = target;
                guide = line;
                bestDistance = distance;
            }

            return (best, guide);
        }
    }
}