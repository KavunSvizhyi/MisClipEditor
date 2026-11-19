using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using MisClipEditor.Application.Abstractions;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace MisClipEditor.Desktop.ViewModels.Workspace.Player
{
    internal sealed class FrameBitmapBuffer
    {
        private readonly WriteableBitmap?[] _bitmaps = new WriteableBitmap?[2];
        private int _index;

        public WriteableBitmap Write(PreviewFrame frame)
        {
            _index ^= 1;
            var size = new PixelSize(frame.Width, frame.Height);

            var bitmap = _bitmaps[_index];
            if (bitmap is null || bitmap.PixelSize != size)
            {
                bitmap?.Dispose(); 
                bitmap = _bitmaps[_index] = new WriteableBitmap(
                    size, new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Opaque);
            }

            using var locked = bitmap.Lock();

            var rowBytes = frame.Width * 4;
            if (locked.RowBytes == rowBytes)
            {
                Marshal.Copy(frame.Pixels, 0, locked.Address, rowBytes * frame.Height);
            }
            else
            {
                for (var y = 0; y < frame.Height; y++)
                    Marshal.Copy(frame.Pixels, y * rowBytes, locked.Address + y * locked.RowBytes, rowBytes);
            }

            return bitmap;
        }
    }
}
