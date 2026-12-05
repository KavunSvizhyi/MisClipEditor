using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using MisClipEditor.Domain.Projects;

namespace MisClipEditor.Desktop.Controls
{
    public class TransformOverlay : Control
    {
        private enum Mode { None, Move, Scale, Crop, Rotate }

        private const double ScaleSnapTolerance = 0.03;
        private const double RotateSnapStep = 15;
        private const double RotateSnapTolerance = 4;
        private const double RotateHandleDistance = 28;
        private const int CornerCount = 4;

        private static readonly (int X, int Y)[] Handles =
            [(-1, -1), (1, -1), (1, 1), (-1, 1), (0, -1), (1, 0), (0, 1), (-1, 0)];

        public static readonly StyledProperty<double> FrameAspectProperty =
            AvaloniaProperty.Register<TransformOverlay, double>(nameof(FrameAspect), 16.0 / 9);

        public static readonly StyledProperty<double> PositionXProperty =
            AvaloniaProperty.Register<TransformOverlay, double>(nameof(PositionX));

        public static readonly StyledProperty<double> PositionYProperty =
            AvaloniaProperty.Register<TransformOverlay, double>(nameof(PositionY));

        public static readonly StyledProperty<double> ScaleFactorProperty =
            AvaloniaProperty.Register<TransformOverlay, double>(nameof(ScaleFactor), 1);

        public static readonly StyledProperty<double> RotationProperty =
            AvaloniaProperty.Register<TransformOverlay, double>(nameof(Rotation));

        public static readonly StyledProperty<double> ClipOpacityProperty =
            AvaloniaProperty.Register<TransformOverlay, double>(nameof(ClipOpacity), 1);

        public static readonly StyledProperty<double> FullWidthProperty =
            AvaloniaProperty.Register<TransformOverlay, double>(nameof(FullWidth));

        public static readonly StyledProperty<double> FullHeightProperty =
            AvaloniaProperty.Register<TransformOverlay, double>(nameof(FullHeight));

        public static readonly StyledProperty<double> CropLeftProperty =
            AvaloniaProperty.Register<TransformOverlay, double>(nameof(CropLeft));

        public static readonly StyledProperty<double> CropTopProperty =
            AvaloniaProperty.Register<TransformOverlay, double>(nameof(CropTop));

        public static readonly StyledProperty<double> CropRightProperty =
            AvaloniaProperty.Register<TransformOverlay, double>(nameof(CropRight));

        public static readonly StyledProperty<double> CropBottomProperty =
            AvaloniaProperty.Register<TransformOverlay, double>(nameof(CropBottom));

        public static readonly StyledProperty<bool> BoxVisibleProperty =
            AvaloniaProperty.Register<TransformOverlay, bool>(nameof(BoxVisible));

        public static readonly StyledProperty<bool> IsEditableProperty =
            AvaloniaProperty.Register<TransformOverlay, bool>(nameof(IsEditable));

        public static readonly StyledProperty<IImage?> LiveBackgroundProperty =
            AvaloniaProperty.Register<TransformOverlay, IImage?>(nameof(LiveBackground));

        public static readonly StyledProperty<IImage?> LiveClipProperty =
            AvaloniaProperty.Register<TransformOverlay, IImage?>(nameof(LiveClip));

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

        public TransformOverlay() =>
            RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.HighQuality);

        static TransformOverlay()
        {
            AffectsRender<TransformOverlay>(
                FrameAspectProperty, PositionXProperty, PositionYProperty, ScaleFactorProperty, RotationProperty,
                ClipOpacityProperty, FullWidthProperty, FullHeightProperty,
                CropLeftProperty, CropTopProperty, CropRightProperty, CropBottomProperty,
                BoxVisibleProperty, IsEditableProperty, LiveBackgroundProperty, LiveClipProperty,
                StrokeProperty, HandleFillProperty, GuideBrushProperty, HandleSizeProperty);
        }

