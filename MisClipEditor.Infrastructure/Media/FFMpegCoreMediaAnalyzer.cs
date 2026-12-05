using FFMpegCore;
using MisClipEditor.Application.Abstractions;
using MisClipEditor.Domain.Media;

namespace MisClipEditor.Infrastructure.Media
{
    public sealed class FFMpegCoreMediaAnalyzer : IMediaAnalyzer
    {
        private static readonly HashSet<string> AudioExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".mp3", ".wav", ".aac", ".flac", ".ogg", ".oga", ".opus", ".m4a", ".wma", ".aif", ".aiff", ".mka"
        };

        private static readonly HashSet<string> ImageCodecs = new(StringComparer.OrdinalIgnoreCase)
        {
            "mjpeg", "png", "bmp", "gif", "webp", "tiff", "jpeg2000"
        };

        private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".png", ".jpg", ".jpeg", ".bmp", ".webp", ".tif", ".tiff"
        };

        public async Task<MediaInfo> AnalyzeAsync(string filePath, CancellationToken ct = default)
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException("Media file not found.", filePath);

            var analysis = await FFProbe.AnalyseAsync(filePath).WaitAsync(ct);
            var video = analysis.PrimaryVideoStream;
            var audio = analysis.PrimaryAudioStream;

            if (video is null && audio is null)
                throw new InvalidDataException("The file contains no video or audio streams.");

            if (video is not null && audio is null && ImageExtensions.Contains(Path.GetExtension(filePath)))
            {
                return new MediaInfo(
                    MediaKind.Image, MediaAsset.DefaultStillDuration, (int)video.Width!, (int)video.Height!, 0, HasAudio: false);
            }

            var isVideo = video is not null && !IsCoverArt(filePath, video, audio);

            var rotated = isVideo && Math.Abs(video!.Rotation) % 180 == 90;

            return new MediaInfo(
                Kind: isVideo ? MediaKind.Video : MediaKind.Audio,
                Duration: analysis.Duration,
                Width: isVideo ? (rotated ? (int)video!.Height! : (int)video!.Width!) : 0,
                Height: isVideo ? (rotated ? (int)video!.Width! : (int)video!.Height!) : 0,
                FrameRate: isVideo ? video!.AverageFrameRate : 0,
                HasAudio: audio is not null);
        }

        private static bool IsCoverArt(string path, VideoStream video, AudioStream? audio)
        {
            if (audio is null) return false;

            if (video.Disposition is { } disposition
                && disposition.TryGetValue("attached_pic", out var attached)
                && attached)
                return true;

            return AudioExtensions.Contains(Path.GetExtension(path))
                   && ImageCodecs.Contains(video.CodecName!);
        }
    }
}
