using MisClipEditor.Desktop.ViewModels.Workspace.Panels;
using MisClipEditor.Domain.Media;
using MisClipEditor.Domain.Objects;
using MisClipEditor.Domain.Projects;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.ViewModels.Workspace.Timeline
{
    public abstract record TimelineDragItem(TrackKind TargetTrack, TimeSpan Length);

    public sealed record TransitionDragItem(TransitionCardViewModel Card)
    : TimelineDragItem(TrackKind.Video, TimeSpan.Zero);

    public sealed record AssetDragItem(MediaAssetViewModel Asset)
        : TimelineDragItem(Asset.TargetTrack, Asset.Length);

    public sealed record ObjectDragItem(ObjectCardViewModel Card)
        : TimelineDragItem(
            Card.Content is TextContent ? TrackKind.Text : TrackKind.Video,
            MediaAsset.DefaultStillDuration);
}
