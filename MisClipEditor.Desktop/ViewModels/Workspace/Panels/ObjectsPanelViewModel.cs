using MisClipEditor.Application.Projects;
using MisClipEditor.Application.Services;
using MisClipEditor.Desktop.Services.Contracts;
using MisClipEditor.Desktop.ViewModels.Workspace.Timeline;
using MisClipEditor.Domain.Common;
using MisClipEditor.Domain.Media;
using MisClipEditor.Domain.Objects;
using MisClipEditor.Domain.Projects;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.ViewModels.Workspace.Panels
{
    public sealed class ObjectsPanelViewModel : SidePanelViewModel
    {
        private readonly TimelineViewModel _timeline;
        private readonly ClipService _clips;
        private readonly ProjectSession _session;
        private readonly IDialogService _dialogs;

        public ObjectsPanelViewModel(
            TimelineViewModel timeline, ClipService clips, ProjectSession session, IDialogService dialogs)
            : base(SidePanelKind.Objects, "Objects")
        {
            _timeline = timeline;
            _clips = clips;
            _session = session;
            _dialogs = dialogs;

            Items =
            [
                new ObjectCardViewModel(
                "Text",
                "Add a title or caption on a separate text track above the video. Configure the text, font, and color in the inspector.",
                "Icon.Text",
                new TextContent(1600, 400, "Your text"),
                new ClipTransform(Scale: 0.5),
                AddAsync, HasProject),

            new ObjectCardViewModel(
                "Rectangle",
                "Fill, stroke, and rounded corners. Added to a video track.",
                "Icon.Rectangle",
                new ShapeContent(1000, 600, ShapeKind.Rectangle),
                new ClipTransform(Scale: 0.3),
                AddAsync, HasProject),

            new ObjectCardViewModel(
                "Ellipse",
                "Fill and stroke. Added to a video track.",
                "Icon.Ellipse",
                new ShapeContent(800, 800, ShapeKind.Ellipse),
                new ClipTransform(Scale: 0.3),
                AddAsync, HasProject)
            ];

            _session.Changed += () =>
            {
                foreach (var card in Items) card.Refresh();
            };
        }

        public IReadOnlyList<ObjectCardViewModel> Items { get; }

        private bool HasProject() => _session.Current is not null;

        private async Task AddAsync(ObjectCardViewModel card)
        {
            if (_session.Current is not { } project) return;

            var kind = card.Content is TextContent ? TrackKind.Text : TrackKind.Video;
            var start = _timeline.Playhead;
            var length = MediaAsset.DefaultStillDuration;
            var tracks = project.Timeline.Tracks;

            var track = tracks.FirstOrDefault(t => t.Kind == kind && !t.IsLocked && IsFree(t, start, length));

            try
            {
                Clip clip;
                if (track is not null)
                {
                    clip = _clips.AddObject(track.Id, card.Content, start, length, card.Transform);
                }
                else
                {
                    var gap = kind == TrackKind.Text ? 0 : tracks.Count(t => t.Kind == TrackKind.Text);
                    clip = _clips.AddObjectOnNewTrack(card.Content, gap, start, length, card.Transform);
                }

                _timeline.SelectClipById(clip.Id);
            }
            catch (DomainException e)
            {
                await _dialogs.ShowErrorAsync("Could not add object", e.Message);
            }
        }

        private static bool IsFree(Track track, TimeSpan start, TimeSpan length) =>
            track.Clips.All(c => start >= c.TimelineEnd || start + length <= c.TimelineStart);
    }
}
