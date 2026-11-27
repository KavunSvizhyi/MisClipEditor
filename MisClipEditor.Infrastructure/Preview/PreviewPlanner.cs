using MisClipEditor.Application.Abstractions;
using MisClipEditor.Domain.Effects;
using MisClipEditor.Domain.Projects;
using MisClipEditor.Infrastructure.Compositing;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Infrastructure.Preview
{
    internal sealed record PreviewSegment(TimeSpan Start, TimeSpan End, IReadOnlyList<VisualPiece> Pieces);

    internal static class PreviewPlanner
    {
        public static IReadOnlyList<VisualPiece> PiecesAt(
            VideoProject project, TimeSpan time, IObjectImageProvider objects, IProxyService proxies) =>
            Visible(Snapshot(project, objects, proxies), time);

        public static IReadOnlyList<PreviewSegment> Plan(
            VideoProject project, TimeSpan from, TimeSpan to, IObjectImageProvider objects, IProxyService proxies)
        {
            if (from >= to) return [];

            var pieces = Snapshot(project, objects, proxies);

            var points = new SortedSet<TimeSpan> { from, to };
            foreach (var piece in pieces)
            {
                if (piece.VisibleStart > from && piece.VisibleStart < to) points.Add(piece.VisibleStart);
                if (piece.VisibleEnd > from && piece.VisibleEnd < to) points.Add(piece.VisibleEnd);
            }

            var segments = new List<PreviewSegment>();
            TimeSpan? previous = null;

            foreach (var point in points)
            {
                if (previous is { } start)
                {
                    var visible = Visible(pieces, start);

                    if (segments.Count > 0 &&
                        segments[^1].Pieces.SequenceEqual(visible, ReferenceEqualityComparer.Instance))
                        segments[^1] = segments[^1] with { End = point };
                    else
                        segments.Add(new PreviewSegment(start, point, visible));
                }

                previous = point;
            }

            return segments;
        }

        private static List<VisualPiece> Snapshot(VideoProject project, IObjectImageProvider objects, IProxyService proxies) =>
            PieceBuilder.Build(project, clip =>
            {
                if (clip.Content is { } content) return (objects.GetImagePath(content), true);

                var asset = project.GetAsset(clip.AssetId);

                return (proxies.Resolve(asset) ?? asset.FilePath, asset.IsStill);
            });

        private static IReadOnlyList<VisualPiece> Visible(List<VisualPiece> pieces, TimeSpan time) =>
            pieces.Where(p => p.VisibleStart <= time && time < p.VisibleEnd).ToList();
    }
}
