using System.Windows;
using System.Windows.Shell;
using System.Windows.Interop;
using System.Windows.Threading;

namespace Ash;

internal static partial class WindowPlacement
{
    // WPF centers the requested dimensions even when they are bigger than
    // the display. Start with the available primary work area, then validate
    // actual HWND bounds on its nearest monitor after initial layout/restoring.
    public static void ConfigureRestoredBounds(Window window,double desiredWidth,double desiredHeight,double minWidth,double minHeight)
    {
        var work=SystemParameters.WorkArea;
        window.Width=Math.Min(desiredWidth,Math.Max(1,work.Width-32));
        window.Height=Math.Min(desiredHeight,Math.Max(1,work.Height-32));
        window.MinWidth=Math.Min(minWidth,window.Width);
        window.MinHeight=Math.Min(minHeight,window.Height);
        void Fit()
        {
            if(!window.IsLoaded||window.WindowState!=WindowState.Normal)return;
            var hwnd=new WindowInteropHelper(window).Handle;
            if(hwnd==IntPtr.Zero||MonitorWorkArea(hwnd) is not PixelRect available)return;
            var scale=WindowScale(hwnd);
            window.MinWidth=Math.Min(minWidth,Math.Max(1,(available.Right-available.Left)/scale-32));
            window.MinHeight=Math.Min(minHeight,Math.Max(1,(available.Bottom-available.Top)/scale-32));
            FitRestoredWindow(hwnd);
        }
        void QueueFit()=>window.Dispatcher.BeginInvoke(DispatcherPriority.Loaded,new Action(Fit));
        window.Loaded+=(_,_)=>Fit();
        window.StateChanged+=(_,_)=>{if(window.WindowState==WindowState.Normal)QueueFit();};
    }

    // Like Ash Setup, use WPF's actual window region rather than relying on
    // DWM's advisory rounding. Glass is zero outside immersive fullscreen so
    // WindowChrome's rounded region follows restored bounds and display DPI.
    public static WindowChrome CreateChrome(double resizeThickness,double cornerRadius=WindowFramePolicy.RestoredRadius)=>new()
    {
        CaptionHeight=0,
        ResizeBorderThickness=new Thickness(resizeThickness),
        GlassFrameThickness=new Thickness(0),
        CornerRadius=new CornerRadius(cornerRadius),
        UseAeroCaptionButtons=false
    };
}
