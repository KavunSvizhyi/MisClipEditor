using MisClipEditor.Domain.Projects;

namespace MisClipEditor.Application.Abstractions
{
    public interface IProjectSnapshotter
    {
        ProjectSnapshot Capture(VideoProject project);

        VideoProject Restore(ProjectSnapshot snapshot);
    }
}