        public double FrameAspect { get => GetValue(FrameAspectProperty); set => SetValue(FrameAspectProperty, value); }
        public double PositionX { get => GetValue(PositionXProperty); set => SetValue(PositionXProperty, value); }
        public double PositionY { get => GetValue(PositionYProperty); set => SetValue(PositionYProperty, value); }
        public double ScaleFactor { get => GetValue(ScaleFactorProperty); set => SetValue(ScaleFactorProperty, value); }
        public double Rotation { get => GetValue(RotationProperty); set => SetValue(RotationProperty, value); }
        public double ClipOpacity { get => GetValue(ClipOpacityProperty); set => SetValue(ClipOpacityProperty, value); }
        public double FullWidth { get => GetValue(FullWidthProperty); set => SetValue(FullWidthProperty, value); }
        public double FullHeight { get => GetValue(FullHeightProperty); set => SetValue(FullHeightProperty, value); }
        public double CropLeft { get => GetValue(CropLeftProperty); set => SetValue(CropLeftProperty, value); }
        public double CropTop { get => GetValue(CropTopProperty); set => SetValue(CropTopProperty, value); }
        public double CropRight { get => GetValue(CropRightProperty); set => SetValue(CropRightProperty, value); }
        public double CropBottom { get => GetValue(CropBottomProperty); set => SetValue(CropBottomProperty, value); }
        public bool BoxVisible { get => GetValue(BoxVisibleProperty); set => SetValue(BoxVisibleProperty, value); }
        public bool IsEditable { get => GetValue(IsEditableProperty); set => SetValue(IsEditableProperty, value); }
        public IImage? LiveBackground { get => GetValue(LiveBackgroundProperty); set => SetValue(LiveBackgroundProperty, value); }
        public IImage? LiveClip { get => GetValue(LiveClipProperty); set => SetValue(LiveClipProperty, value); }
        public IBrush? Stroke { get => GetValue(StrokeProperty); set => SetValue(StrokeProperty, value); }
        public IBrush? HandleFill { get => GetValue(HandleFillProperty); set => SetValue(HandleFillProperty, value); }
        public IBrush? GuideBrush { get => GetValue(GuideBrushProperty); set => SetValue(GuideBrushProperty, value); }
        public double HandleSize { get => GetValue(HandleSizeProperty); set => SetValue(HandleSizeProperty, value); }
        public double SnapDistance { get => GetValue(SnapDistanceProperty); set => SetValue(SnapDistanceProperty, value); }

        public event Action<double, double, double, double, double, double, double, double>? TransformRequested;

        public event Action<double, double>? PickRequested;
        public Func<double, double, bool>? CoverTest { get; set; }
        public event Action? InteractionStarted;
        public event Action? InteractionEnded;

        private Mode _mode;
        private Rect _startFrame;
        private Box _startBox;
        private Point _startPoint;
        private double _startX, _startY, _startScale, _startRotation, _startPointerAngle;
        private double _startCropLeft, _startCropTop, _startCropRight, _startCropBottom;
        private int _handle;
        private double? _guideX, _guideY;                  
        private StandardCursorType? _cursorType;

        private double StripLength => HandleSize * 2;
        private double StripThickness => HandleSize * 0.6;

        private readonly record struct Box(Point Center, double Width, double Height, double Angle)
        {
            public Point ToScreen(double lx, double ly)
            {
                var (sin, cos) = Math.SinCos(Angle);
                return new Point(Center.X + lx * cos - ly * sin, Center.Y + lx * sin + ly * cos);
            }

            public Point ToLocal(Point p)
            {
                var dx = p.X - Center.X;
                var dy = p.Y - Center.Y;
                var (sin, cos) = Math.SinCos(Angle);
                return new Point(dx * cos + dy * sin, -dx * sin + dy * cos);
            }

            public bool Contains(Point p)
            {
                var local = ToLocal(p);
                return Math.Abs(local.X) <= Width / 2 && Math.Abs(local.Y) <= Height / 2;
            }
        }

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

