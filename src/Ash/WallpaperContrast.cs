using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Ash;

internal static class WallpaperContrast
{
    // Sample the central region underneath the greeting; avoid basing legibility on the edges of a photograph.
    public static bool UseDarkInk(BitmapSource bitmap)
    {
        var width=bitmap.PixelWidth;var height=bitmap.PixelHeight;
        var region=new System.Windows.Int32Rect(width/4,height*3/10,Math.Max(1,width/2),Math.Max(1,height*4/10));
        if(region.X+region.Width>width||region.Y+region.Height>height)region=new(0,0,width,height);
        var crop=new CroppedBitmap(bitmap,region);
        var scale=new TransformedBitmap(crop,new ScaleTransform(24d/region.Width,16d/region.Height));
        var copy=new FormatConvertedBitmap(scale,PixelFormats.Bgra32,null,0);
        var stride=copy.PixelWidth*4;var data=new byte[stride*copy.PixelHeight];copy.CopyPixels(data,stride,0);
        double L(double c){c/=255;return c<=.04045?c/12.92:Math.Pow((c+.055)/1.055,2.4);}
        double light=0,dark=0;
        for(int i=0;i<data.Length;i+=4)
        {
            double a=data[i+3]/255d;
            var y=.2126*L(data[i+2])+.7152*L(data[i+1])+.0722*L(data[i]);y=y*a+.015*(1-a);
            light+=Math.Log(1.05/(y+.05));dark+=Math.Log((y+.05)/.05);
        }
        return dark>light;
    }
}
