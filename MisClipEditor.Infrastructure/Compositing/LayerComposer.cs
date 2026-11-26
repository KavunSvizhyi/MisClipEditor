using MisClipEditor.Domain.Projects;
using static MisClipEditor.Infrastructure.FFmpegFormat;

namespace MisClipEditor.Infrastructure.Compositing
{
    internal sealed record ComposeInput(string Path, bool IsStill, TimeSpan SourceStart, TimeSpan SourceLength);

    internal sealed record Composition(IReadOnlyList<ComposeInput> Inputs, IReadOnlyList<string> Chains, string Output);

    internal static class LayerComposer
    {
        public static Composition Compose(
            IReadOnlyList<VisualPiece> pieces, TimeSpan graphStart, TimeSpan graphEnd,
            int width, int height, double? chainFps, TimeSpan inputMargin)
        {
            var inputs = new List<ComposeInput>();
            var chains = new List<string>
        {
            $"color=c=black:s={width}x{height}:r={Num(chainFps ?? 30)}:d={Sec(graphEnd - graphStart)},format=yuv420p[base]"
        };

            var current = "base";
            var step = 0;

            string AddLayer(VisualPiece piece, TimeSpan readStart, TimeSpan readEnd)
            {
                var offset = readStart - piece.ClipStart;
                var length = readEnd - readStart;
                var index = inputs.Count;

                inputs.Add(piece.IsStill
                    ? new ComposeInput(piece.Path, true, TimeSpan.Zero, length + inputMargin)
                    : new ComposeInput(
                        piece.Path, false,
                        piece.SourceIn + Scaled(offset, piece.Speed),
                        Scaled(length + inputMargin, piece.Speed)));

                chains.Add(
                    $"[{index}:v]{ClipVideoFilters.Chain(piece.Effects, piece.ClipDuration, piece.Transform, piece.Keyframes, width, height, chainFps, offset, readStart - graphStart, piece.IsStill, piece.Speed)}[l{index}]");

                return $"l{index}";
            }

            string Overlay(string below, string layer, VisualPiece piece)
            {
                var label = $"o{step++}";
                chains.Add(
                    $"[{below}][{layer}]{ClipVideoFilters.Overlay(piece.Transform, piece.Keyframes, TimeSpan.Zero, graphStart - piece.ClipStart)}[{label}]");
                return label;
            }

            for (var i = 0; i < pieces.Count; i++)
            {
                var piece = pieces[i];
                var readStart = piece.VisibleStart > graphStart ? piece.VisibleStart : graphStart;
                var readEnd = piece.VisibleEnd < graphEnd ? piece.VisibleEnd : graphEnd;
                if (readEnd <= readStart) continue;

                var partner = piece.Role == PieceRole.From
                              && i + 1 < pieces.Count
                              && pieces[i + 1] is { Role: PieceRole.To } next
                              && next.LinkId == piece.LinkId
                    ? pieces[i + 1]
                    : null;

                if (partner is null)
                {
                    current = Overlay(current, AddLayer(piece, readStart, readEnd), piece);
                    continue;
                }

                i++;

                var windowOffset = readStart - graphStart;
                var n = step++;
                var from = AddLayer(piece, readStart, readEnd);
                var to = AddLayer(partner, readStart, readEnd);

                chains.Add($"[{current}]split[sa{n}][sb{n}]");
                var first = Overlay($"sa{n}", from, piece);
                var second = Overlay($"sb{n}", to, partner);

                chains.Add($"[{second}]trim=start={Sec(windowOffset)},setpts=PTS-STARTPTS[st{n}]");
                chains.Add(
                    $"[{first}][st{n}]xfade=transition={XfadeNames.For(piece.Type)}:duration={Sec(piece.LinkDuration)}:offset={Sec(windowOffset)}[x{n}]");

                current = $"x{n}";
            }

            return new Composition(inputs, chains, current);
        }
    }
}