        private Box CurrentBox(Rect frame)
        {
            return new Box(
                new Point(
                    frame.X + (0.5 + PositionX) * frame.Width, frame.Y + (0.5 + PositionY) * frame.Height),
                    FullWidth * frame.Width * ScaleFactor * (1 - CropLeft - CropRight),
                    FullHeight * frame.Height * ScaleFactor * (1 - CropTop - CropBottom),
                    Rotation * Math.PI / 180);
        }

        private bool HandleAvailable(Box box, int index)
        {
            var (hx, hy) = Handles[index];
            var min = HandleSize * 4;

            if (hx == 0 && box.Width < min) return false;    
            if (hy == 0 && box.Height < min) return false;  
            return true;
        }

        private Point HandleLocal(Box box, int index)
        {
            return new Point(Handles[index].X * box.Width / 2, Handles[index].Y * box.Height / 2);
        }

        private int HitHandle(Box box, Point local)
        {
            var reach = HandleSize / 2 + 3;

            for (var i = 0; i < Handles.Length; i++)
            {
                if (!HandleAvailable(box, i)) continue;

                var handle = HandleLocal(box, i);

                if (i < CornerCount)
                {
                    if (Math.Abs(local.X - handle.X) <= reach && Math.Abs(local.Y - handle.Y) <= reach)
                        return i;

                    continue;
                }

                var halfAlong = StripLength / 2 + 2;
                var halfAcross = StripThickness / 2 + 4;
                var (rx, ry) = Handles[i].X == 0 ? (halfAlong, halfAcross) : (halfAcross, halfAlong);

                if (Math.Abs(local.X - handle.X) <= rx && Math.Abs(local.Y - handle.Y) <= ry)
                    return i;
            }

            return -1;
        }

        private bool HitRotateHandle(Box box, Point local)
        {
            var reach = HandleSize / 2 + 3;
            return Math.Abs(local.X) <= reach
                   && Math.Abs(local.Y - (-box.Height / 2 - RotateHandleDistance)) <= reach;
        }

        private static double AngleOf(Point p, Point center) => Math.Atan2(p.X - center.X, -(p.Y - center.Y));

        public override void Render(DrawingContext context)
        {
            context.DrawRectangle(Brushes.Transparent, null, new Rect(Bounds.Size));

            var frame = FrameRect();
            if (frame.Width <= 0) return;

            DrawLive(context, frame);

            if (BoxVisible)
                DrawBox(context, CurrentBox(frame));

            DrawGuides(context, frame);
        }

        private void DrawLive(DrawingContext context, Rect frame)
        {
            if (LiveBackground is not { } background) return;

            context.DrawImage(background, new Rect(background.Size), frame);

            if (LiveClip is not { } clip) return;

            var fullWidth = FullWidth * frame.Width;
            var fullHeight = FullHeight * frame.Height;
            var visibleWidth = fullWidth * (1 - CropLeft - CropRight);
            var visibleHeight = fullHeight * (1 - CropTop - CropBottom);

            var center = new Point(
                frame.Center.X + (CropLeft - CropRight) * fullWidth / 2,
                frame.Center.Y + (CropTop - CropBottom) * fullHeight / 2);
            var visible = new Rect(
                center.X - visibleWidth / 2, center.Y - visibleHeight / 2, visibleWidth, visibleHeight);

            var matrix = Matrix.CreateTranslation(-center.X, -center.Y)
                         * Matrix.CreateScale(ScaleFactor, ScaleFactor)
                         * Matrix.CreateRotation(Rotation * Math.PI / 180)
                         * Matrix.CreateTranslation(
                             frame.Center.X + PositionX * frame.Width, frame.Center.Y + PositionY * frame.Height);

            using (context.PushClip(frame))
            using (context.PushTransform(matrix))
            using (context.PushGeometryClip(new RectangleGeometry(visible)))
            using (context.PushOpacity(Math.Clamp(ClipOpacity, 0, 1)))
            {
                context.DrawImage(clip, new Rect(clip.Size), frame);
            }
        }

