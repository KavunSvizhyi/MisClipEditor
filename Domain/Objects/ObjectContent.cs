using MisClipEditor.Domain.Common;
using System.Text.RegularExpressions;

namespace MisClipEditor.Domain.Objects
{
    public enum ShapeKind { Rectangle, Ellipse }

    public enum TextAlign { Left, Center, Right }

    public abstract record ObjectContent(int Width, int Height);

    public sealed record ShapeContent(
        int Width, int Height,
        ShapeKind Shape = ShapeKind.Rectangle,
        string FillColor = "#4C8DFF",
        string? StrokeColor = null,
        int StrokeWidth = 0,
        int CornerRadius = 0) : ObjectContent(Width, Height);

    public sealed record TextContent(
        int Width, int Height, string Text,
        string FontFamily = "Segoe UI",
        int FontSize = 180,
        bool Bold = false,
        bool Italic = false,
        TextAlign Align = TextAlign.Center,
        string Color = "#FFFFFF") : ObjectContent(Width, Height);

    public static class ObjectLimits
    {
        public const int MinSize = 16;
        public const int MaxSize = 4096;
        public const int MinFontSize = 8;
        public const int MaxFontSize = 1000;
        public const int MaxStroke = 200;
        public const int MaxCorner = 2048;
        public const int MaxTextLength = 2000;

        public static bool IsColor(string? value) =>
            value is not null && Regex.IsMatch(
                value, "^#[0-9A-Fa-f]{6}$", RegexOptions.None, TimeSpan.FromSeconds(1));

        public static void Validate(ObjectContent content)
        {
            if (content.Width is < MinSize or > MaxSize || content.Height is < MinSize or > MaxSize)
                throw new DomainException("The object dimensions are invalid.");

            switch (content)
            {
                case TextContent t:
                    if ((t.Text ?? string.Empty).Length > MaxTextLength)
                        throw new DomainException($"Text exceeds the maximum length of {MaxTextLength} characters.");
                    if (t.FontSize is < MinFontSize or > MaxFontSize)
                        throw new DomainException("The font size is invalid.");
                    if (string.IsNullOrWhiteSpace(t.FontFamily))
                        throw new DomainException("A font must be specified.");
                    if (!IsColor(t.Color))
                        throw new DomainException("The text color is invalid.");
                    break;

                case ShapeContent s:
                    if (!IsColor(s.FillColor) || (s.StrokeColor is not null && !IsColor(s.StrokeColor)))
                        throw new DomainException("The shape color is invalid.");
                    if (s.StrokeWidth is < 0 or > MaxStroke || s.CornerRadius is < 0 or > MaxCorner)
                        throw new DomainException("The stroke width or corner radius is invalid.");
                    break;

                default:
                    throw new DomainException("Unknown object type.");
            }
        }
    }
}
