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
using System.ComponentModel;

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
            Assets.CollectionChanged += (_, _) =>
            {
                OnPropertyChanged(nameof(IsEmpty));
                NotifyMissing();
            };

            _session.Changed += SyncAssets;
            SyncAssets();
        }

        public int MissingCount => Assets.Count(a => a.IsMissing);
        public bool HasMissing => MissingCount > 0;
        public string MissingText => $"Missing files: {MissingCount}";

        private void RefreshUsage()
        {
            var used = _session.Current?.Timeline.Tracks
                .SelectMany(t => t.Clips)
                .Where(c => !c.IsObject)
                .Select(c => c.AssetId)
                .ToHashSet() ?? [];

            foreach (var tile in Assets)
                tile.IsUsed = used.Contains(tile.Id);
        }

        private void NotifyMissing()
        {
            OnPropertyChanged(nameof(MissingCount));
            OnPropertyChanged(nameof(HasMissing));
            OnPropertyChanged(nameof(MissingText));
        }

        private void OnTileChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(MediaAssetViewModel.IsMissing))
                NotifyMissing();
        }

        [RelayCommand]
        private Task CheckFilesAsync() =>
            Task.WhenAll(Assets.ToList().Select(tile => tile.CheckFileAsync()));

        [RelayCommand]
        private async Task FindInFolderAsync()
        {
            var folder = await _files.PickFolderAsync("Folder containing missing files", null);
            if (folder is null) return;

            var relinked = await RelinkMissingInAsync(folder);

            if (relinked == 0)
            {
                await _dialogs.ShowMessageAsync(
                    "No Files Found", "The selected folder and its subfolders do not contain any of the missing files.");
            }
        }

        private async Task RelinkAsync(MediaAssetViewModel tile)
        {
            var path = await _files.PickMediaFileAsync(
                $"Find File “{tile.FileName}”", Path.GetDirectoryName(tile.FilePath));
            if (path is null) return;

            try
            {
                await _media.RelinkAsync(tile.Id, path);
            }
            catch (Exception e)
            {
                await _dialogs.ShowErrorAsync("Could Not Relink File", e.Message);
                return;
            }

            // Файли, що лежали поруч, шукаємо автоматично
            if (Path.GetDirectoryName(path) is { Length: > 0 } folder)
                await RelinkMissingInAsync(folder);
        }
        
        private async Task<int> RelinkMissingInAsync(string folder)
        {
            if (_session.Current is not { } project) return 0;

            var candidates = project.Assets.Select(a => (a.Id, a.FileName, a.FilePath)).ToList();

            var missing = await Task.Run(() =>
                candidates.Where(c => !File.Exists(c.FilePath)).ToList());

            var relinked = 0;
            var errors = new List<string>();

            foreach (var (id, name, _) in missing)
            {
                var found = await Task.Run(() => FindFile(folder, name));
                if (found is null) continue;

                try
                {
                    await _media.RelinkAsync(id, found);
                    relinked++;
                }
                catch (Exception e)
                {
                    errors.Add($"{name}: {e.Message}");
                }
            }

            if (errors.Count > 0)
                await _dialogs.ShowErrorAsync("Could Not Relink Some Files", string.Join(Environment.NewLine, errors));

            return relinked;
        }

        private static string? FindFile(string folder, string fileName)
        {
            try
            {
                var options = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true };
                return Directory.EnumerateFiles(folder, fileName, options).FirstOrDefault();
            }
            catch
            {
                return null;
            }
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
                var existing = Assets.FirstOrDefault(vm => vm.Id == asset.Id);

                if (existing is not null &&
                    string.Equals(existing.FilePath, asset.FilePath, StringComparison.OrdinalIgnoreCase))
                    continue;
                
                var index = existing is null ? Assets.Count : Assets.IndexOf(existing);
                if (existing is not null) Assets.RemoveAt(index);

                var tile = new MediaAssetViewModel(asset, _thumbnails, RemoveAsync, AddToTimelineAsync, RelinkAsync)
                {
                    ProxyRetry = RetryProxy
                };
                tile.UpdateProxy(_proxies.GetStatus(asset));
                tile.PropertyChanged += OnTileChanged;

                Assets.Insert(index, tile);
                _ = tile.LoadThumbnailAsync(); 
                _ = tile.CheckFileAsync();
            }

            if (SelectedAsset is not null && !Assets.Contains(SelectedAsset))
                SelectedAsset = null;

            RefreshUsage();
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
