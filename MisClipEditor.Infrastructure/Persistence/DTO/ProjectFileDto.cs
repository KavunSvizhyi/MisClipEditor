namespace MisClipEditor.Infrastructure.Persistence.DTO
{
    internal sealed record ProjectFileDto(
        int Version,
        Guid Id,
        string Name,
        SettingsDto Settings,
        List<AssetDto> Assets,
        List<TrackDto> Tracks)
    {
        public const int CurrentVersion = 1;
    }
}
