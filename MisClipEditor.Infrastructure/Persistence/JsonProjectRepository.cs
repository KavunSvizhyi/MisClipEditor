using MisClipEditor.Application.Abstractions;
using MisClipEditor.Domain.Common;
using MisClipEditor.Domain.Projects;
using MisClipEditor.Infrastructure.Persistence.DTO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MisClipEditor.Infrastructure.Persistence
{
    public sealed class JsonProjectRepository : IProjectRepository
    {
        private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
        {
            WriteIndented = true,
            Converters = { new JsonStringEnumConverter() },
            RespectNullableAnnotations = true,
        };

        public async Task SaveAsync(VideoProject project, string filePath, CancellationToken ct = default)
        {
            var fullPath = Path.GetFullPath(filePath);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);

            var tempPath = fullPath + ".tmp";
            try
            {
                await using (var stream = File.Create(tempPath))
                    await JsonSerializer.SerializeAsync(stream, ProjectMapper.ToDto(project), Options, ct);

                File.Move(tempPath, fullPath, overwrite: true);
            }
            catch
            {
                try { File.Delete(tempPath); } catch { }
                throw;
            }
        }

        public async Task<VideoProject> LoadAsync(string filePath, CancellationToken ct = default)
        {
            try
            {
                await using var stream = File.OpenRead(filePath);
                var dto = await JsonSerializer.DeserializeAsync<ProjectFileDto>(stream, Options, ct)
                          ?? throw new InvalidDataException("The project file is empty.");

                if (dto.Version != ProjectFileDto.CurrentVersion)
                    throw new InvalidDataException($"Unsupported project file version: {dto.Version}.");

                return ProjectMapper.ToDomain(dto);
            }
            catch (Exception e) when (e is JsonException or DomainException)
            {
                throw new InvalidDataException($"The project file is corrupted: {e.Message}", e);
            }
        }
    }
}
