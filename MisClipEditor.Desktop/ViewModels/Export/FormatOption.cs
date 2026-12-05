using MisClipEditor.Application.Rendering;

namespace MisClipEditor.Desktop.ViewModels.Export
{
    public sealed record FormatOption(OutputFormat Format, string Title, string Extension)
    {
        public override string ToString() => Title;
    }
}
