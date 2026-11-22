using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MisClipEditor.Application.Services;
using MisClipEditor.Domain.Projects;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;
using System.Xml.Linq;

namespace MisClipEditor.Desktop.ViewModels.Workspace.Timeline
{
    public sealed partial class TrackViewModel : ViewModelBase
    {
        private readonly TrackService _tracks;
        private readonly Action<ClipViewModel> _selectClip;
        private readonly Func<TrackViewModel, Task> _remove;

        public TrackViewModel(
            Track track, TrackService tracks, 
            Action<ClipViewModel> selectClip,
            Func<TrackViewModel, Task> remove)
        {
            Id = track.Id;
            Kind = track.Kind;
            _tracks = tracks;
            _selectClip = selectClip;
            _remove = remove;
        }

        public Guid Id { get; }
        public TrackKind Kind { get; }
        public bool IsText => Kind == TrackKind.Text;
        public string KindText => Kind switch
        {
            TrackKind.Video => "Video",
            TrackKind.Text => "Text",
            _ => "Audio"
        };

        [ObservableProperty]
        private string _name = string.Empty;

        [ObservableProperty]
        private bool _isMuted;

        [ObservableProperty]
        private bool _isLocked;

        [ObservableProperty]
        private bool _isRenaming;

        [ObservableProperty]
        private string _renameText = string.Empty;

        [RelayCommand]
        private void BeginRename()
        {
            RenameText = Name;
            IsRenaming = true;
        }

        [RelayCommand]
        private void CommitRename()
        {
            if (!IsRenaming) return;
            IsRenaming = false;

            var name = RenameText.Trim();
            if (name.Length == 0 || name == Name) return;

            _tracks.Update(Id, name: name);   
        }

        [RelayCommand]
        private void CancelRename() => IsRenaming = false;

        public ObservableCollection<ClipViewModel> Clips { get; } = [];

        [RelayCommand]
        private void ToggleMute() => _tracks.Update(Id, isMuted: !IsMuted);

        [RelayCommand]
        private void ToggleLock() => _tracks.Update(Id, isLocked: !IsLocked);

        [RelayCommand]
        private Task Remove() => _remove(this);

        public void Sync(Track track, VideoProject project, double pixelsPerSecond)
        {
            Name = track.Name;
            IsMuted = track.IsMuted;
            IsLocked = track.IsLocked;

            for (var i = Clips.Count - 1; i >= 0; i--)
            {
                var id = Clips[i].Id;
                if (track.Clips.All(c => c.Id != id))
                    Clips.RemoveAt(i);
            }

            foreach (var clip in track.Clips)
            {
                var source = ClipSource.Describe(clip, project);

                var existing = Clips.FirstOrDefault(c => c.Id == clip.Id);
                if (existing is not null)
                {
                    existing.Refresh(clip, source);
                    continue;
                }

                Clips.Add(new ClipViewModel(clip, Id, Kind, source, pixelsPerSecond, _selectClip));
            }
        }

        public void SetPixelsPerSecond(double pixelsPerSecond)
        {
            foreach (var clip in Clips)
                clip.PixelsPerSecond = pixelsPerSecond;
        }
    }
}
