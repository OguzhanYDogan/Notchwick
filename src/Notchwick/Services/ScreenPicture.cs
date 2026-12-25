using System.Runtime.InteropServices;
using Notchwick.Interop;

namespace Notchwick.Services;

/// <summary>One picture of a part of the screen, as BGRA pixels in memory. It is never written anywhere.</summary>
public static class ScreenPicture
{
    /// <summary>In screen pixels; null if Windows does not allow it (e.g. the lock screen).</summary>
    public static byte[]? Take(int x, int y, int width, int height)
    {
        if (width <= 0 || height <= 0) return null;
        nint screen = 0, memory = 0, bitmap = 0, before = 0;
        try
        {
            screen = NativeMethods.GetDC(0);
            if (screen == 0) return null;
            memory = NativeMethods.CreateCompatibleDC(screen);
            var info = new NativeMethods.BITMAPINFOHEADER
            {
                Size = (uint)Marshal.SizeOf<NativeMethods.BITMAPINFOHEADER>(),
                Width = width, Height = -height, // negative: the first row is the top one
                Planes = 1, BitCount = 32,
            };
            bitmap = NativeMethods.CreateDIBSection(memory, info, 0, out var bits, 0, 0);
            if (bitmap == 0 || bits == 0) return null;
            before = NativeMethods.SelectObject(memory, bitmap);
            if (!NativeMethods.BitBlt(memory, 0, 0, width, height, screen, x, y, NativeMethods.SRCCOPY)) return null;
            NativeMethods.GdiFlush();
            var pixels = new byte[width * height * 4];
            Marshal.Copy(bits, pixels, 0, pixels.Length);
            return pixels;
        }
        finally
        {
            if (before != 0) NativeMethods.SelectObject(memory, before);
            if (bitmap != 0) NativeMethods.DeleteObject(bitmap);
            if (memory != 0) NativeMethods.DeleteDC(memory);
            if (screen != 0) NativeMethods.ReleaseDC(0, screen);
        }
    }
}
