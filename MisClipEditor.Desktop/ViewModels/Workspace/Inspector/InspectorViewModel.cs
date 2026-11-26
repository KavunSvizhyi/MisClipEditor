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
using System.Collections.ObjectModel;
using System.Globalization;
using System.Diagnostics;

namespace MisClipEditor.Desktop.ViewModels.Workspace.Inspector
{
    public sealed partial class InspectorViewModel : ViewModelBase
    {
        private readonly TimelineViewModel _timeline;
        private readonly ClipService _clips;
        private readonly IDialogService _dialogs;

        private bool _syncing;   
        private InspectorSectionKind _preferred = InspectorSectionKind.Transform;

        public InspectorViewModel(
            TimelineViewModel timeline, ClipService clips, IDialogService dialogs,
            ClipTransformViewModel transform, ObjectInspectorViewModel objectEditor)
        {
            _timeline = timeline;
            _clips = clips;
            _dialogs = dialogs;

            Transform = transform;
            ObjectEditor = objectEditor;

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
            SpeedParameter = new EffectParameterViewModel(
                "Speed", SpeedLimits.Min * 100, SpeedLimits.Max * 100, 1, 100, 100,
                false, v => $"{v / 100:0.##}x", v => _ = SetSpeedAsync(Math.Round(v) / 100));
            TransitionDurationParameter = new EffectParameterViewModel(
                "Duration", 0.1, 4, 0.1, 1, 1, false, v => $"{v:0.0} s",
                v => _ = UpdateTransitionAsync(null, TimeSpan.FromSeconds(Math.Round(v, 1))))
                        { ShowReset = false };

            CropLeftParameter = CropParameter("Left", CropSide.Left, transform);
            CropTopParameter = CropParameter("Top", CropSide.Top, transform);
            CropRightParameter = CropParameter("Right", CropSide.Right, transform);
            CropBottomParameter = CropParameter("Bottom", CropSide.Bottom, transform);

            ObjectItem = new InspectorSectionItemViewModel(InspectorSectionKind.Object, "Object", "Icon.Objects", SelectSection);
            TransformItem = new InspectorSectionItemViewModel(InspectorSectionKind.Transform, "Transform", "Icon.Transform", SelectSection);
            CropItem = new InspectorSectionItemViewModel(InspectorSectionKind.Crop, "Crop", "Icon.Crop", SelectSection);
            AnimationItem = new InspectorSectionItemViewModel(InspectorSectionKind.Animation, "Animation", "Icon.Keyframe", SelectSection);
            AudioItem = new InspectorSectionItemViewModel(InspectorSectionKind.Audio, "Audio", "Icon.Audio", SelectSection);
            EffectsItem = new InspectorSectionItemViewModel(InspectorSectionKind.Effects, "Effects", "Icon.Effects", SelectSection);
            SpeedItem = new InspectorSectionItemViewModel(InspectorSectionKind.Speed, "Speed", "Icon.Speed", SelectSection);
            TransitionItem = new InspectorSectionItemViewModel(InspectorSectionKind.Transition, "Transition", "Icon.Transitions", SelectSection);
            Items = [ObjectItem, TransformItem, CropItem, AnimationItem, SpeedItem, TransitionItem, AudioItem, EffectsItem];

            Effects.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasEffects));

            _timeline.SelectionChanged += Refresh;
            _timeline.Synced += Refresh;
            transform.Corrected += Refresh;
            transform.PoseChanged += RefreshTransformSliders;

