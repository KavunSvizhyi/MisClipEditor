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

            _timeline.SelectionChanged += Refresh;
            _timeline.Synced += Refresh;
            Refresh();
        }

        public IReadOnlyList<EffectTileViewModel> Items { get; }

        [ObservableProperty]
        private string _status = string.Empty;

        private IReadOnlyList<EffectTileViewModel> BuildItems() =>
        [
            new EffectTileViewModel(
                "Fade in", "Gradually fades in the clip's video and audio. Set the duration (up to 4 s) in the inspector.", "Icon.FadeIn",
                typeof(FadeInEffect), new FadeInEffect(TimeSpan.FromSeconds(1)),
                videoOnly: false, AddAsync, CanAdd, IsApplied),

            new EffectTileViewModel(
                "Fade out", "Gradually fades out the clip's video and audio. Set the duration (up to 4 s) in the inspector.", "Icon.FadeOut",
                typeof(FadeOutEffect), new FadeOutEffect(TimeSpan.FromSeconds(1)),
                videoOnly: false, AddAsync, CanAdd, IsApplied),

            new EffectTileViewModel(
                "Color adjust", "Adjust brightness, contrast, and saturation. Video only. Configure the values in the inspector.", "Icon.ColorAdjust",
                typeof(ColorAdjustEffect), new ColorAdjustEffect(),
                videoOnly: true, AddAsync, CanAdd, IsApplied)
        ];

        private IReadOnlyList<ClipViewModel> Selected => _timeline.SelectedClips;

        private static bool Has(ClipViewModel clip, EffectTileViewModel tile) =>
            clip.Effects.Any(e => e.GetType() == tile.EffectType);

        private bool IsApplied(EffectTileViewModel tile) =>
            Selected.Count > 0 && Selected.All(c => Has(c, tile));

        private bool CanAdd(EffectTileViewModel tile) =>
            Selected.Count > 0
            && Selected.All(_timeline.CanEdit)
            && (!tile.VideoOnly || Selected.All(c => c.IsVideo))
            && Selected.Any(c => !Has(c, tile));

        private async Task AddAsync(EffectTileViewModel tile)
        {
            var targets = Selected
                .Where(c => !Has(c, tile))
                .Select(c => new ClipRef(c.TrackId, c.Id))
                .ToList();

            if (targets.Count == 0) return;

            try
            {
                _clips.ApplyEffectToMany(targets, tile.DefaultEffect);  
            }
            catch (DomainException e)
            {
                await _dialogs.ShowErrorAsync("Could not add the effect", e.Message);
            }
        }

        private void Refresh()
        {
            var clips = Selected;

            Status = clips.Count switch
            {
                0 => "Select a clip on the timeline to add an effect.",
                _ when !clips.All(_timeline.CanEdit) => clips.Count == 1
                    ? $"The track of \"{clips[0].Name}\" is locked."
                    : "Some of the selected clips are on locked tracks.",
                1 => $"The effect will be added to: {clips[0].Name}",
                _ => $"The effect will be added to all {clips.Count} selected clips. Effects that do not fit every clip are unavailable."
            };

            foreach (var tile in Items)
                tile.Refresh();
        }
    }
}
