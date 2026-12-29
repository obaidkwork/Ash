using System.Runtime.InteropServices;

namespace Ash;

// Monitor and work area are expressed in physical virtual-screen coordinates.
public readonly record struct PixelRect(int Left, int Top, int Right, int Bottom);
public readonly record struct MaximizePlacement(int X, int Y, int Width, int Height)
{
    public static MaximizePlacement FromWorkArea(PixelRect monitor, PixelRect work)
        => new(work.Left - monitor.Left, work.Top - monitor.Top,
               work.Right - work.Left, work.Bottom - work.Top);
}

internal static partial class WindowPlacement
{
    public const int GetMinMaxInfo = 0x0024;
    const uint DefaultToNearest = 2;
    [StructLayout(LayoutKind.Sequential)] struct Point { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] struct Rect
    {
        public int Left, Top, Right, Bottom;
        public PixelRect Pixels => new(Left, Top, Right, Bottom);
    }
    [StructLayout(LayoutKind.Sequential)] struct MonitorInfo
    {
        public int Size;
        public Rect Monitor, Work;
        public uint Flags;
    }
    [StructLayout(LayoutKind.Sequential)] struct MinMaxInfo
    {
        public Point Reserved, MaxSize, MaxPosition, MinTrackSize, MaxTrackSize;
    }
    [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);
    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
    [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr hwnd);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    public static bool ApplyWorkArea(IntPtr hwnd, IntPtr pointer, double minWidth, double minHeight)
    {
        var monitor = MonitorFromWindow(hwnd, DefaultToNearest);
        var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        if (monitor == IntPtr.Zero || !GetMonitorInfo(monitor, ref info)) return false;
        var bounds = MaximizePlacement.FromWorkArea(info.Monitor.Pixels, info.Work.Pixels);
        if (bounds.Width <= 0 || bounds.Height <= 0) return false;
        var limits = Marshal.PtrToStructure<MinMaxInfo>(pointer);
        limits.MaxPosition = new Point { X = bounds.X, Y = bounds.Y };
        limits.MaxSize = new Point { X = bounds.Width, Y = bounds.Height };
        var scale = Math.Max(96u, GetDpiForWindow(hwnd)) / 96.0;
        limits.MinTrackSize.X = Math.Max(limits.MinTrackSize.X, (int)Math.Ceiling(minWidth * scale));
        limits.MinTrackSize.Y = Math.Max(limits.MinTrackSize.Y, (int)Math.Ceiling(minHeight * scale));
        Marshal.StructureToPtr(limits, pointer, false);
        return true;
    }

    public static PixelRect? MonitorWorkArea(IntPtr hwnd)
    {
        var monitor=MonitorFromWindow(hwnd,DefaultToNearest);
        var info=new MonitorInfo{Size=Marshal.SizeOf<MonitorInfo>()};
        if(monitor==IntPtr.Zero||!GetMonitorInfo(monitor,ref info))return null;
        return info.Work.Pixels;
    }

    public static void ApplyAppearance(IntPtr hwnd,bool light=false)
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000)) return;
        int round = 2; // DWMWCP_ROUND: Windows controls rounding for maximized/snapped windows.
        DwmSetWindowAttribute(hwnd, 33, ref round, sizeof(int));
        int dark = light?0:1;
        DwmSetWindowAttribute(hwnd, 20, ref dark, sizeof(int));
        int border = light?0x00dadada:0x003b3b3b; // Native theme-matched outer border in COLORREF order.
        DwmSetWindowAttribute(hwnd, 34, ref border, sizeof(int));
    }
}
