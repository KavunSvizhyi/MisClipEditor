using MisClipEditor.Desktop.ViewModels.Workspace.Panels;
using Avalonia;

namespace MisClipEditor.Desktop.Views.Workspace
{
    internal static class AssetDragHub
    {
        public static MediaAssetViewModel? Asset { get; private set; }

        public static event Action<Point, bool>? Moved;
        public static event Action? Dropped;
        public static event Action? Cancelled;

        public static void Begin(MediaAssetViewModel asset) => Asset = asset;

        public static void Move(Point windowPoint, bool snap) => Moved?.Invoke(windowPoint, snap);

        public static void Drop()
        {
            try { Dropped?.Invoke(); }
            finally { Asset = null; }
        }

        public static void Cancel()
        {
            Cancelled?.Invoke();
            Asset = null;
        }
    }
}
