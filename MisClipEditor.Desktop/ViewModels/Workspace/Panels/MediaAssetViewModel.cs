using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MisClipEditor.Application.Abstractions;
using MisClipEditor.Desktop.Formatting;
using MisClipEditor.Desktop.Services.Contracts;
using MisClipEditor.Domain.Media;
using MisClipEditor.Domain.Projects;
using System.Reflection;

namespace MisClipEditor.Desktop.ViewModels.Workspace.Panels
{
    public sealed partial class MediaAssetViewModel(
        MediaAsset asset, 
        IThumbnailCache thumbnails, 
        Func<MediaAssetViewModel, Task> remove,
        Func<MediaAssetViewModel, Task> addToTimeline,
        Func<MediaAssetViewModel, Task> relink) : ViewModelBase
    {
        public Guid Id => asset.Id;
        public string FileName => asset.FileName;
        public string FilePath => asset.FilePath;
        public bool IsVideo => asset.Kind == MediaKind.Video;
        public bool IsImage => asset.Kind == MediaKind.Image;

        public TrackKind TargetTrack => asset.Kind == MediaKind.Audio ? TrackKind.Audio : TrackKind.Video;

        public string Duration => IsImage ? "Image" : TimeFormat.Short(asset.Duration);
        public TimeSpan Length => asset.Duration;
        public string Details => asset.Kind switch
        {
            MediaKind.Video => $"{asset.Width}×{asset.Height}",
            MediaKind.Image => $"Image · {asset.Width}×{asset.Height}",
            _ => "Audio"
        };

        public string PlaceholderIconKey => asset.Kind switch
        {
            MediaKind.Video => "Icon.Video",
            MediaKind.Image => "Icon.Image",
            _ => "Icon.Audio"
        };

        [ObservableProperty]
        private bool _isUsed;

        [ObservableProperty]
        private bool _isMissing;

        [RelayCommand]
        private Task Relink() => relink(this);

        public async Task CheckFileAsync()
        {
            var path = asset.FilePath;

            IsMissing = !await Task.Run(() => File.Exists(path));
        }

        [ObservableProperty]
        private IImage? _thumbnail;

        public async Task LoadThumbnailAsync()
        {
            if (asset.Kind == MediaKind.Audio) return;
            Thumbnail = await thumbnails.GetAsync(asset);
        }

        [RelayCommand]
        private Task Remove() => remove(this);

        [RelayCommand]
        private Task AddToTimeline() => addToTimeline(this);

        internal Action<MediaAssetViewModel>? ProxyRetry { get; init; }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(ShowProxy))]
        private string _proxyText = string.Empty;

        [ObservableProperty]
        private bool _proxyFailed;

        [ObservableProperty]
        private string? _proxyError;

        public bool ShowProxy => ProxyText.Length > 0;

        public void UpdateProxy(ProxyStatus status)
        {
            ProxyFailed = status.State == ProxyState.Failed;
            ProxyError = status.Error;
            ProxyText = status.State switch
            {
                ProxyState.Queued => "Proxy: queued",
                ProxyState.Building => $"Proxy: {status.Percent:0}%",
                ProxyState.Ready => "Proxy ready",
                ProxyState.Failed => "Proxy: failed",
                _ => string.Empty
            };
        }

        [RelayCommand]
        private void RetryProxy() => ProxyRetry?.Invoke(this);
    }
}
