using CommunityToolkit.Mvvm.ComponentModel;
using MisClipEditor.Application.Services;
using MisClipEditor.Desktop.Services.Contracts;
using MisClipEditor.Desktop.ViewModels.Workspace.Timeline;
using MisClipEditor.Domain.Common;
using MisClipEditor.Domain.Effects;

namespace MisClipEditor.Desktop.ViewModels.Workspace.Panels
{
    public sealed partial class EffectsPanelViewModel : SidePanelViewModel
    {
        private readonly TimelineViewModel _timeline;
        private readonly ClipService _clips;
        private readonly IDialogService _dialogs;

        public EffectsPanelViewModel(TimelineViewModel timeline, ClipService clips, IDialogService dialogs)
            : base(SidePanelKind.Effects, "Effects")
        {
            _timeline = timeline;
            _clips = clips;
            _dialogs = dialogs;

            Items = BuildItems();

            _timeline.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(TimelineViewModel.SelectedClip)) Refresh();
            };
            _timeline.Synced += Refresh;
            Refresh();
        }

        public IReadOnlyList<EffectTileViewModel> Items { get; }

        [ObservableProperty]
        private string _status = string.Empty;

        private IReadOnlyList<EffectTileViewModel> BuildItems() =>
        [
            new EffectTileViewModel(
            "Fade In",
            "Gradually fades in the clip's video and audio. Set the duration (up to 4 s) in the inspector.",
            typeof(FadeInEffect), new FadeInEffect(TimeSpan.FromSeconds(1)),
            videoOnly: false, AddAsync, CanAdd, IsApplied),

        new EffectTileViewModel(
            "Fade Out",
            "Gradually fades out the clip's video and audio. Set the duration (up to 4 s) in the inspector.",
            typeof(FadeOutEffect), new FadeOutEffect(TimeSpan.FromSeconds(1)),
            videoOnly: false, AddAsync, CanAdd, IsApplied),

        new EffectTileViewModel(
            "Color Adjustment",
            "Adjust brightness, contrast, and saturation. Video only. Configure the values in the inspector.",
            typeof(ColorAdjustEffect), new ColorAdjustEffect(),
            videoOnly: true, AddAsync, CanAdd, IsApplied)
        ];

        private bool IsApplied(EffectTileViewModel tile) =>
            _timeline.SelectedClip?.Effects.Any(e => e.GetType() == tile.EffectType) ?? false;

        private bool CanAdd(EffectTileViewModel tile) =>
            _timeline.SelectedClip is { } clip
            && _timeline.CanEdit(clip)
            && !IsApplied(tile)
            && (!tile.VideoOnly || clip.IsVideo);

        private async Task AddAsync(EffectTileViewModel tile)
        {
            if (_timeline.SelectedClip is not { } clip) return;

            try
            {
                _clips.ApplyEffect(clip.TrackId, clip.Id, tile.DefaultEffect); 
            }
            catch (DomainException e)
            {
                await _dialogs.ShowErrorAsync("Could not add effect", e.Message);
            }
        }

        private void Refresh()
        {
            var clip = _timeline.SelectedClip;

            Status = clip is null
                ? "Select a clip on the timeline to add an effect."
                : _timeline.CanEdit(clip)
                    ? $"The effect will be added to: {clip.Name}"
                    : $"The track containing “{clip.Name}” is locked.";

            foreach (var tile in Items)
                tile.Refresh();
        }
    }
}
