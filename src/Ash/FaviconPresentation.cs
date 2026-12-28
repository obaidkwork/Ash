using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Ash;

// Scale real site artwork crisply and optionally supply a theme-contrast plate
// when the artwork itself would otherwise disappear against the chosen surface.
internal static class FaviconPresentation
{
    public static FrameworkElement Create(ImageSource source,double size,Brush? backdrop)
    {
        var image=new Image{Source=source,Width=size,Height=size,Stretch=Stretch.Uniform,UseLayoutRounding=true,SnapsToDevicePixels=true};
        RenderOptions.SetBitmapScalingMode(image,BitmapScalingMode.HighQuality);
        if(backdrop==null)return image;
        double inset=Math.Max(1,Math.Round(size/12));
        image.Width=Math.Max(1,size-2*inset);image.Height=Math.Max(1,size-2*inset);
        return new Border{Width=size,Height=size,CornerRadius=new CornerRadius(Math.Max(2,size*.17)),Background=backdrop,Child=image,UseLayoutRounding=true,SnapsToDevicePixels=true};
    }
}
