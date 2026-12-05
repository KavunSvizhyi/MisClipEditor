using Avalonia.Media;
using Avalonia.Media.Imaging;
using MisClipEditor.Application.Abstractions;
using MisClipEditor.Desktop.Services.Contracts;
using MisClipEditor.Desktop.ViewModels.Workspace.Player;
using MisClipEditor.Domain.Projects;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

namespace MisClipEditor.Desktop.Services
{
    public sealed class ProjectThumbnailService(IPreviewService preview) : IProjectThumbnailService
    {
        private const int Width = 320;

        private static readonly string Folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppInfo.Name, "thumbnails");

        public event Action<string>? Captured;

        public string PathFor(string projectPath)
        {
            var full = Path.GetFullPath(projectPath).ToLowerInvariant();
            var hash = Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(full)))[..24];

            return Path.Combine(Folder, hash + ".png");
        }

        public async Task CaptureAsync(VideoProject project, string projectPath)
        {
            try
            {
                var target = PathFor(projectPath);
                var time = PickTime(project);

                if (time is null)
                {
                    TryDelete(target);
                    Captured?.Invoke(projectPath);
                    return;
                }

                var frame = await preview.RenderFrameAsync(project, time.Value, Width);

                Directory.CreateDirectory(Folder);

                var temp = target + ".tmp";
                using (var stream = File.Create(temp))
                    FrameBitmapBuffer.Create(frame, hasAlpha: false).Save(stream, new PngBitmapEncoderOptions());

                File.Move(temp, target, overwrite: true);
                Captured?.Invoke(projectPath);
            }
            catch (Exception e)
            {
                Trace.WriteLine($"Could not create the project thumbnail: {e.Message}");
            }
        }

        public Task<IImage?> LoadAsync(string? projectPath)
        {
            if (string.IsNullOrWhiteSpace(projectPath))
                return Task.FromResult<IImage?>(null);

            return Task.Run<IImage?>(() =>
            {
                try
                {
                    var path = PathFor(projectPath);
                    return File.Exists(path) ? new Bitmap(path) : null;
                }
                catch
                {
                    return null;
                }
            });
        }

        private static TimeSpan? PickTime(VideoProject project)
        {
            var first = project.Timeline.Tracks
                .Where(t => t.Kind != TrackKind.Audio)
                .SelectMany(t => t.Clips)
                .OrderBy(c => c.TimelineStart)
                .FirstOrDefault();

            if (first is null) return null;

            var offset = TimeSpan.FromSeconds(Math.Min(2, first.Duration.TotalSeconds / 2));
            return first.TimelineStart + offset;
        }

        private static void TryDelete(string path)
        {
            try 
            { 
                File.Delete(path); 
            } 
            catch 
            { 
            }
        }
    }
}
