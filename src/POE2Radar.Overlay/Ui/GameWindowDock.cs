using System;
using System.Runtime.InteropServices;

namespace POE2Radar.Overlay.Web;

/// <summary>Win32 helpers for docking the dashboard window over the game and moving keyboard focus
/// between the two. Kept separate from <see cref="DashboardForm"/> so the P/Invoke surface is small.</summary>
internal static class GameWindowDock
{
    [StructLayout(LayoutKind.Sequential)]
    public struct Rect { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hWnd, out Rect rect);
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
    [DllImport("user32.dll")] private static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);
    [DllImport("user32.dll")] private static extern bool BringWindowToTop(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();

    public static bool TryGetRect(IntPtr hwnd, out Rect r)
    {
        r = default;
        return hwnd != IntPtr.Zero && GetWindowRect(hwnd, out r) && r.Right > r.Left && r.Bottom > r.Top;
    }

    /// <summary>Give <paramref name="hwnd"/> keyboard focus even though another process (the game) owns the
    /// foreground. Windows only allows SetForegroundWindow from the foreground thread's input queue, so we
    /// briefly attach to it. Best-effort: never throws.</summary>
    public static void ForceForeground(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero) return;
        try
        {
            var fg = GetForegroundWindow();
            var fgThread = fg == IntPtr.Zero ? 0u : GetWindowThreadProcessId(fg, out _);
            var me = GetCurrentThreadId();
            var attached = fgThread != 0 && fgThread != me && AttachThreadInput(me, fgThread, true);
            try
            {
                BringWindowToTop(hwnd);
                SetForegroundWindow(hwnd);
            }
            finally
            {
                if (attached) AttachThreadInput(me, fgThread, false);
            }
        }
        catch { /* focus is a nicety; never break the UI over it */ }
    }
}
