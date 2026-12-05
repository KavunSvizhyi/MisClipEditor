using MisClipEditor.Domain.Projects;

namespace MisClipEditor.Infrastructure.Persistence.DTO
{
    internal sealed record TransitionDto(TransitionType Type, TimeSpan Duration);
}
