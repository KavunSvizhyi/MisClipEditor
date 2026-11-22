using MisClipEditor.Domain.Objects;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Application.Abstractions
{
    public interface IObjectImageProvider
    {
        string GetImagePath(ObjectContent content);
    }
}
