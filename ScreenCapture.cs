using System;
using System.Drawing;
using System.Runtime.InteropServices;

namespace ZoneWatcher
{
    public static class ScreenCapture
    {
#if WINDOWS
        [DllImport("user32.dll")]
        private static extern IntPtr GetDesktopWindow();

        [DllImport("user32.dll")]
        private static extern IntPtr GetWindowDC(IntPtr ptr);

        [DllImport("user32.dll")]
        private static extern bool ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateCompatibleDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateCompatibleBitmap(IntPtr hdc, int nWidth, int nHeight);

        [DllImport("gdi32.dll")]
        private static extern IntPtr SelectObject(IntPtr hdc, IntPtr hObject);

        [DllImport("gdi32.dll")]
        private static extern bool BitBlt(IntPtr hdcDest, int xDest, int yDest, int w, int h,
            IntPtr hdcSource, int xSrc, int ySrc, int rop);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr hObject);

        private const int SRCCOPY = 0x00CC0020;
#endif

        public static Bitmap Capture(Rectangle region)
        {
#if WINDOWS
            var hDesk = GetDesktopWindow();
            var hSrce = GetWindowDC(hDesk);
            var hDest = CreateCompatibleDC(hSrce);
            var hBmp = CreateCompatibleBitmap(hSrce, region.Width, region.Height);
            var hOldBmp = SelectObject(hDest, hBmp);
            BitBlt(hDest, 0, 0, region.Width, region.Height, hSrce, region.X, region.Y, SRCCOPY);
            SelectObject(hDest, hOldBmp);
            var bmp = Image.FromHbitmap(hBmp);
            DeleteObject(hBmp);
            ReleaseDC(hDesk, hSrce);
            return new Bitmap(bmp);
#else
            // macOS & Linux
            using var screen = new Bitmap(region.Width, region.Height);
            using var g = Graphics.FromImage(screen);
            g.CopyFromScreen(region.X, region.Y, 0, 0, region.Size);
            return screen;
#endif
        }
    }
}
