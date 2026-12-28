using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Ash;

// One stationary origin at the top center. Progress grows clockwise rather
// than a moving dash; the completed rim fades only after actual success.
internal sealed class ToolbarLoadTrace:FrameworkElement
{
    static readonly DependencyProperty FractionProperty=DependencyProperty.Register("Fraction",typeof(double),typeof(ToolbarLoadTrace),new FrameworkPropertyMetadata(0d,FrameworkPropertyMetadataOptions.AffectsRender));
    double Fraction=>(double)GetValue(FractionProperty);
    NavigationProgress? shown;
    bool finishing,animated;
    int generation;
    Color tint=Color.FromRgb(176,160,255);
    public ToolbarLoadTrace()
    {
        IsHitTestVisible=false;Focusable=false;Visibility=Visibility.Hidden;
        Unloaded+=(_,_)=>Reset();
    }
    public void Reset()
    {
        generation++;shown=null;finishing=false;animated=false;
        BeginAnimation(FractionProperty,null);BeginAnimation(OpacityProperty,null);
        SetValue(FractionProperty,0d);Opacity=1;Visibility=Visibility.Hidden;
    }
    public void SetProgress(Guid selected,bool locked,NavigationProgress? state,string color)
    {
        var next=(Color)ColorConverter.ConvertFromString(color);
        if(tint!=next){tint=next;InvalidateVisual();}
        if(locked||state==null)
        {
            if(!locked&&finishing&&shown?.Tab==selected)return;
            Reset();return;
        }
        var current=state.Value;
        var useMotion=AshVisuals.Motion;
        bool same=shown?.Tab==current.Tab&&shown?.Id==current.Id&&!finishing;
        if(same&&shown==state&&animated==useMotion)return;
        if(!same)Reset();
        shown=current;animated=useMotion;Visibility=Visibility.Visible;
        AnimateTo(current.Target,current.DurationMilliseconds,useMotion);
    }
    void AnimateTo(double target,int milliseconds,bool motion)
    {
        double from=Fraction;
        BeginAnimation(FractionProperty,null);
        SetValue(FractionProperty,from);
        if(motion&&target>from)
        {
            SetValue(FractionProperty,target);
            BeginAnimation(FractionProperty,new DoubleAnimation(from,target,TimeSpan.FromMilliseconds(milliseconds)){
                EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseOut},FillBehavior=FillBehavior.Stop
            });
        }
        else SetValue(FractionProperty,target);
    }
    public void Finish(Guid tab,ulong id,bool success)
    {
        if(shown?.Tab!=tab||shown?.Id!=id||Visibility!=Visibility.Visible)return;
        if(!success){Reset();return;}
        finishing=true;int token=++generation;
        bool motion=AshVisuals.Motion;
        AnimateTo(1,150,motion);
        var fade=new DoubleAnimation(1,0,TimeSpan.FromMilliseconds(motion?180:1)){BeginTime=TimeSpan.FromMilliseconds(motion?260:200)};
        fade.Completed+=(_,_)=>{if(generation==token)Reset();};
        BeginAnimation(OpacityProperty,fade);
    }
    protected override void OnRender(DrawingContext dc)
    {
        if(Visibility!=Visibility.Visible||ActualWidth<8||ActualHeight<8||Fraction<=0)return;
        const double inset=1.25,stroke=2;
        var b=new Rect(inset,inset,ActualWidth-2*inset,ActualHeight-2*inset);
        var r=Math.Min(12-inset,Math.Min(b.Width,b.Height)/2);
        double perimeter=ToolbarTraceGeometry.Perimeter(b.Width,b.Height,r);
        if(perimeter<=0)return;
        // An actual clockwise rounded rectangle, starting at top center.
        var path=new StreamGeometry();
        using(var g=path.Open())
        {
            var corner=new Size(r,r);double mid=b.Left+b.Width/2;
            g.BeginFigure(new Point(mid,b.Top),false,false);
            g.LineTo(new Point(b.Right-r,b.Top),true,false);
            g.ArcTo(new Point(b.Right,b.Top+r),corner,0,false,SweepDirection.Clockwise,true,false);
            g.LineTo(new Point(b.Right,b.Bottom-r),true,false);
            g.ArcTo(new Point(b.Right-r,b.Bottom),corner,0,false,SweepDirection.Clockwise,true,false);
            g.LineTo(new Point(b.Left+r,b.Bottom),true,false);
            g.ArcTo(new Point(b.Left,b.Bottom-r),corner,0,false,SweepDirection.Clockwise,true,false);
            g.LineTo(new Point(b.Left,b.Top+r),true,false);
            g.ArcTo(new Point(b.Left+r,b.Top),corner,0,false,SweepDirection.Clockwise,true,false);
            g.LineTo(new Point(mid,b.Top),true,false);
        }
        path.Freeze();
        var pen=new Pen(new SolidColorBrush(tint),stroke){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,DashCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};
        if(Fraction<1)
        {
            double filled=ToolbarTraceGeometry.FilledLength(b.Width,b.Height,r,Fraction);
            // A single growing dash and a gap longer than the entire path.
            pen.DashStyle=new DashStyle(new[]{filled/stroke,perimeter/stroke+4},0);
        }
        dc.DrawGeometry(null,pen,path);
    }
}
