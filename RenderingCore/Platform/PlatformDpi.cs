using System;
using System.Drawing;
using System.Runtime.InteropServices;

namespace Shared.Rendering
{
    public static class PlatformDpi
    {
        private static readonly IntPtr DpiAwarenessContextPerMonitorAwareV2 = new(-4);

        public static void EnablePerMonitorV2()
        {
            if (!OperatingSystem.IsWindows())
                return;

            try
            {
                SetProcessDpiAwarenessContext(DpiAwarenessContextPerMonitorAwareV2);
            }
            catch
            {
            }
        }

        public static float GetWindowScale(IntPtr nativeWin32Handle)
        {
            if (!OperatingSystem.IsWindows() || nativeWin32Handle == IntPtr.Zero)
                return 1F;

            try
            {
                uint dpi = GetDpiForWindow(nativeWin32Handle);
                if (dpi > 0)
                    return Math.Max(1F, dpi / 96F);
            }
            catch
            {
            }

            return 1F;
        }

        public static float GetMonitorScale(DisplayMonitorInfo monitor)
        {
            if (!OperatingSystem.IsWindows() || monitor == null)
                return 1F;

            try
            {
                Point centre = new(
                    monitor.Bounds.Left + monitor.Bounds.Width / 2,
                    monitor.Bounds.Top + monitor.Bounds.Height / 2);
                IntPtr hMonitor = MonitorFromPoint(centre, 2);
                if (hMonitor != IntPtr.Zero && GetDpiForMonitor(hMonitor, 0, out uint dpiX, out _) == 0 && dpiX > 0)
                    return Math.Max(1F, dpiX / 96F);
            }
            catch
            {
            }

            return 1F;
        }

        [DllImport("user32.dll")]
        private static extern bool SetProcessDpiAwarenessContext(IntPtr value);

        [DllImport("user32.dll")]
        private static extern uint GetDpiForWindow(IntPtr window);

        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromPoint(Point point, uint flags);

        [DllImport("shcore.dll")]
        private static extern int GetDpiForMonitor(IntPtr monitor, int dpiType, out uint dpiX, out uint dpiY);
    }
}
