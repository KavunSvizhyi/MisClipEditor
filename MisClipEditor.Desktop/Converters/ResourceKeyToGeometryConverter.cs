using Avalonia.Data.Converters;
using Avalonia.Media;
using System.Globalization;
using AvaloniaApplication = Avalonia.Application;

namespace MisClipEditor.Desktop.Converters
{
    public sealed class ResourceKeyToGeometryConverter : IValueConverter
    {
        public static readonly ResourceKeyToGeometryConverter Instance = new();

        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return value is string key 
                && AvaloniaApplication.Current is { } app 
                && app.TryGetResource(key, null, out var resource) 
                && resource is Geometry geometry 
                ? geometry
                : null;
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            throw new NotSupportedException();
    }
}
