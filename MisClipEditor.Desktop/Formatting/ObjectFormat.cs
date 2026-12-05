using MisClipEditor.Domain.Objects;

namespace MisClipEditor.Desktop.Formatting
{
    public static class ObjectFormat
    {
        private const int MaxNameLength = 30;

        public static string Name(ObjectContent content)
        {
            return content switch
            {
                TextContent t => FirstLine(t.Text),
                ShapeContent { Shape: ShapeKind.Ellipse } => "Ellipse",
                ShapeContent => "Rectangle",
                _ => "Object"
            };
        }

        private static string FirstLine(string? text)
        {
            var line = (text ?? string.Empty).Split('\n')[0].Trim();
            if (line.Length == 0) 
                return "Text";

            return line.Length > MaxNameLength ? line[..MaxNameLength] + "…" : line;
        }
    }
}
