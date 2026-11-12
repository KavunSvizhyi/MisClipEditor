using MisClipEditor.Domain.Projects;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Infrastructure.Persistence.DTO
{
    internal sealed record TrackDto(
        Guid Id, 
        TrackKind Kind, 
        string Name, 
        bool IsMuted, 
        bool IsLocked, 
        List<ClipDto> Clips);
}