        private void DrawBox(DrawingContext context, Box box)
        {
            if (Stroke is not { } stroke) return;

            var hw = box.Width / 2;
            var hh = box.Height / 2;

            var pen = new Pen(stroke, 1.5, IsEditable ? null : DashStyle.Dash);

            var outline = new StreamGeometry();
            using (var g = outline.Open())
            {
                g.BeginFigure(box.ToScreen(-hw, -hh), false);
                g.LineTo(box.ToScreen(hw, -hh));
                g.LineTo(box.ToScreen(hw, hh));
                g.LineTo(box.ToScreen(-hw, hh));
                g.EndFigure(true);
            }

            context.DrawGeometry(null, pen, outline);

            if (!IsEditable || HandleFill is not { } fill) return;

            var half = HandleSize / 2;
            var handlePen = new Pen(stroke, 1.5);
            var top = box.ToScreen(0, -hh);
            var rotate = box.ToScreen(0, -hh - RotateHandleDistance);
            context.DrawLine(handlePen, top, rotate);

            for (var i = 0; i < Handles.Length; i++)
            {
                if (!HandleAvailable(box, i)) continue;

                var handle = HandleLocal(box, i);

                if (i < CornerCount)
                {
                    var position = box.ToScreen(handle.X, handle.Y);
                    context.DrawRectangle(
                        fill, handlePen, new Rect(position.X - half, position.Y - half, HandleSize, HandleSize));
                    continue;
                }

                var (ax, ay) = Handles[i].X == 0
                    ? (StripLength / 2, StripThickness / 2)
                    : (StripThickness / 2, StripLength / 2);

                var strip = new StreamGeometry();
                using (var g = strip.Open())
                {
                    g.BeginFigure(box.ToScreen(handle.X - ax, handle.Y - ay), true);
                    g.LineTo(box.ToScreen(handle.X + ax, handle.Y - ay));
                    g.LineTo(box.ToScreen(handle.X + ax, handle.Y + ay));
                    g.LineTo(box.ToScreen(handle.X - ax, handle.Y + ay));
                    g.EndFigure(true);
                }

                context.DrawGeometry(fill, handlePen, strip);
            }

            context.DrawEllipse(fill, handlePen, rotate, half, half); 
        }

        private void DrawGuides(DrawingContext context, Rect frame)
        {
            if (GuideBrush is not { } guide) return;

            var pen = new Pen(guide, 1, DashStyle.Dash);

            if (_guideX is { } gx)
            {
                var x = frame.X + gx * frame.Width;
                context.DrawLine(pen, new Point(x, frame.Top), new Point(x, frame.Bottom));
            }

            if (_guideY is { } gy)
            {
                var y = frame.Y + gy * frame.Height;
                context.DrawLine(pen, new Point(frame.Left, y), new Point(frame.Right, y));
            }
        }

        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            base.OnPointerPressed(e);
            if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;

            var point = e.GetPosition(this);

            if (TryBeginDrag(e, point, includeBody: false))
            {
                e.Handled = true;
                return;
            }

            var frame = FrameRect();
            if (frame.Width <= 0 || !frame.Contains(point)) return;

            PickRequested?.Invoke((point.X - frame.X) / frame.Width, (point.Y - frame.Y) / frame.Height);

