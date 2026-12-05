namespace MisClipEditor.Desktop.Services
{
    public sealed record RecentProject(string Path, string Name, DateTimeOffset LastOpened);
}
