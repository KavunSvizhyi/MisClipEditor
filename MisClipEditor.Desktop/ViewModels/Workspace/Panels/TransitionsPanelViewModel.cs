using CommunityToolkit.Mvvm.ComponentModel;
using MisClipEditor.Application.Projects;
using MisClipEditor.Application.Services;
using MisClipEditor.Desktop.Formatting;
using MisClipEditor.Desktop.Services.Contracts;
using MisClipEditor.Desktop.ViewModels.Workspace.Timeline;
using MisClipEditor.Domain.Common;
using MisClipEditor.Domain.Projects;

namespace MisClipEditor.Desktop.ViewModels.Workspace.Panels
{
    public sealed partial class TransitionsPanelViewModel : SidePanelViewModel
    {
        private static readonly TimeSpan DefaultLength = TimeSpan.FromSeconds(1);

        private readonly TimelineViewModel _timeline;
        private readonly ClipService _clips;
        private readonly ProjectSession _session;
        private readonly IDialogService _dialogs;
        private readonly NavigationRailViewModel _rail;

        private Guid? _jointKey;

        public TransitionsPanelViewModel(
            TimelineViewModel timeline, ClipService clips, ProjectSession session, IDialogService dialogs,
            NavigationRailViewModel rail)
            : base(SidePanelKind.Transitions, "Transitions")
        {
            _timeline = timeline;
            _clips = clips;
            _session = session;
            _dialogs = dialogs;
            _rail = rail;

            Items = TransitionCatalog.All
                .Select(o => new TransitionCardViewModel(o, AddAsync, () => _jointKey is not null))
                .ToList();

            _timeline.SelectionChanged += Refresh;
            _timeline.Synced += Refresh;
            _timeline.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(TimelineViewModel.Playhead)) Refresh();
            };
            _rail.PropertyChanged += (_, _) => Refresh();

            Refresh();
        }

        public IReadOnlyList<TransitionCardViewModel> Items { get; }

        [ObservableProperty]
        private string _status = string.Empty;

        private bool IsActive => _rail.IsPanelOpen && _rail.SelectedPanel == SidePanelKind.Transitions;

        private TransitionJoint? PickJoint()
        {
            if (_session.Current is not { } project) return null;

            var joints = project.GetTransitionJoints();
            if (joints.Count == 0) return null;

            if (_timeline.SelectedClip is { } selected && joints.FirstOrDefault(j => j.ToClipId == selected.Id) is { } own)
                return own;

            var playhead = _timeline.Playhead;
            return joints.OrderBy(j => (j.Center - playhead).Duration()).First();
        }

        private async Task AddAsync(TransitionCardViewModel card)
        {
            if (PickJoint() is not { } joint)
            {
                await _dialogs.ShowErrorAsync("Could not add the transition", "There is no joint between two adjacent clips.");
                return;
            }

            try
            {
                _clips.AddTransition(joint.TrackId, joint.ToClipId, card.Type);
                _timeline.SelectClipById(joint.ToClipId);
            }
            catch (DomainException e)
            {
                await _dialogs.ShowErrorAsync("Could not add the transition", e.Message);
            }
        }

        private void Refresh()
        {
            var joint = PickJoint();

            if (IsActive && joint is not null)
                _timeline.SetTransitionPreview(joint.TrackId, joint.Center, joint.Max < DefaultLength ? joint.Max : DefaultLength);
            else
                _timeline.SetTransitionPreview(null, TimeSpan.Zero, TimeSpan.Zero);

            Status = joint is null
                ? "No joint between two adjacent clips. Place two clips edge to edge on one track."
                : $"Click a card to add the transition at {TimeFormat.Short(joint.Center)} (highlighted on the timeline, up to {joint.Max.TotalSeconds:0.0} s), or drag a card onto any joint.";

            var key = joint?.ToClipId;
            if (key == _jointKey) return;

            _jointKey = key;
            foreach (var card in Items)
                card.Refresh();
        }
    }
}