            TryBeginDrag(e, point, includeBody: true);
            e.Handled = true;
        }

        private bool TryBeginDrag(PointerPressedEventArgs e, Point point, bool includeBody)
        {
            if (!BoxVisible || !IsEditable) return false;
            if (!includeBody && IsCovered(point)) return false;

            var frame = FrameRect();
            if (frame.Width <= 0) return false;

            var box = CurrentBox(frame);
            var local = box.ToLocal(point);

            Mode mode;
            var handle = -1;

            if (HitRotateHandle(box, local))
            {
                mode = Mode.Rotate;
            }
            else if ((handle = HitHandle(box, local)) >= 0)
            {
                mode = handle < CornerCount ? Mode.Scale : Mode.Crop;
            }
            else if (includeBody && box.Contains(point))
            {
                mode = Mode.Move;
            }
            else if (box.Contains(point))
            {
                mode = Mode.Move;
            }
            else
            {
                return false;
            }

            _mode = mode;
            _handle = handle;
            _startFrame = frame;
            _startBox = box;
            _startPoint = point;
            _startX = PositionX;
            _startY = PositionY;
            _startScale = ScaleFactor;
            _startRotation = Rotation;
            _startCropLeft = CropLeft;
            _startCropTop = CropTop;
            _startCropRight = CropRight;
            _startCropBottom = CropBottom;
            _startPointerAngle = AngleOf(point, box.Center);

            e.Pointer.Capture(this);
            InteractionStarted?.Invoke();
            return true;
        }

        protected override void OnPointerMoved(PointerEventArgs e)
        {
            base.OnPointerMoved(e);

            var point = e.GetPosition(this);

            if (_mode == Mode.None)
            {
                UpdateCursor(point);
                return;
            }

            var snap = !e.KeyModifiers.HasFlag(KeyModifiers.Alt);

            switch (_mode)
            {
                case Mode.Move: DoMove(point, snap); break;
                case Mode.Scale: DoScale(point, snap); break;
                case Mode.Crop: DoCrop(point); break;
                case Mode.Rotate: DoRotate(point, snap); break;
            }

            InvalidateVisual();
        }

        private void Request(double x, double y, double scale, double rotation, double left, double top, double right, double bottom)
        {
            TransformRequested?.Invoke(x, y, scale, rotation, left, top, right, bottom);
        }

        private void DoMove(Point point, bool snap)
        {
            var f = _startFrame;
            var x = _startX + (point.X - _startPoint.X) / f.Width;
            var y = _startY + (point.Y - _startPoint.Y) / f.Height;

            _guideX = _guideY = null;
            if (snap)
            {
                var (sin, cos) = Math.SinCos(_startBox.Angle);
                var boundsWidth = (Math.Abs(_startBox.Width * cos) + Math.Abs(_startBox.Height * sin)) / f.Width;
                var boundsHeight = (Math.Abs(_startBox.Width * sin) + Math.Abs(_startBox.Height * cos)) / f.Height;

                (x, _guideX) = Snap(x, boundsWidth, SnapDistance / f.Width);
                (y, _guideY) = Snap(y, boundsHeight, SnapDistance / f.Height);
            }

            Request(x, y, _startScale, _startRotation, _startCropLeft, _startCropTop, _startCropRight, _startCropBottom);
        }

        private void DoScale(Point point, bool snap)
        {
            var box = _startBox;
            if (box.Width < 1 || box.Height < 1) return;

            var (hx, hy) = Handles[_handle];
            var local = box.ToLocal(point);

            var anchorX = -hx * box.Width / 2;     
            var anchorY = -hy * box.Height / 2;
            var dx = hx * box.Width;              
            var dy = hy * box.Height;

            var k = ((local.X - anchorX) * dx + (local.Y - anchorY) * dy) / (dx * dx + dy * dy);

            var scale = _startScale * k;
            if (snap && Math.Abs(scale - 1) < ScaleSnapTolerance)
                scale = 1;

            scale = Math.Clamp(scale, TransformLimits.MinScale, TransformLimits.MaxScale);
            k = scale / _startScale;  

            var center = box.ToScreen(anchorX * (1 - k), anchorY * (1 - k));
            var f = _startFrame;

            Request(
                (center.X - f.X) / f.Width - 0.5,
                (center.Y - f.Y) / f.Height - 0.5,
                scale,
                _startRotation,
                _startCropLeft, _startCropTop, _startCropRight, _startCropBottom);
        }

        private void DoCrop(Point point)
        {
            var f = _startFrame;

            var fullWidth = FullWidth * f.Width * _startScale;
            var fullHeight = FullHeight * f.Height * _startScale;
            if (fullWidth < 1 || fullHeight < 1) return;

            var moved = _startBox.ToLocal(point);
            var from = _startBox.ToLocal(_startPoint);
            var deltaX = moved.X - from.X;
            var deltaY = moved.Y - from.Y;

            double left = _startCropLeft, top = _startCropTop, right = _startCropRight, bottom = _startCropBottom;
            var (hx, hy) = Handles[_handle];

            if (hx < 0) left = Math.Clamp(_startCropLeft + deltaX / fullWidth, 0, TransformLimits.MaxCrop - _startCropRight);
            if (hx > 0) right = Math.Clamp(_startCropRight - deltaX / fullWidth, 0, TransformLimits.MaxCrop - _startCropLeft);
            if (hy < 0) top = Math.Clamp(_startCropTop + deltaY / fullHeight, 0, TransformLimits.MaxCrop - _startCropBottom);
            if (hy > 0) bottom = Math.Clamp(_startCropBottom - deltaY / fullHeight, 0, TransformLimits.MaxCrop - _startCropTop);

            // Зміст лишається на місці: центр видимої частини іде за серединою нової видимої частини
            var shiftX = ((left - _startCropLeft) - (right - _startCropRight)) * fullWidth / 2;
            var shiftY = ((top - _startCropTop) - (bottom - _startCropBottom)) * fullHeight / 2;
            var center = _startBox.ToScreen(shiftX, shiftY);

            Request(
                (center.X - f.X) / f.Width - 0.5,
                (center.Y - f.Y) / f.Height - 0.5,
                _startScale, _startRotation,
                left, top, right, bottom);
        }

        private void DoRotate(Point point, bool snap)
        {
            var delta = AngleOf(point, _startBox.Center) - _startPointerAngle;
            var degrees = _startRotation + delta * 180 / Math.PI;

            degrees = ((degrees + 180) % 360 + 360) % 360 - 180;  

            if (snap)
            {
                var nearest = Math.Round(degrees / RotateSnapStep) * RotateSnapStep;
                if (Math.Abs(degrees - nearest) < RotateSnapTolerance)
                    degrees = nearest;
            }

            Request(_startX, _startY, _startScale, degrees,
                _startCropLeft, _startCropTop, _startCropRight, _startCropBottom);
        }

        protected override void OnPointerReleased(PointerReleasedEventArgs e)
        {
            base.OnPointerReleased(e);
            if (_mode == Mode.None) return;

            e.Pointer.Capture(null);   
            EndInteraction();
        }

        protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
        {
            base.OnPointerCaptureLost(e);
            EndInteraction();
        }

        private void EndInteraction()
        {
            if (_mode == Mode.None) return;

            _mode = Mode.None;
            _guideX = _guideY = null;
            InvalidateVisual();
            InteractionEnded?.Invoke();
        }

        private void UpdateCursor(Point point)
        {
            StandardCursorType? type = null;
            var frame = FrameRect();

            if (BoxVisible && IsEditable && frame.Width > 0 && !IsCovered(point))
            {
                var box = CurrentBox(frame);
                var local = box.ToLocal(point);
                var handle = HitHandle(box, local);

                if (HitRotateHandle(box, local)) type = StandardCursorType.Hand;
                else if (handle >= 0) type = ResizeCursor(box, handle);
                else if (box.Contains(point)) type = StandardCursorType.SizeAll;
            }

            if (type == _cursorType) return;

            _cursorType = type;
            Cursor = type is { } t ? new Cursor(t) : null;
        }

        private static StandardCursorType ResizeCursor(Box box, int handle)
        {
            var (hx, hy) = Handles[handle];
            var p = box.ToScreen(hx, hy);

            var degrees = Math.Atan2(p.Y - box.Center.Y, p.X - box.Center.X) * 180 / Math.PI;
            degrees = (degrees % 360 + 360) % 360;

            return ((int)Math.Round(degrees / 45) % 8) switch
            {
                0 or 4 => StandardCursorType.SizeWestEast,
                2 or 6 => StandardCursorType.SizeNorthSouth,
                1 or 5 => StandardCursorType.TopLeftCorner,      
                _ => StandardCursorType.TopRightCorner           
            };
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

        private bool IsCovered(Point point)
        {
            var frame = FrameRect();
            return CoverTest is { } test
                   && frame.Width > 0
                   && frame.Contains(point)
                   && test((point.X - frame.X) / frame.Width, (point.Y - frame.Y) / frame.Height);
        }
    }
}