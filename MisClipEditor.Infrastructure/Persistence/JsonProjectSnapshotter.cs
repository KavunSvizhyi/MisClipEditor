using MisClipEditor.Application.Abstractions;
using MisClipEditor.Domain.Projects;
using MisClipEditor.Infrastructure.Persistence.DTO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MisClipEditor.Infrastructure.Persistence
{
    public sealed class JsonProjectSnapshotter : IProjectSnapshotter
    {
        private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() },
            RespectNullableAnnotations = true
        };

        public ProjectSnapshot Capture(VideoProject project)
        {
            return new ProjectSnapshot(JsonSerializer.Serialize(ProjectMapper.ToDto(project), Options));
        }

        public VideoProject Restore(ProjectSnapshot snapshot)
        {
            var dto = JsonSerializer.Deserialize<ProjectFileDto>(snapshot.Data, Options)
                      ?? throw new InvalidOperationException("The project snapshot is empty.");

            return ProjectMapper.ToDomain(dto);
        }
    }
}
