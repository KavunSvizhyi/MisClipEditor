using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using MisClipEditor.Application.Abstractions;
using System.Runtime.InteropServices;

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
                bitmap = _bitmaps[_index] = NewBitmap(size, hasAlpha: false);
            }

            Copy(frame, bitmap);
            return bitmap;
        }

        public static WriteableBitmap Create(PreviewFrame frame, bool hasAlpha)
        {
            var bitmap = NewBitmap(new PixelSize(frame.Width, frame.Height), hasAlpha);
            Copy(frame, bitmap);
            return bitmap;
        }

        private static WriteableBitmap NewBitmap(PixelSize size, bool hasAlpha)
        {
            return new WriteableBitmap(
                size, 
                new Vector(96, 96), 
                PixelFormat.Bgra8888,
                hasAlpha ? AlphaFormat.Unpremul : AlphaFormat.Opaque);
        }

        private static void Copy(PreviewFrame frame, WriteableBitmap bitmap)
        {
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
        }
    }
}
