using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MisClipEditor.Application.Projects;
using MisClipEditor.Application.Services;
using MisClipEditor.Desktop.Services.Contracts;
using MisClipEditor.Domain.Common;

namespace MisClipEditor.Desktop.ViewModels.Workspace.Panels
{
    public sealed partial class MediaPanelViewModel : SidePanelViewModel
    {
        private readonly MediaService _media;
        private readonly ProjectSession _session;
        private readonly IFilePickerService _files;
        private readonly IDialogService _dialogs;
        private readonly IThumbnailCache _thumbnails;

        public MediaPanelViewModel(
            MediaService media,
            ProjectSession session,
            IFilePickerService files,
            IDialogService dialogs,
            IThumbnailCache thumbnails)
            : base(SidePanelKind.Media, "Imported files")
        {
            _media = media;
            _session = session;
            _files = files;
            _dialogs = dialogs;
            _thumbnails = thumbnails;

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

                var tile = new MediaAssetViewModel(asset, _thumbnails, RemoveAsync);
                Assets.Add(tile);
                _ = tile.LoadThumbnailAsync();  
            }

            if (SelectedAsset is not null && !Assets.Contains(SelectedAsset))
                SelectedAsset = null;
        }
    }
}