            Refresh();
        }

        public EffectParameterViewModel SpeedParameter { get; }
        public InspectorSectionItemViewModel SpeedItem { get; }

        public ClipTransformViewModel Transform { get; }
        public ObjectInspectorViewModel ObjectEditor { get; }

        public EffectParameterViewModel TransformX { get; }
        public EffectParameterViewModel TransformY { get; }
        public EffectParameterViewModel TransformScale { get; }
        public EffectParameterViewModel TransformRotation { get; }
        public EffectParameterViewModel TransformOpacity { get; }
        public EffectParameterViewModel CropLeftParameter { get; }
        public EffectParameterViewModel CropTopParameter { get; }
        public EffectParameterViewModel CropRightParameter { get; }
        public EffectParameterViewModel CropBottomParameter { get; }

        public InspectorSectionItemViewModel ObjectItem { get; }
        public InspectorSectionItemViewModel TransformItem { get; }
        public InspectorSectionItemViewModel CropItem { get; }
        public InspectorSectionItemViewModel AnimationItem { get; }
        public InspectorSectionItemViewModel AudioItem { get; }
        public InspectorSectionItemViewModel EffectsItem { get; }
        public IReadOnlyList<InspectorSectionItemViewModel> Items { get; }

        public ObservableCollection<EffectItemViewModel> Effects { get; } = [];
        public bool HasEffects => Effects.Count > 0;

        public InspectorSectionItemViewModel TransitionItem { get; }
        public EffectParameterViewModel TransitionDurationParameter { get; }
        public IReadOnlyList<TransitionOption> TransitionTypes { get; } = TransitionCatalog.All;

        public InspectorSectionKind SelectedSection { get; private set; } = InspectorSectionKind.Transform;

        [ObservableProperty]
        private TransitionOption? _selectedTransitionType;

        [ObservableProperty]
        private bool _showTransitionType;

        [ObservableProperty]
        private string _transitionHint = string.Empty;

        partial void OnSelectedTransitionTypeChanged(TransitionOption? value)
        {
            if (_syncing || value is null) return;
            _ = UpdateTransitionAsync(value.Type, null);
        }

        [RelayCommand]
        private async Task RemoveTransitionAsync()
        {
            if (_timeline.SelectedClip is not { Transition: not null } clip) return;

            try
            {
                _clips.RemoveTransition(clip.TrackId, clip.Id);
            }
            catch (DomainException e)
            {
                await _dialogs.ShowErrorAsync("Could not remove the transition", e.Message);
            }
        }

        private async Task UpdateTransitionAsync(TransitionType? type, TimeSpan? duration)
        {
            if (_timeline.SelectedClip is not { Transition: { } state } clip) return;

            var newType = type ?? state.Type;
            var newDuration = duration ?? state.Duration;
            if (newType == state.Type && (newDuration - state.Duration).Duration() < TimeSpan.FromMilliseconds(5)) return;

            try
            {
                _clips.UpdateTransition(clip.TrackId, clip.Id, newType, newDuration);
            }
            catch (DomainException e)
            {
                await _dialogs.ShowErrorAsync("Could not change the transition", e.Message);
                Refresh();   
            }
        }

        private void RefreshTransition(ClipViewModel? clip)
        {
            var state = clip?.Transition;

            var maxSeconds = state is null ? 4 : Math.Max(0.1, Math.Floor(state.Max.TotalSeconds * 10) / 10);
            TransitionDurationParameter.SetMaximum(maxSeconds);
            TransitionDurationParameter.SetFromModel(state is null ? 1 : Math.Round(state.Duration.TotalSeconds, 1));
            TransitionDurationParameter.IsEditable = IsEditable && state is not null;

            ShowTransitionType = clip is { IsAudio: false };

            if (state is not null)
                SelectedTransitionType = TransitionTypes.FirstOrDefault(t => t.Type == state.Type);

            TransitionHint = state is null
                ? string.Empty
                : $"The longest possible transition here is {state.Max.TotalSeconds:0.0} s (the shorter of the two clips). The transition is centered on the joint. If a clip has no spare material beyond its trimmed range, its first or last frame is held during the transition.";

            if (state is not null)
                Trace.WriteLine($"[Transition] editable={IsEditable}, duration={state.Duration.TotalSeconds:0.00}s, max={state.Max.TotalSeconds:0.00}s");
        }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsPanelVisible))]
        private bool _hasClip;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsPanelVisible))]
        private bool _hasSections;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsPanelVisible))]
        private bool _isPanelOpen = true;

        [ObservableProperty]
        private string _sectionTitle = string.Empty;

        [ObservableProperty]
        private string _clipName = string.Empty;

        [ObservableProperty]
        private string _clipInfo = string.Empty;

        [ObservableProperty]
        private bool _isEditable;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(VolumeText))]
        private double _volumePercent = 100;

        public bool IsPanelVisible => HasClip && HasSections && IsPanelOpen;

        public string VolumeText => $"{VolumePercent:0}%";

        partial void OnIsPanelOpenChanged(bool value) => UpdateSections();

        public void SelectSection(InspectorSectionKind kind)
        {
            if (IsPanelOpen && SelectedSection == kind)
            {
                IsPanelOpen = false;
                return;
            }

            _preferred = kind;
            IsPanelOpen = true;
            UpdateSections();
        }

        [RelayCommand]
        private void ClosePanel() => IsPanelOpen = false;

        [RelayCommand]
        private void SetSpeedPreset(string value) =>
            SpeedParameter.Value = double.Parse(value, CultureInfo.InvariantCulture) * 100;

        private async Task SetSpeedAsync(double speed)
        {
            if (_timeline.SelectedClip is not { } clip) return;
            if (Math.Abs(clip.Speed - speed) < 1e-9) return;

            try
            {
                _clips.SetSpeed(clip.TrackId, clip.Id, speed);
            }
            catch (DomainException e)
            {
                await _dialogs.ShowErrorAsync("Could not change the speed", e.Message);
                Refresh();  
            }
        }

        private void RefreshSpeed(ClipViewModel? clip)
        {
            SpeedParameter.SetFromModel(Math.Round((clip?.Speed ?? 1) * 100));
            SpeedParameter.IsEditable = IsEditable;
        }

        private static bool IsAvailable(InspectorSectionKind kind, IReadOnlyList<ClipViewModel> clips)
        {
            if (clips.Count == 0) return false;

            var single = clips.Count == 1 ? clips[0] : null;

            return kind switch
            {
                InspectorSectionKind.Object => single is { IsObject: true },
                InspectorSectionKind.Transform or InspectorSectionKind.Crop or InspectorSectionKind.Animation => single is { IsVisual: true },
                InspectorSectionKind.Audio => clips.All(c => c.HasAudio),
                InspectorSectionKind.Speed => single is { IsObject: false, IsStill: false },
                InspectorSectionKind.Transition => single is { HasTransition: true },
                _ => single is not null
            };
        }

        private void UpdateSections()
        {
            var clips = _timeline.SelectedClips;

            foreach (var item in Items)
                item.IsAvailable = IsAvailable(item.Kind, clips);

            var current = Items.FirstOrDefault(i => i.Kind == _preferred && i.IsAvailable)
                          ?? Items.FirstOrDefault(i => i.IsAvailable);

            HasSections = current is not null;
            SectionTitle = current?.Title ?? string.Empty;
            if (current is not null) SelectedSection = current.Kind;

            foreach (var item in Items)
            {
                item.IsSelected = ReferenceEquals(item, current);
                item.IsHighlighted = item.IsSelected && IsPanelOpen;
            }
        }

        partial void OnVolumePercentChanged(double value)
        {
            if (_syncing || _timeline.SelectedClips.Count == 0) return;
            _ = SetVolumeAsync(_timeline.SelectedClips.ToList(), Math.Round(value) / 100);
        }

        [RelayCommand]
        private void ResetVolume() => VolumePercent = 100;

        private async Task SetVolumeAsync(IReadOnlyList<ClipViewModel> clips, double volume)
        {
            if (clips.All(c => Math.Abs(c.Volume - volume) < 1e-9)) return;

            try
            {
                _clips.SetVolumeMany(clips.Select(c => new ClipRef(c.TrackId, c.Id)).ToList(), volume);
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
            var clips = _timeline.SelectedClips;
            var single = _timeline.SelectedClip;

            _syncing = true;
            try
            {
                HasClip = clips.Count > 0;

                ClipName = single?.Name ?? (clips.Count > 1 ? $"{clips.Count} clips selected" : string.Empty);
                ClipInfo = single is not null
                    ? $"{single.KindText} · start {TimeFormat.Short(single.Start)} · {single.DurationText}"
                    : string.Join(" · ", clips.GroupBy(c => c.KindText).Select(g => $"{g.Count()} {g.Key.ToLowerInvariant()}"));

                IsEditable = clips.Count > 0 && clips.All(_timeline.CanEdit);

                var volume = clips.FirstOrDefault(c => c.HasAudio)?.Volume ?? 1;
                var percent = Math.Round(volume * 100);
                if (Math.Abs(VolumePercent - percent) > 0.01)
                    VolumePercent = percent;

                RebuildEffects(single);
                RefreshTransformSliders();
                RefreshSpeed(single);
                RefreshTransition(single);
                UpdateSections();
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

        private static EffectParameterViewModel CropParameter(string label, CropSide side, ClipTransformViewModel transform) =>
            new(label, 0, TransformLimits.MaxCrop * 100, 0.1, 0, 0, false, PlainPercent, v => transform.SetCrop(side, v / 100));

        private static string SignedPercent(double value) => $"{value:+0.#;-0.#;0}%";
        private static string PlainPercent(double value) => $"{value:0.#}%";
        private static string Degrees(double value) => $"{value:+0.#;-0.#;0}°";
    }
}