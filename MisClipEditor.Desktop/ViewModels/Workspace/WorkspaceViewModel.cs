using MisClipEditor.Desktop.ViewModels.Workspace.Inspector;
using MisClipEditor.Desktop.ViewModels.Workspace.Panels;
using MisClipEditor.Desktop.ViewModels.Workspace.Player;
using MisClipEditor.Desktop.ViewModels.Workspace.Timeline;

namespace MisClipEditor.Desktop.ViewModels.Workspace
{
    public sealed class WorkspaceViewModel : ViewModelBase
    {
        private readonly IReadOnlyDictionary<SidePanelKind, SidePanelViewModel> _panels;

        public WorkspaceViewModel(
            NavigationRailViewModel rail,
            MediaPanelViewModel media,
            EffectsPanelViewModel effects,
            TransitionsPanelViewModel transitions,
            ObjectsPanelViewModel objects,
            PlayerPlaceholderViewModel player,
            TimelineViewModel timeline,
            InspectorViewModel inspector)
        {
            Rail = rail;
            Player = player;
            Timeline = timeline;
            Inspector = inspector;

            _panels = new SidePanelViewModel[] { media, effects, transitions, objects }
                .ToDictionary(p => p.Kind);

            Rail.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(NavigationRailViewModel.SelectedPanel))
                    OnPropertyChanged(nameof(CurrentPanel));
            };
        }

        public NavigationRailViewModel Rail { get; }
        public PlayerPlaceholderViewModel Player { get; }
        public TimelineViewModel Timeline { get; }
        public InspectorViewModel Inspector { get; }

        public SidePanelViewModel CurrentPanel => _panels[Rail.SelectedPanel];
    }
}
