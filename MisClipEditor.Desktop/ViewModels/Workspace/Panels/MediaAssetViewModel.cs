using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MisClipEditor.Desktop.Formatting;
using MisClipEditor.Desktop.Services.Contracts;
using MisClipEditor.Domain.Media;

namespace MisClipEditor.Desktop.ViewModels.Workspace.Panels
{
    public sealed partial class MediaAssetViewModel(
        MediaAsset asset, 
        IThumbnailCache thumbnails, 
        Func<MediaAssetViewModel, Task> remove,
        Func<MediaAssetViewModel, Task> addToTimeline) : ViewModelBase
    {
        public Guid Id => asset.Id;
        public string FileName => asset.FileName;
        public string FilePath => asset.FilePath;
        public bool IsVideo => asset.Kind == MediaKind.Video;

        public string Duration => TimeFormat.Short(asset.Duration);
        public TimeSpan Length => asset.Duration;
        public string Details => IsVideo ? $"{asset.Width}×{asset.Height}" : "Аудіо";

        public string PlaceholderIconKey => IsVideo ? "Icon.Video" : "Icon.Audio";

        [ObservableProperty]
        private IImage? _thumbnail;

        public async Task LoadThumbnailAsync()
        {
            if (!IsVideo) return;
            Thumbnail = await thumbnails.GetAsync(asset);
        }

        [RelayCommand]
        private Task Remove() => remove(this);

        [RelayCommand]
        private Task AddToTimeline() => addToTimeline(this);
    }
}
