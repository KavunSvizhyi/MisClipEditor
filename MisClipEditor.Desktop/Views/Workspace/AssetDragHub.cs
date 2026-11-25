using Avalonia;
using MisClipEditor.Desktop.ViewModels.Workspace.Panels;
using MisClipEditor.Desktop.ViewModels.Workspace.Timeline;

namespace MisClipEditor.Desktop.Views.Workspace
{
    internal static class AssetDragHub
    {
        public static TimelineDragItem? Item { get; private set; }
        public static event Action<Point, bool>? Moved;
        public static event Action? Dropped;
        public static event Action? Cancelled;

        public static void Begin(TimelineDragItem item) => Item = item;

        public static void Move(Point windowPoint, bool snap) => Moved?.Invoke(windowPoint, snap);

        public static void Drop()
        {
            try { Dropped?.Invoke(); }
            finally { Item = null; }
        }

        public static void Cancel()
        {
            Cancelled?.Invoke();
            Item = null;
        }
    }
}
