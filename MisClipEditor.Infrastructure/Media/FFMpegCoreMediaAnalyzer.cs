using FFMpegCore;
using MisClipEditor.Application.Abstractions;
using MisClipEditor.Domain.Media;

namespace MisClipEditor.Infrastructure.Media
{
    public sealed class FFMpegCoreMediaAnalyzer : IMediaAnalyzer
    {
        public async Task<MediaInfo> AnalyzeAsync(string filePath, CancellationToken ct = default)
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException("File was not found.", filePath);

            var analysis = await FFProbe.AnalyseAsync(filePath).WaitAsync(ct);
            var video = analysis.PrimaryVideoStream;
            var audio = analysis.PrimaryAudioStream;

            if (video is null && audio is null)
                throw new InvalidDataException("There no media files.");

            return new MediaInfo(
                Kind: video is not null ? MediaKind.Video : MediaKind.Audio,
                Duration: analysis.Duration,
                Width: video?.Width ?? 0,
                Height: video?.Height ?? 0,
                FrameRate: video?.AverageFrameRate ?? 0,
                HasAudio: audio is not null);
        }
    }
}
