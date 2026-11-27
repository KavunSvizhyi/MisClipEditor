using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using MisClipEditor.Desktop.ViewModels.Workspace.Timeline;
using System;
using System.Collections.Generic;
using System.Text;

namespace MisClipEditor.Desktop.Views.Workspace.Panels
{
    internal sealed class CardDragger<TCard> where TCard : class
    {
        private const double DragThreshold = 6;

        private readonly Control _owner;
        private readonly Control _list;
        private readonly Func<TCard, bool> _canDrag;
        private readonly Func<TCard, TimelineDragItem> _createItem;

        private TCard? _pressed;
        private Point _pressPoint;
        private bool _dragging;

        public CardDragger(
            Control owner, Control list, Func<TCard, bool> canDrag, Func<TCard, TimelineDragItem> createItem)
        {
            _owner = owner;
            _list = list;
            _canDrag = canDrag;
            _createItem = createItem;

            list.AddHandler(InputElement.PointerPressedEvent, OnPointerPressed, RoutingStrategies.Tunnel);
            list.AddHandler(InputElement.PointerMovedEvent, OnPointerMoved, RoutingStrategies.Bubble, handledEventsToo: true);
            list.AddHandler(InputElement.PointerReleasedEvent, OnPointerReleased, RoutingStrategies.Bubble, handledEventsToo: true);
            list.AddHandler(InputElement.PointerCaptureLostEvent, OnCaptureLost, RoutingStrategies.Bubble, handledEventsToo: true);
        }

        private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
        {
            _pressed = null;
            if (!e.GetCurrentPoint(_list).Properties.IsLeftButtonPressed) return;

            var button = (e.Source as Visual)?.FindAncestorOfType<Button>(includeSelf: true);
            if (button?.DataContext is not TCard card || !_canDrag(card)) return;

            _pressed = card;
            _pressPoint = e.GetPosition(_owner);
        }

        private void OnPointerMoved(object? sender, PointerEventArgs e)
        {
            if (_pressed is null) return;

            if (!e.GetCurrentPoint(_list).Properties.IsLeftButtonPressed)
            {
                EndDrag();
                return;
            }

            if (!_dragging)
            {
                var position = e.GetPosition(_owner);
                if (Math.Abs(position.X - _pressPoint.X) < DragThreshold &&
                    Math.Abs(position.Y - _pressPoint.Y) < DragThreshold)
                    return;

                _dragging = true;
                AssetDragHub.Begin(_createItem(_pressed));

                e.Pointer.Capture(_list);
                _list.Cursor = new Cursor(StandardCursorType.DragCopy);
            }

            if (TopLevel.GetTopLevel(_owner) is { } top)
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
            if (!ReferenceEquals(e.Source, _list) || !_dragging) return;

            EndDrag();
            AssetDragHub.Cancel();
        }

        private void EndDrag()
        {
            _pressed = null;
            _dragging = false;
            _list.Cursor = null;
        }
    }
}
