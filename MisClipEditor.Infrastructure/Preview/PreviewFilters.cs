using MisClipEditor.Domain.Effects;
using MisClipEditor.Domain.Projects;
using MisClipEditor.Infrastructure.Compositing;
using static MisClipEditor.Infrastructure.FFmpegFormat;

namespace MisClipEditor.Infrastructure.Preview
{
    internal static class PreviewFilters
    {
        public static string Layer(VisualPiece piece, TimeSpan offset, PreviewSize size)
        {
            var flips = new ClipTransform(
                FlipHorizontal: piece.Transform.FlipHorizontal, FlipVertical: piece.Transform.FlipVertical);

            return $"[0:v]{ClipVideoFilters.Chain(piece.Effects, piece.ClipDuration, flips, [], size.Width, size.Height, null, offset, TimeSpan.Zero, piece.IsStill, piece.Speed)}," +
                   $"format=rgba,pad={size.Width}:{size.Height}:(ow-iw)/2:(oh-ih)/2:color=black@0,format=bgra[vout]";
        }
    }
}
