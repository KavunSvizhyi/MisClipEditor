using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using MisClipEditor.Application.Abstractions;
using MisClipEditor.Domain.Objects;

namespace MisClipEditor.Desktop.Services
{
    public sealed class ObjectImageProvider : IObjectImageProvider
    {
        private const int MaxCachedImages = 200;

        private readonly string _folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), AppInfo.Name, "objects");
        private readonly Dictionary<ObjectContent, string> _cache = [];

        public ObjectImageProvider()
        {
            try
            {
                if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
            }
            catch
            {
            }
        }

        public string GetImagePath(ObjectContent content)
        {
            return Dispatcher.UIThread.CheckAccess()
                ? GetOnUiThread(content)
                : Dispatcher.UIThread.Invoke(() => GetOnUiThread(content));
        }


        private string GetOnUiThread(ObjectContent content)
        {
            if (_cache.TryGetValue(content, out var cached) && File.Exists(cached))
                return cached;

            if (_cache.Count > MaxCachedImages)
                _cache.Clear();

            Directory.CreateDirectory(_folder);
            var path = System.IO.Path.Combine(_folder, $"{Guid.NewGuid():N}.png");

            Render(content, path);
            _cache[content] = path;
            return path;
        }

        private static void Render(ObjectContent content, string path)
        {
            Control root = content switch
            {
                TextContent text => BuildText(text),
                ShapeContent shape => BuildShape(shape),
                _ => throw new NotSupportedException($"Object {content.GetType().Name} is not supported.")
            };

            var size = new Size(content.Width, content.Height);
            root.Width = size.Width;
            root.Height = size.Height;
            root.Measure(size);
            root.Arrange(new Rect(size));

            var bitmap = new RenderTargetBitmap(new PixelSize(content.Width, content.Height), new Vector(96, 96));
            bitmap.Render(root);
            bitmap.Save(path, new PngBitmapEncoderOptions());
        }

        private static Control BuildText(TextContent t)
        {
            var block = new TextBlock
            {
                Text = t.Text,
                FontFamily = new FontFamily(t.FontFamily),
                FontSize = t.FontSize,
                FontWeight = t.Bold ? FontWeight.Bold : FontWeight.Normal,
                FontStyle = t.Italic ? FontStyle.Italic : FontStyle.Normal,
                Foreground = new SolidColorBrush(ParseColor(t.Color, Colors.White)),
                TextWrapping = TextWrapping.Wrap,
                TextAlignment = t.Align switch
                {
                    TextAlign.Left => Avalonia.Media.TextAlignment.Left,
                    TextAlign.Right => Avalonia.Media.TextAlignment.Right,
                    _ => Avalonia.Media.TextAlignment.Center
                },
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
            };

            return new Grid { ClipToBounds = true, Children = { block } };
        }

        private static Control BuildShape(ShapeContent s)
        {
            var fill = new SolidColorBrush(ParseColor(s.FillColor, Colors.DodgerBlue));
            IBrush? stroke = s.StrokeColor is not null && s.StrokeWidth > 0
                ? new SolidColorBrush(ParseColor(s.StrokeColor, Colors.White))
                : null;
            var strokeWidth = stroke is null ? 0 : s.StrokeWidth;

            if (s.Shape == ShapeKind.Ellipse)
            {
                return new Grid
                {
                    Children =
                {
                    new Ellipse
                    {
                        Fill = fill,
                        Stroke = stroke,
                        StrokeThickness = strokeWidth,
                        Margin = new Thickness(strokeWidth / 2.0)
                    }
                }
                };
            }

            return new Border
            {
                Background = fill,
                BorderBrush = stroke,
                BorderThickness = new Thickness(strokeWidth),
                CornerRadius = new CornerRadius(Math.Min(s.CornerRadius, Math.Min(s.Width, s.Height) / 2.0))
            };
        }

        private static Color ParseColor(string? hex, Color fallback)
        {
            return hex is not null && Color.TryParse(hex, out var color) ? color : fallback;
        }
    }
}
