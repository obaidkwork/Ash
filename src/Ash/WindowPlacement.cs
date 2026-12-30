using System.Runtime.InteropServices;

namespace Ash;

// Monitor and work area are expressed in physical virtual-screen coordinates.
public readonly record struct PixelRect(int Left, int Top, int Right, int Bottom);
public readonly record struct MaximizePlacement(int X, int Y, int Width, int Height)
{
    public static PixelRect Target(PixelRect monitor,PixelRect work,bool fullscreen)=>fullscreen?monitor:work;
    public static MaximizePlacement FromWorkArea(PixelRect monitor, PixelRect work)
        => new(work.Left - monitor.Left, work.Top - monitor.Top,
               work.Right - work.Left, work.Bottom - work.Top);
}

// Fit the restored window in the monitor's usable area without enlarging a
// user-sized window. Keep a little breathing room only on oversized axes.
public static class RestoredWindowPlacement
{
    public static PixelRect Fit(PixelRect window, PixelRect work, int margin)
    {
        int ww=work.Right-work.Left, wh=work.Bottom-work.Top;
        int width=window.Right-window.Left, height=window.Bottom-window.Top;
        if(ww<=0 || wh<=0 || width<=0 || height<=0)return window;
        int mx=Math.Clamp(margin,0,(ww-1)/2), my=Math.Clamp(margin,0,(wh-1)/2);
        bool oversizeX=width>ww, oversizeY=height>wh;
        if(oversizeX)width=ww-2*mx;
        if(oversizeY)height=wh-2*my;
        int x=oversizeX?work.Left+(ww-width)/2:Math.Clamp(window.Left,work.Left,work.Right-width);
        int y=oversizeY?work.Top+(wh-height)/2:Math.Clamp(window.Top,work.Top,work.Bottom-height);
        return new(x,y,x+width,y+height);
    }
}

// Use the same application-owned 12-DIP restored shape on every Windows version.
// Maximized/immersive surfaces must remain rectangular and show no outer frame.
public static class WindowFramePolicy
{
    public const double RestoredRadius=12;
    public const double PageInset=6;
    public const double PageRadius=12;
    // Concentric arcs have the same center: outer radius equals page radius plus inset.
    public const double MainWindowRadius=PageRadius+PageInset;
    public static bool ShowBorder(bool maximized,bool immersive)=>!maximized&&!immersive;
    public static double Radius(bool maximized,bool immersive)=>ShowBorder(maximized,immersive)?RestoredRadius:0;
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
    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    static extern bool GetWindowRect(IntPtr hwnd,out Rect rect);
    [DllImport("user32.dll",SetLastError=true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int width,int height,uint flags);

    public static double WindowScale(IntPtr hwnd)=>Math.Max(96u,GetDpiForWindow(hwnd))/96.0;

    public static void FitRestoredWindow(IntPtr hwnd)
    {
        if(MonitorWorkArea(hwnd) is not PixelRect work || !GetWindowRect(hwnd,out var rect))return;
        var current=rect.Pixels;
        var target=RestoredWindowPlacement.Fit(current,work,(int)Math.Ceiling(16*WindowScale(hwnd)));
        if(target==current)return;
        const uint noZOrderOrActivation=0x0004|0x0010;
        SetWindowPos(hwnd,IntPtr.Zero,target.Left,target.Top,target.Right-target.Left,target.Bottom-target.Top,noZOrderOrActivation);
    }
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    public static bool ApplyWorkArea(IntPtr hwnd, IntPtr pointer, double minWidth, double minHeight,bool fullscreen=false)
    {
        var monitor = MonitorFromWindow(hwnd, DefaultToNearest);
        var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        if (monitor == IntPtr.Zero || !GetMonitorInfo(monitor, ref info)) return false;
        var bounds = MaximizePlacement.FromWorkArea(info.Monitor.Pixels, MaximizePlacement.Target(info.Monitor.Pixels,info.Work.Pixels,fullscreen));
        if (bounds.Width <= 0 || bounds.Height <= 0) return false;
        var limits = Marshal.PtrToStructure<MinMaxInfo>(pointer);
        limits.MaxPosition = new Point { X = bounds.X, Y = bounds.Y };
        limits.MaxSize = new Point { X = bounds.Width, Y = bounds.Height };
        var scale = WindowScale(hwnd);
        limits.MinTrackSize.X = Math.Min(bounds.Width, Math.Max(limits.MinTrackSize.X, (int)Math.Ceiling(minWidth * scale)));
        limits.MinTrackSize.Y = Math.Min(bounds.Height, Math.Max(limits.MinTrackSize.Y, (int)Math.Ceiling(minHeight * scale)));
        Marshal.StructureToPtr(limits, pointer, false);
        return true;
    }

    // Resize an already maximized HWND in place. No temporary Normal state,
    // no new top-level window, no z-order changes and no old-client-bit copy.
    public static bool ApplyMonitorBounds(IntPtr hwnd,bool fullscreen)
    {
        var monitor=MonitorFromWindow(hwnd,DefaultToNearest);
        var info=new MonitorInfo{Size=Marshal.SizeOf<MonitorInfo>()};
        if(monitor==IntPtr.Zero||!GetMonitorInfo(monitor,ref info))return false;
        var target=MaximizePlacement.Target(info.Monitor.Pixels,info.Work.Pixels,fullscreen);
        int width=target.Right-target.Left,height=target.Bottom-target.Top;
        if(width<=0||height<=0)return false;
        if(GetWindowRect(hwnd,out var current)&&current.Pixels==target)return true;
        const uint noZOrderNoActivateNoCopyBits=0x0004|0x0010|0x0100;
        return SetWindowPos(hwnd,IntPtr.Zero,target.Left,target.Top,width,height,noZOrderNoActivateNoCopyBits);
    }

    public static PixelRect? MonitorWorkArea(IntPtr hwnd)
    {
        var monitor=MonitorFromWindow(hwnd,DefaultToNearest);
        var info=new MonitorInfo{Size=Marshal.SizeOf<MonitorInfo>()};
        if(monitor==IntPtr.Zero||!GetMonitorInfo(monitor,ref info))return null;
        return info.Work.Pixels;
    }

    public static void ApplyAppearance(IntPtr hwnd,bool light=false,bool fullscreen=false)
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000)) return;
        // WindowChrome owns the restored region. Do not ask DWM to round or
        // draw a second border on top of it (DWM may decline the rounding on VMs).
        int noNativeRounding = 1; // DWMWCP_DONOTROUND
        DwmSetWindowAttribute(hwnd, 33, ref noNativeRounding, sizeof(int));
        int dark = light?0:1;
        DwmSetWindowAttribute(hwnd, 20, ref dark, sizeof(int));
        int noNativeBorder = unchecked((int)0xfffffffe); // DWMWA_COLOR_NONE
        DwmSetWindowAttribute(hwnd, 34, ref noNativeBorder, sizeof(int));
    }
}
