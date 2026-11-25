using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using MisClipEditor.Desktop.ViewModels.Workspace.Panels;
using MisClipEditor.Desktop.ViewModels.Workspace.Timeline;

namespace MisClipEditor.Desktop.Views.Workspace.Panels
{
    public partial class MediaPanelView : UserControl
    {
        private const double DragThreshold = 6;

        private MediaAssetViewModel? _pressed;
        private Point _pressPoint;
        private bool _dragging;

        public MediaPanelView()
        {
            InitializeComponent();

            AssetList.AddHandler(PointerPressedEvent, OnPointerPressed, RoutingStrategies.Tunnel);
            AssetList.PointerMoved += OnPointerMoved;
            AssetList.PointerReleased += OnPointerReleased;
            AssetList.PointerCaptureLost += (_, _) =>
            {
                if (!_dragging) return;
                EndDrag();
                AssetDragHub.Cancel();
            };
        }

        private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
        {
            _pressed = null;
            if (!e.GetCurrentPoint(AssetList).Properties.IsLeftButtonPressed) return;

            var item = (e.Source as Visual)?.FindAncestorOfType<ListBoxItem>(includeSelf: true);
            _pressed = item?.DataContext as MediaAssetViewModel;
            _pressPoint = e.GetPosition(this);
        }

        private void OnPointerMoved(object? sender, PointerEventArgs e)
        {
            if (_pressed is null) return;

            if (!e.GetCurrentPoint(AssetList).Properties.IsLeftButtonPressed)
            {
                EndDrag();
                return;
            }

            if (!_dragging)
            {
                var position = e.GetPosition(this);
                if (Math.Abs(position.X - _pressPoint.X) < DragThreshold &&
                    Math.Abs(position.Y - _pressPoint.Y) < DragThreshold)
                    return;

                _dragging = true;
                AssetDragHub.Begin(new AssetDragItem(_pressed));
                e.Pointer.Capture(AssetList);
                AssetList.Cursor = new Cursor(StandardCursorType.DragCopy);
            }

            if (TopLevel.GetTopLevel(this) is { } top)
                AssetDragHub.Move(e.GetPosition(top), snap: !e.KeyModifiers.HasFlag(KeyModifiers.Alt));
        }

        private void OnPointerReleased(object? sender, PointerReleasedEventArgs e)
        {
            var wasDragging = _dragging;
            EndDrag();

            if (!wasDragging) return;

            e.Pointer.Capture(null);
            AssetDragHub.Drop();
        }

        private void EndDrag()
        {
            _pressed = null;
            _dragging = false;
            AssetList.Cursor = null;
        }
    }
}