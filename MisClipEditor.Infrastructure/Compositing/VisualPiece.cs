using MisClipEditor.Domain.Effects;
using MisClipEditor.Domain.Projects;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Infrastructure.Compositing
{
    internal enum PieceRole { Solo, From, To }

    internal sealed record VisualPiece(
        Guid ClipId,
        string Path,
        bool IsStill,
        double Speed,
        TimeSpan SourceIn,
        TimeSpan SourceLimit,
        TimeSpan ClipStart,
        TimeSpan ClipDuration,
        IReadOnlyList<ClipEffect> Effects,
        ClipTransform Transform,
        IReadOnlyList<Keyframe> Keyframes,
        TimeSpan VisibleStart,
        TimeSpan VisibleEnd,
        PieceRole Role = PieceRole.Solo,
        Guid LinkId = default,
        TransitionType Type = default,
        TimeSpan LinkDuration = default);
}
