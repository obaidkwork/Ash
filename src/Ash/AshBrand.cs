using System.Windows;
using System.Windows.Media;

namespace Ash;

// Vector version of design/Ash-Pure-approved.svg. The approved 100x100
// geometry is kept exactly, so the logo stays sharp at every DPI and size.
internal static class AshBrand
{
    static readonly Geometry FlameGeometry=CreateFlame();
    static Geometry CreateFlame()
    {
        var geometry=Geometry.Parse("M49 17c-3 18 1 26 8 32 2-7 2-12 0-20 14 14 21 24 17 39-3 11-13 18-24 18-15 0-26-10-26-24 0-15 12-27 25-45Z");
        geometry.Freeze();return geometry;
    }
    public static ImageSource Icon {get;}=CreateIcon();
    static DrawingImage CreateIcon()
    {
        var group=new DrawingGroup();
        group.Children.Add(new GeometryDrawing(new SolidColorBrush(Color.FromRgb(54,53,58)),null,new RectangleGeometry(new Rect(0,0,100,100),23,23)));
        group.Children.Add(new GeometryDrawing(new SolidColorBrush(Color.FromRgb(228,224,220)),null,FlameGeometry));
        var image=new DrawingImage(group);image.Freeze();return image;
    }
    public static ImageSource Flame(Brush fill)
    {
        var group=new DrawingGroup();
        // Preserve the same 100x100 layout box as the enclosed approved icon.
        group.Children.Add(new GeometryDrawing(Brushes.Transparent,null,new RectangleGeometry(new Rect(0,0,100,100))));
        group.Children.Add(new GeometryDrawing(fill,null,FlameGeometry));
        return new DrawingImage(group);
    }
}
