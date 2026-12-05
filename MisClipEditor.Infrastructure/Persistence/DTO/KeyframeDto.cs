using MisClipEditor.Domain.Projects;

namespace MisClipEditor.Infrastructure.Persistence.DTO
{
    internal sealed record KeyframeDto(
        TimeSpan Time, 
        double X, 
        double Y, 
        double Scale, 
        double Rotation, 
        double Opacity,
        Easing Easing = Easing.Linear);
}
