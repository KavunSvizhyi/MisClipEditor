using MisClipEditor.Domain.Projects;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Application.Abstractions
{
    public interface IProjectSnapshotter
    {
        ProjectSnapshot Capture(VideoProject project);

        VideoProject Restore(ProjectSnapshot snapshot);
    }
}
