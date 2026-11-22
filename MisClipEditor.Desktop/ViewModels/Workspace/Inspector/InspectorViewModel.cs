using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MisClipEditor.Application.Services;
using MisClipEditor.Desktop.Formatting;
using MisClipEditor.Desktop.Services.Contracts;
using MisClipEditor.Desktop.ViewModels.Workspace.Player;
using MisClipEditor.Desktop.ViewModels.Workspace.Timeline;
using MisClipEditor.Domain.Common;
using MisClipEditor.Domain.Effects;
using MisClipEditor.Domain.Projects;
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

        public InspectorViewModel(
            TimelineViewModel timeline, 
            ClipService clips, 
            IDialogService dialogs, 
            ClipTransformViewModel transform, 
            ObjectInspectorViewModel objectEditor)
        {
            _timeline = timeline;
            _clips = clips;
            _dialogs = dialogs;
            ObjectEditor = objectEditor;

            Transform = transform;
            TransformX = new EffectParameterViewModel(
                "Position X", -TransformLimits.MaxOffset * 100, TransformLimits.MaxOffset * 100, 0.1, 0, 0,
                false, SignedPercent, v => transform.SetX(v / 100));
            TransformY = new EffectParameterViewModel(
                "Position Y", -TransformLimits.MaxOffset * 100, TransformLimits.MaxOffset * 100, 0.1, 0, 0,
                false, SignedPercent, v => transform.SetY(v / 100));
            TransformScale = new EffectParameterViewModel(
                "Scale", TransformLimits.MinScale * 100, TransformLimits.MaxScale * 100, 0.1, 100, 100,
                false, PlainPercent, v => transform.SetScale(v / 100));

            TransformRotation = new EffectParameterViewModel(
                "Rotation", -TransformLimits.MaxRotation, TransformLimits.MaxRotation, 0.1, 0, 0,
                false, Degrees, v => transform.SetRotation(v));
            TransformOpacity = new EffectParameterViewModel(
                "Opacity", TransformLimits.MinOpacity * 100, TransformLimits.MaxOpacity * 100, 1, 100, 100,
                false, PlainPercent, v => transform.SetOpacity(v / 100));

            CropLeftParameter = CropParameter("Left", CropSide.Left, transform);
            CropTopParameter = CropParameter("Top", CropSide.Top, transform);
            CropRightParameter = CropParameter("Right", CropSide.Right, transform);
            CropBottomParameter = CropParameter("Bottom", CropSide.Bottom, transform);

            Effects.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasEffects));

            _timeline.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(TimelineViewModel.SelectedClip)) Refresh();
            };

            _timeline.Synced += Refresh;
            transform.Corrected += Refresh;
            transform.PoseChanged += RefreshTransformSliders;
            Refresh();
        }

        public ClipTransformViewModel Transform { get; }
        public EffectParameterViewModel TransformX { get; }
        public EffectParameterViewModel TransformY { get; }
        public EffectParameterViewModel TransformScale { get; }
        public EffectParameterViewModel TransformRotation { get; }
        public EffectParameterViewModel TransformOpacity { get; }
        public EffectParameterViewModel CropLeftParameter { get; }
        public EffectParameterViewModel CropTopParameter { get; }
        public EffectParameterViewModel CropRightParameter { get; }
        public EffectParameterViewModel CropBottomParameter { get; }
        public ObjectInspectorViewModel ObjectEditor { get; }

        public ObservableCollection<EffectItemViewModel> Effects { get; } = [];
        public bool HasEffects => Effects.Count > 0;

        [ObservableProperty]
        private bool _showTransform;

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
                await _dialogs.ShowErrorAsync("Could not change volume", e.Message);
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
                await _dialogs.ShowErrorAsync("Could not change effect", e.Message);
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
                await _dialogs.ShowErrorAsync("Could not remove effect", e.Message);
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
                    : $"{clip.KindText} · start {TimeFormat.Short(clip.Start)} · {clip.DurationText}";
                ShowVolume = clip?.HasAudio ?? false;
                IsEditable = clip is not null && _timeline.CanEdit(clip);

                var percent = Math.Round((clip?.Volume ?? 1) * 100);
                if (Math.Abs(VolumePercent - percent) > 0.01)
                    VolumePercent = percent;

                RebuildEffects(clip);

                ShowTransform = clip is { IsVisual: true };
                RefreshTransformSliders();
            }
            finally
            {
                _syncing = false;
            }
        }

        private void RefreshTransformSliders()
        {
            if (!Transform.IsAvailable) return;

            TransformX.SetFromModel(Math.Round(Transform.X * 100, 1));
            TransformY.SetFromModel(Math.Round(Transform.Y * 100, 1));
            TransformScale.SetFromModel(Math.Round(Transform.Scale * 100, 1));
            TransformRotation.SetFromModel(Math.Round(Transform.Rotation, 1));
            TransformOpacity.SetFromModel(Math.Round(Transform.Opacity * 100));
            CropLeftParameter.SetFromModel(Math.Round(Transform.CropLeft * 100, 1));
            CropTopParameter.SetFromModel(Math.Round(Transform.CropTop * 100, 1));
            CropRightParameter.SetFromModel(Math.Round(Transform.CropRight * 100, 1));
            CropBottomParameter.SetFromModel(Math.Round(Transform.CropBottom * 100, 1));

            foreach (var parameter in new[] { TransformX, TransformY, TransformScale, TransformRotation, TransformOpacity })
                parameter.IsEditable = Transform.CanEditPose;

            foreach (var parameter in new[] { CropLeftParameter, CropTopParameter, CropRightParameter, CropBottomParameter })
                parameter.IsEditable = Transform.IsEditable;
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

        private static string SignedPercent(double value) => $"{value:+0.#;-0.#;0}%";
        private static string PlainPercent(double value) => $"{value:0.#}%";
        private static string Degrees(double value) => $"{value:+0.#;-0.#;0}°";
        private static EffectParameterViewModel CropParameter(
            string label, CropSide side, ClipTransformViewModel transform) =>
                new(label, 0, TransformLimits.MaxCrop * 100, 0.1, 0, 0,
                    false, PlainPercent, v => transform.SetCrop(side, v / 100));
    }
}
