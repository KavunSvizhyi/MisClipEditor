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
            : base(SidePanelKind.Effects, "Ефекти")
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
            "Поява",
            "Плавна поява кліпа: зображення й звук. Тривалість (до 4 с) налаштовується в інспекторі.",
            typeof(FadeInEffect), new FadeInEffect(TimeSpan.FromSeconds(1)),
            videoOnly: false, AddAsync, CanAdd, IsApplied),

        new EffectTileViewModel(
            "Зникнення",
            "Плавне зникнення кліпа: зображення й звук. Тривалість (до 4 с) налаштовується в інспекторі.",
            typeof(FadeOutEffect), new FadeOutEffect(TimeSpan.FromSeconds(1)),
            videoOnly: false, AddAsync, CanAdd, IsApplied),

        new EffectTileViewModel(
            "Корекція кольору",
            "Яскравість, контраст і насиченість. Лише для відео. Значення налаштовуються в інспекторі.",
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
                await _dialogs.ShowErrorAsync("Не вдалося додати ефект", e.Message);
            }
        }

        private void Refresh()
        {
            var clip = _timeline.SelectedClip;

            Status = clip is null
                ? "Виберіть кліп на таймлайні, щоб додати ефект."
                : _timeline.CanEdit(clip)
                    ? $"Ефект додасться до: {clip.Name}"
                    : $"Доріжка кліпа «{clip.Name}» заблокована.";

            foreach (var tile in Items)
                tile.Refresh();
        }
    }
}
