using MisClipEditor.Domain.Objects;

namespace MisClipEditor.Application.Abstractions
{
    public interface IObjectImageProvider
    {
        string GetImagePath(ObjectContent content);
    }
}
