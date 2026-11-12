using MisClipEditor.Domain.Projects;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Application.Rendering
{
    public sealed record RenderRequest(VideoProject Project, string OutputPath, RenderSettings Settings);
}
