using System.ComponentModel;
using System.Runtime.InteropServices;

namespace Kallima;

/// <summary>Excluye una ventana de este proceso de las capturas de pantalla.</summary>
internal static class CaptureShield
{
    private const uint ExcludeFromCapture = 0x11;

    public static void Apply(IntPtr hwnd)
    {
        // Antes de la build 19041 la ventana saldría como un cuadro negro.
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 19041))
            throw new PlatformNotSupportedException("Requiere Windows 10 2004 o superior.");

        if (!SetWindowDisplayAffinity(hwnd, ExcludeFromCapture))
            throw new Win32Exception(Marshal.GetLastWin32Error());

        if (!IsActive(hwnd))
            throw new InvalidOperationException("Windows no confirmó la protección.");
    }

    /// <summary>Consulta el estado real en Windows, no uno guardado por la app.</summary>
    public static bool IsActive(IntPtr hwnd) =>
        GetWindowDisplayAffinity(hwnd, out var affinity) && affinity == ExcludeFromCapture;

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowDisplayAffinity(IntPtr hWnd, uint affinity);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetWindowDisplayAffinity(IntPtr hWnd, out uint affinity);
}
