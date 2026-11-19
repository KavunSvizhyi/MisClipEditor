using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MisClipEditor.Application.Services;
using MisClipEditor.Desktop.Formatting;
using MisClipEditor.Desktop.Services.Contracts;
using MisClipEditor.Desktop.ViewModels.Workspace.Timeline;
using MisClipEditor.Domain.Common;
using MisClipEditor.Domain.Effects;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;

namespace MisClipEditor.Desktop.ViewModels.Workspace.Inspector
{
    public sealed partial class InspectorViewModel : ViewModelBase
    {
        private readonly TimelineViewModel _timeline;
        private readonly ClipService _clips;
        private readonly IDialogService _dialogs;

        private bool _syncing;  

        public InspectorViewModel(TimelineViewModel timeline, ClipService clips, IDialogService dialogs)
        {
            _timeline = timeline;
            _clips = clips;
            _dialogs = dialogs;

            Effects.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasEffects));

            _timeline.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(TimelineViewModel.SelectedClip)) Refresh();
            };
            _timeline.Synced += Refresh;
            Refresh();
        }

        public ObservableCollection<EffectItemViewModel> Effects { get; } = [];
        public bool HasEffects => Effects.Count > 0;

        [ObservableProperty]
        private bool _hasClip;

        [ObservableProperty]
        private string _clipName = string.Empty;

        [ObservableProperty]
        private string _clipInfo = string.Empty;

        [ObservableProperty]
        private bool _showVolume;

        [ObservableProperty]
        private bool _isEditable;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(VolumeText))]
        private double _volumePercent = 100;

        public string VolumeText => $"{VolumePercent:0}%";

        partial void OnVolumePercentChanged(double value)
        {
            if (_syncing || _timeline.SelectedClip is not { } clip) return;
            _ = SetVolumeAsync(clip, Math.Round(value) / 100);
        }

        [RelayCommand]
        private void ResetVolume() => VolumePercent = 100;

        [RelayCommand]
        private void Close() => _timeline.ClearSelectionCommand.Execute(null);

        private async Task SetVolumeAsync(ClipViewModel clip, double volume)
        {
            if (Math.Abs(clip.Volume - volume) < 1e-9) return;

            try
            {
                _clips.SetVolume(clip.TrackId, clip.Id, volume);
            }
            catch (DomainException e)
            {
                await _dialogs.ShowErrorAsync("Не вдалося змінити гучність", e.Message);
                Refresh();
            }
        }

        private async Task ApplyEffectAsync(ClipEffect effect)
        {
            if (_timeline.SelectedClip is not { } clip) return;

            try
            {
                _clips.ApplyEffect(clip.TrackId, clip.Id, effect);
            }
            catch (DomainException e)
            {
                await _dialogs.ShowErrorAsync("Не вдалося змінити ефект", e.Message);
                Refresh();
            }
        }

        private async Task RemoveEffectAsync(EffectItemViewModel item)
        {
            if (_timeline.SelectedClip is not { } clip) return;

            try
            {
                _clips.RemoveEffect(clip.TrackId, clip.Id, item.Effect);
            }
            catch (DomainException e)
            {
                await _dialogs.ShowErrorAsync("Не вдалося видалити ефект", e.Message);
            }
        }

        private void Refresh()
        {
            var clip = _timeline.SelectedClip;

            _syncing = true;
            try
            {
                HasClip = clip is not null;
                ClipName = clip?.Name ?? string.Empty;
                ClipInfo = clip is null
                    ? string.Empty
                    : $"{(clip.IsVideo ? "Відео" : "Аудіо")} · початок {TimeFormat.Short(clip.Start)} · {clip.DurationText}";
                ShowVolume = clip?.HasAudio ?? false;
                IsEditable = clip is not null && _timeline.CanEdit(clip);

                var percent = Math.Round((clip?.Volume ?? 1) * 100);
                if (Math.Abs(VolumePercent - percent) > 0.01)
                    VolumePercent = percent;

                RebuildEffects(clip);
            }
            finally
            {
                _syncing = false;
            }
        }

        private void RebuildEffects(ClipViewModel? clip)
        {
            IReadOnlyList<ClipEffect> effects = clip?.Effects ?? [];

            var sameShape = Effects.Count == effects.Count
                            && Effects.Zip(effects).All(p => p.First.Effect.GetType() == p.Second.GetType());

            if (sameShape)
            {
                for (var i = 0; i < effects.Count; i++)
                    Effects[i].Update(effects[i], IsEditable);

                return;
            }

            Effects.Clear();
            foreach (var effect in effects)
                Effects.Add(new EffectItemViewModel(effect, IsEditable, ApplyEffectAsync, RemoveEffectAsync));
        }
    }
}
