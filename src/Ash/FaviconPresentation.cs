using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Ash;

// Scale real site artwork crisply and optionally supply a theme-contrast plate
// when the artwork itself would otherwise disappear against the chosen surface.
internal static class FaviconPresentation
{
    public static FrameworkElement Create(ImageSource source,double size,Brush? backdrop,double? pinnedDpi=null)
    {
        double inset=backdrop==null?0:Math.Max(1,Math.Round(size/12));
        double display=Math.Max(1,size-2*inset);
        if(pinnedDpi is double dpi&&source is BitmapSource bitmap)
            display=SiteIconDiscovery.PinnedDisplaySize(bitmap.PixelWidth,bitmap.PixelHeight,display,dpi);
        var image=new Image{Source=source,Width=display,Height=display,Stretch=Stretch.Uniform,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,UseLayoutRounding=true,SnapsToDevicePixels=true};
        RenderOptions.SetBitmapScalingMode(image,BitmapScalingMode.HighQuality);
        if(backdrop==null)return image;
        double plateSize=pinnedDpi.HasValue?Math.Min(size,display+2*inset):size;
        return new Border{Width=plateSize,Height=plateSize,CornerRadius=new CornerRadius(Math.Max(2,plateSize*.17)),Background=backdrop,Child=image,UseLayoutRounding=true,SnapsToDevicePixels=true};
    }
}
