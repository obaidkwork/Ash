using System.Windows;
using System.Windows.Shell;

namespace Ash;

internal static partial class WindowPlacement
{
    public static bool UsesNativeCorners=>OperatingSystem.IsWindowsVersionAtLeast(10,0,22000);

    // On Windows 11, a zero glass frame makes WPF WindowChrome use an
    // explicit window region, which conflicts with DWM's native rounded
    // corner policy. Keep a minimal compositor-owned frame and let DWM
    // draw its border/corners once. Older Windows retains the WPF region.
    public static WindowChrome CreateChrome(double resizeThickness)=>new()
    {
        CaptionHeight=0,
        ResizeBorderThickness=new Thickness(resizeThickness),
        GlassFrameThickness=new Thickness(UsesNativeCorners?1:0),
        CornerRadius=new CornerRadius(UsesNativeCorners?0:12),
        UseAeroCaptionButtons=false
    };
}
