using CommunityToolkit.Mvvm.ComponentModel;
using MisClipEditor.Application.Services;
using MisClipEditor.Desktop.Services.Contracts;
using MisClipEditor.Desktop.ViewModels.Workspace.Timeline;
using MisClipEditor.Domain.Common;
using MisClipEditor.Domain.Effects;
using System;
using System.Collections.Generic;
using System.Net.NetworkInformation;
using System.Text;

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

            Groups = BuildGroups();

            _timeline.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(TimelineViewModel.SelectedClip)) Refresh();
            };
            _timeline.Synced += Refresh;
            Refresh();
        }

        public IReadOnlyList<EffectGroupViewModel> Groups { get; }

        [ObservableProperty]
        private string _status = string.Empty;

        private IReadOnlyList<EffectGroupViewModel> BuildGroups()
        {
            static TimeSpan S(double seconds) => TimeSpan.FromSeconds(seconds);

            EffectPresetViewModel Preset(string title, string description, ClipEffect effect, bool videoOnly = false) =>
                new(title, description, effect, videoOnly, ApplyAsync, CanApply);

            return
            [
                new EffectGroupViewModel("Fade in", "Smooth appearance: picture and sound.",
            [
                Preset("0,5 s", "Fade in in 0,5 seconds", new FadeInEffect(S(0.5))),
                Preset("1 s", "Fade in in 1 second", new FadeInEffect(S(1))),
                Preset("2 s", "Fade in in 2 seconds", new FadeInEffect(S(2)))
            ]),

            new EffectGroupViewModel("Fade out", "Smooth disappearance: picture and sound.",
            [
                Preset("0,5 s", "Fade out in 0,5 seconds", new FadeOutEffect(S(0.5))),
                Preset("1 s", "Fade out in 1 second", new FadeOutEffect(S(1))),
                Preset("2 s", "Fade out in 2 seconds", new FadeOutEffect(S(2)))
            ]),

            new EffectGroupViewModel("Color", "Video only. The new preset fully replaces the previous one.",
            [
                Preset("Яскравіше", "Яскравість +0,15", new ColorAdjustEffect(Brightness: 0.15), videoOnly: true),
                Preset("Темніше", "Яскравість −0,15", new ColorAdjustEffect(Brightness: -0.15), videoOnly: true),
                Preset("Контрастніше", "Контраст ×1,3", new ColorAdjustEffect(Contrast: 1.3), videoOnly: true),
                Preset("Насичено", "Насиченість ×1,5", new ColorAdjustEffect(Saturation: 1.5), videoOnly: true),
                Preset("Чорно-біле", "Насиченість 0", new ColorAdjustEffect(Saturation: 0), videoOnly: true)
            ])
            ];
        }

        private bool CanApply(EffectPresetViewModel preset) =>
            _timeline.SelectedClip is { } clip
            && _timeline.CanEdit(clip)
            && (!preset.VideoOnly || clip.IsVideo);

        private async Task ApplyAsync(EffectPresetViewModel preset)
        {
            if (_timeline.SelectedClip is not { } clip) return;

            try
            {
                _clips.ApplyEffect(clip.TrackId, clip.Id, preset.Effect); 
            }
            catch (DomainException e)
            {
                await _dialogs.ShowErrorAsync("Не вдалося застосувати ефект", e.Message);
            }
        }

        private void Refresh()
        {
            var clip = _timeline.SelectedClip;

            Status = clip is null
                ? "Виберіть кліп на таймлайні, щоб застосувати ефект."
                : _timeline.CanEdit(clip)
                    ? $"Застосовується до: {clip.Name}"
                    : $"Доріжка кліпа «{clip.Name}» заблокована.";

            foreach (var preset in Groups.SelectMany(g => g.Items))
                preset.RefreshAvailability();
        }
    }
}
