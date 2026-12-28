using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Ash;

// This is an indeterminate indication of real main-frame loading, not an
// invented byte percentage. A single light trace orbits the actual toolbar rim.
internal sealed class ToolbarLoadTrace:FrameworkElement
{
    static readonly DependencyProperty PhaseProperty=DependencyProperty.Register("Phase",typeof(double),typeof(ToolbarLoadTrace),new FrameworkPropertyMetadata(0d,FrameworkPropertyMetadataOptions.AffectsRender));
    double Phase=>(double)GetValue(PhaseProperty);
    bool loading,animated;
    Color tint=Color.FromRgb(176,160,255);
    public ToolbarLoadTrace()
    {
        IsHitTestVisible=false;Focusable=false;Visibility=Visibility.Hidden;
        Unloaded+=(_,_)=>SetLoading(false,"#b0a0ff");
    }
    public void SetLoading(bool active,string color)
    {
        var next=(Color)ColorConverter.ConvertFromString(color);
        if(tint!=next){tint=next;InvalidateVisual();}
        bool useMotion=active&&AshVisuals.Motion;
        if(loading==active&&animated==useMotion)return;
        loading=active;animated=useMotion;
        BeginAnimation(PhaseProperty,null);
        SetValue(PhaseProperty,0d);
        Visibility=active?Visibility.Visible:Visibility.Hidden;
        if(useMotion)
            BeginAnimation(PhaseProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(1750)){RepeatBehavior=RepeatBehavior.Forever});
        InvalidateVisual();
    }
    protected override void OnRender(DrawingContext dc)
    {
        if(!loading||ActualWidth<8||ActualHeight<8)return;
        const double inset=1.25,stroke=2;
        var bounds=new Rect(inset,inset,ActualWidth-2*inset,ActualHeight-2*inset);
        var r=Math.Min(12-inset,Math.Min(bounds.Width,bounds.Height)/2);
        var perimeter=ToolbarTraceGeometry.Perimeter(bounds.Width,bounds.Height,r);
        if(perimeter<=0)return;
        var pen=new Pen(new SolidColorBrush(tint),stroke){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,DashCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};
        if(animated)
        {
            double length=perimeter/stroke;
            // Approximately one quarter of the rim is illuminated at a time.
            // The complete dash pattern equals the perimeter, so it wraps seamlessly.
            pen.DashStyle=new DashStyle(new[]{length*.26,length*.74},-Phase*length);
        }
        dc.DrawRoundedRectangle(null,pen,bounds,r,r);
    }
}
