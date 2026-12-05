namespace MisClipEditor.Infrastructure.Persistence.DTO
{
    internal sealed record ColorAdjustDto(double Brightness, double Contrast, double Saturation) : EffectDto;
}
