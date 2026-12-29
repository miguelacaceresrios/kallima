using System.Runtime.InteropServices;

namespace Kallima;

internal static class WindowInterop
{
    public const int WmHotkey = 0x0312;
    public const int HotkeyId = 1;

    private const int ExStyleIndex = -20;
    private const long ToolWindow = 0x00000080;
    private const long AppWindow = 0x00040000;

    private const uint ModAlt = 0x1;
    private const uint ModControl = 0x2;
    private const uint ModNoRepeat = 0x4000;
    private const uint KeyK = 0x4B;

    /// <summary>Saca la ventana de Alt+Tab, donde se vería su miniatura.</summary>
    public static void HideFromSwitcher(IntPtr hwnd)
    {
        var style = GetWindowLongPtr(hwnd, ExStyleIndex).ToInt64();
        SetWindowLongPtr(hwnd, ExStyleIndex, new IntPtr((style | ToolWindow) & ~AppWindow));
    }

    /// <summary>Esquinas redondeadas de Windows 11 (en Windows 10 no hace nada).</summary>
    public static void RoundCorners(IntPtr hwnd)
    {
        const int cornerPreference = 33, round = 2; // DWMWA_WINDOW_CORNER_PREFERENCE, DWMWCP_ROUND
        var value = round;
        DwmSetWindowAttribute(hwnd, cornerPreference, ref value, sizeof(int));
    }

    /// <summary>Registra Ctrl+Alt+K. Devuelve false si otra app ya lo usa.</summary>
    public static bool RegisterToggle(IntPtr hwnd) =>
        RegisterHotKey(hwnd, HotkeyId, ModControl | ModAlt | ModNoRepeat, KeyK);

    public static void UnregisterToggle(IntPtr hwnd) => UnregisterHotKey(hwnd, HotkeyId);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW", SetLastError = true)]
    private static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int index);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW", SetLastError = true)]
    private static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int index, IntPtr value);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint modifiers, uint key);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
}
