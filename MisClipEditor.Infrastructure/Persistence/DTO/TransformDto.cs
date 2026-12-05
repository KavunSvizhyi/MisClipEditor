namespace MisClipEditor.Infrastructure.Persistence.DTO
{
    internal sealed record TransformDto(
        double X, 
        double Y, 
        double Scale, 
        double Rotation = 0, 
        double Opacity = 1,
        double CropLeft = 0, 
        double CropTop = 0, 
        double CropRight = 0, 
        double CropBottom = 0,
        bool FlipHorizontal = false, 
        bool FlipVertical = false);
}
