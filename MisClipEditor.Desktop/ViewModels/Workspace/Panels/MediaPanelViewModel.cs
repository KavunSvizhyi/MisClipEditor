using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MisClipEditor.Application.Abstractions;
using MisClipEditor.Application.Projects;
using MisClipEditor.Application.Services;
using MisClipEditor.Desktop.Services.Contracts;
using MisClipEditor.Domain.Common;
using MisClipEditor.Domain.Projects;
using System.Collections.ObjectModel;

namespace MisClipEditor.Desktop.ViewModels.Workspace.Panels
{
    public sealed partial class MediaPanelViewModel : SidePanelViewModel
    {
        private readonly MediaService _media;
        private readonly ProjectSession _session;
        private readonly IFilePickerService _files;
        private readonly IDialogService _dialogs;
        private readonly IThumbnailCache _thumbnails;
        private readonly ClipService _clips;
        private readonly IProxyService _proxies;

        public MediaPanelViewModel(
            MediaService media,
            ClipService clips,
            ProjectSession session,
            IFilePickerService files,
            IDialogService dialogs,
            IThumbnailCache thumbnails,
            IProxyService proxies)
            : base(SidePanelKind.Media, "Imported files")
        {
            _media = media;
            _clips = clips;
            _session = session;
            _files = files;
            _dialogs = dialogs;
            _thumbnails = thumbnails;
            _proxies = proxies;

            _proxies.StatusChanged += (_, _) => Dispatcher.UIThread.Post(RefreshProxyStatus);
            Assets.CollectionChanged += (_, _) => OnPropertyChanged(nameof(IsEmpty));

            _session.Changed += SyncAssets;
            SyncAssets();
        }

        public ObservableCollection<MediaAssetViewModel> Assets { get; } = [];

        public bool IsEmpty => Assets.Count == 0;

        [ObservableProperty]
        private MediaAssetViewModel? _selectedAsset;

        [RelayCommand]
        private async Task ImportAsync()
        {
            var paths = await _files.PickMediaFilesAsync();
            if (paths.Count == 0) return;

            var errors = new List<string>();
            foreach (var path in paths)
            {
                try
                {
                    await _media.ImportAsync(path);
                }
                catch (Exception e)
                {
                    errors.Add($"{Path.GetFileName(path)}: {e.Message}");
                }
            }

            if (errors.Count > 0)
                await _dialogs.ShowErrorAsync("Could not import the file", string.Join(Environment.NewLine, errors));
        }

        private async Task AddToTimelineAsync(MediaAssetViewModel tile)
        {
            var project = _session.Require();
            var kind = tile.TargetTrack;
            var ofKind = project.Timeline.Tracks.Where(t => t.Kind == kind).ToList();

            try
            {
                if (ofKind.Count == 0)
                {
                    var gap = kind == TrackKind.Video
                        ? project.Timeline.Tracks.Count(t => t.Kind == TrackKind.Text)
                        : project.Timeline.Tracks.Count;

                    _clips.AddOnNewTrack(tile.Id, gap, TimeSpan.Zero);
                    return;
                }

                var track = ofKind.FirstOrDefault(t => !t.IsLocked);
                if (track is null)
                {
                    await _dialogs.ShowErrorAsync(
                        "Could not add clip",
                        kind == TrackKind.Video ? "All video tracks are locked." : "All audio tracks are locked.");
                    return;
                }

                _clips.Add(track.Id, tile.Id, track.Duration);  
            }
            catch (DomainException e)
            {
                await _dialogs.ShowErrorAsync("Could not add clip", e.Message);
            }
        }

        [RelayCommand]
        private Task RemoveSelectedAsync() =>
            SelectedAsset is { } asset ? RemoveAsync(asset) : Task.CompletedTask;

        private async Task RemoveAsync(MediaAssetViewModel asset)
        {
            try
            {
                _media.Remove(asset.Id);   
            }
            catch (DomainException e)
            {
                await _dialogs.ShowErrorAsync("Could not delete the file", e.Message);
            }
        }

        private void SyncAssets()
        {
            IReadOnlyList<Domain.Media.MediaAsset> assets = _session.Current?.Assets ?? [];

            for (var i = Assets.Count - 1; i >= 0; i--)
            {
                var id = Assets[i].Id;
                if (assets.All(a => a.Id != id))
                    Assets.RemoveAt(i);
            }

            foreach (var asset in assets)
            {
                if (Assets.Any(vm => vm.Id == asset.Id)) continue;

                var tile = new MediaAssetViewModel(asset, _thumbnails, RemoveAsync, AddToTimelineAsync)
                {
                    ProxyRetry = RetryProxy
                };
                tile.UpdateProxy(_proxies.GetStatus(asset));
                Assets.Add(tile);
                _ = tile.LoadThumbnailAsync();
            }

            if (SelectedAsset is not null && !Assets.Contains(SelectedAsset))
                SelectedAsset = null;
        }

        private void RefreshProxyStatus()
        {
            if (_session.Current is not { } project) return;

            foreach (var tile in Assets)
            {
                if (project.Assets.FirstOrDefault(a => a.Id == tile.Id) is { } asset)
                    tile.UpdateProxy(_proxies.GetStatus(asset));
            }
        }

        private void RetryProxy(MediaAssetViewModel tile)
        {
            if (_session.Current?.Assets.FirstOrDefault(a => a.Id == tile.Id) is { } asset)
                _proxies.Retry(asset);
        }
    }
}
