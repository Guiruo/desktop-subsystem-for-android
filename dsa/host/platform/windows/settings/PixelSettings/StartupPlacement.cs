using System.Runtime.InteropServices;
using Pixel.Settings.Core;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Windows.Graphics;

namespace Pixel.Settings;

/// <summary>
/// Opens a window on the monitor the pointer is on, sized to fit that monitor's work area
/// and placed inside it, so the title bar never starts above the top of the screen.
/// <see cref="WindowFit"/> holds the arithmetic. The work area and the monitor's DPI come
/// from Windows in physical pixels, and the window is placed in physical pixels too.
/// </summary>
internal static class StartupPlacement
{
    /// <summary>Places <paramref name="window"/> at its preferred size in DIPs, or smaller
    /// where the work area asks, centred in it.</summary>
    public static void Place(Window window, double preferredWidth, double preferredHeight,
        double minWidth, double minHeight)
    {
        try
        {
            var appWindow = window.AppWindow;
            if (!GetCursorPos(out var cursor))
            {
                appWindow.Resize(new SizeInt32((int)preferredWidth, (int)preferredHeight));
                return;
            }
            var monitor = MonitorFromPoint(cursor, MonitorDefaultToNearest);
            var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
            if (monitor == IntPtr.Zero || !GetMonitorInfo(monitor, ref info))
            {
                appWindow.Resize(new SizeInt32((int)preferredWidth, (int)preferredHeight));
                return;
            }
            if (GetDpiForMonitor(monitor, MdtEffectiveDpi, out var dpiX, out _) != 0 || dpiX == 0)
            {
                dpiX = 96;
            }
            var work = info.Work;
            var rect = WindowFit.Place(
                new PixelRect(work.Left, work.Top, work.Right - work.Left, work.Bottom - work.Top),
                dpiX, preferredWidth, preferredHeight, minWidth, minHeight);
            appWindow.MoveAndResize(new RectInt32(rect.Left, rect.Top, rect.Width, rect.Height));
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException)
        {
            // Without the monitor APIs the window keeps the place Windows gives it.
        }
    }

    private const uint MonitorDefaultToNearest = 2;
    private const int MdtEffectiveDpi = 0;

    [StructLayout(LayoutKind.Sequential)]
    private struct Point
    {
        public int X, Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect
    {
        public int Left, Top, Right, Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public int Size;
        public Rect Monitor;
        public Rect Work;
        public uint Flags;
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetCursorPos(out Point point);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromPoint(Point point, uint flags);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);

    [DllImport("shcore.dll")]
    private static extern int GetDpiForMonitor(IntPtr monitor, int type, out uint dpiX, out uint dpiY);
}
