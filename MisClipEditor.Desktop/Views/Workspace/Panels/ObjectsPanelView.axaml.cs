using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using MisClipEditor.Desktop.ViewModels.Workspace.Panels;
using MisClipEditor.Desktop.ViewModels.Workspace.Timeline;

namespace MisClipEditor.Desktop.Views.Workspace.Panels
{
    public partial class ObjectsPanelView : UserControl
    {
        private const double DragThreshold = 6;

        private ObjectCardViewModel? _pressed;
        private Point _pressPoint;
        private bool _dragging;

        public ObjectsPanelView()
        {
            InitializeComponent();

            CardList.AddHandler(PointerPressedEvent, OnPointerPressed, RoutingStrategies.Tunnel);
            CardList.AddHandler(PointerMovedEvent, OnPointerMoved, RoutingStrategies.Bubble, handledEventsToo: true);
            CardList.AddHandler(PointerReleasedEvent, OnPointerReleased, RoutingStrategies.Bubble, handledEventsToo: true);
            CardList.AddHandler(PointerCaptureLostEvent, OnCaptureLost, RoutingStrategies.Bubble, handledEventsToo: true);
        }

        private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
        {
            _pressed = null;
            if (!e.GetCurrentPoint(CardList).Properties.IsLeftButtonPressed) return;

            var button = (e.Source as Visual)?.FindAncestorOfType<Button>(includeSelf: true);
            if (button?.DataContext is not ObjectCardViewModel card || !card.AddCommand.CanExecute(null)) return;

            _pressed = card;
            _pressPoint = e.GetPosition(this);
        }

        private void OnPointerMoved(object? sender, PointerEventArgs e)
        {
            if (_pressed is null) return;

            if (!e.GetCurrentPoint(CardList).Properties.IsLeftButtonPressed)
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
                AssetDragHub.Begin(new ObjectDragItem(_pressed));

                e.Pointer.Capture(CardList);
                CardList.Cursor = new Cursor(StandardCursorType.DragCopy);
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

        private void OnCaptureLost(object? sender, PointerCaptureLostEventArgs e)
        {
            if (!ReferenceEquals(e.Source, CardList) || !_dragging) return;

            EndDrag();
            AssetDragHub.Cancel();
        }

        private void EndDrag()
        {
            _pressed = null;
            _dragging = false;
            CardList.Cursor = null;
        }
    }
}