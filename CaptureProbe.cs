using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Kallima;

/// <summary>Captura la zona de pantalla que ocupa la ventana, como lo haría otro programa.</summary>
internal static class CaptureProbe
{
    private const int CopyWithLayered = 0x00CC0020 | 0x40000000; // SRCCOPY | CAPTUREBLT

    public static BitmapSource Capture(IntPtr hwnd)
    {
        if (!GetWindowRect(hwnd, out var rect))
            throw new Win32Exception(Marshal.GetLastWin32Error());

        var width = rect.Right - rect.Left;
        var height = rect.Bottom - rect.Top;
        var screen = GetDC(IntPtr.Zero);
        var memory = CreateCompatibleDC(screen);
        var bitmap = CreateCompatibleBitmap(screen, width, height);
        var previous = SelectObject(memory, bitmap);
        try
        {
            var copied = BitBlt(memory, 0, 0, width, height, screen, rect.Left, rect.Top, CopyWithLayered);
            var error = Marshal.GetLastWin32Error();
            SelectObject(memory, previous);
            if (!copied)
                throw new Win32Exception(error);

            var image = Imaging.CreateBitmapSourceFromHBitmap(
                bitmap, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            image.Freeze();
            return image;
        }
        finally
        {
            DeleteObject(bitmap);
            DeleteDC(memory);
            ReleaseDC(IntPtr.Zero, screen);
        }
    }

    /// <summary>Fracción de píxeles (0 a 1) que coinciden con el color de prueba.</summary>
    public static double Coverage(BitmapSource image, Color color)
    {
        const int tolerance = 6;
        var source = new FormatConvertedBitmap(image, PixelFormats.Bgr32, null, 0);
        var stride = source.PixelWidth * 4;
        var pixels = new byte[stride * source.PixelHeight];
        source.CopyPixels(pixels, stride, 0);

        var matches = 0;
        for (var i = 0; i < pixels.Length; i += 4)
        {
            if (Math.Abs(pixels[i] - color.B) <= tolerance &&
                Math.Abs(pixels[i + 1] - color.G) <= tolerance &&
                Math.Abs(pixels[i + 2] - color.R) <= tolerance)
                matches++;
        }
        return matches / (pixels.Length / 4.0);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left, Top, Right, Bottom;
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetWindowRect(IntPtr hWnd, out NativeRect rect);

    [DllImport("user32.dll")]
    private static extern IntPtr GetDC(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern int ReleaseDC(IntPtr hWnd, IntPtr dc);

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateCompatibleDC(IntPtr dc);

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateCompatibleBitmap(IntPtr dc, int width, int height);

    [DllImport("gdi32.dll")]
    private static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);

    [DllImport("gdi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool BitBlt(IntPtr target, int x, int y, int width, int height,
        IntPtr source, int sourceX, int sourceY, int operation);

    [DllImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeleteObject(IntPtr obj);

    [DllImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeleteDC(IntPtr dc);
}
