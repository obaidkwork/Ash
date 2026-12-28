using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace Ash;

/// <summary>
/// Live, rounded glass backdrop for a floating Border. Add this Canvas as a sibling
/// immediately beneath its corresponding Border; source must be an independent
/// background Grid which never contains this Canvas or the floating control.
/// The source is sampled in its own coordinate space without screenshots, disk
/// writes, page scripts, or duplicate inputs; only the sampled layer is blurred.
/// </summary>
internal sealed class FrostedBackdrop:Canvas
{
    const double Blur=18,Pad=36;
    readonly FrameworkElement source;
    readonly Border target;
    readonly Canvas crop=new(){ClipToBounds=true,IsHitTestVisible=false};
    readonly Rectangle sample=new(){IsHitTestVisible=false};
    readonly VisualBrush brush=new()
    {
        AutoLayoutContent=false,Stretch=Stretch.Fill,TileMode=TileMode.None,
        ViewboxUnits=BrushMappingMode.Absolute,ViewportUnits=BrushMappingMode.RelativeToBoundingBox,
        Viewport=new Rect(0,0,1,1),AlignmentX=AlignmentX.Left,AlignmentY=AlignmentY.Top
    };
    readonly RectangleGeometry clip=new();
    bool enabled,subscribed;
    long followUntil;
    Rect previousTarget=Rect.Empty,previousSource=Rect.Empty;
    CornerRadius previousCorners;

    public FrostedBackdrop(FrameworkElement source,Border target)
    {
        this.source=source;this.target=target;
        IsHitTestVisible=false;Focusable=false;Visibility=Visibility.Collapsed;
        crop.Clip=clip;
        sample.Fill=brush;
        sample.Effect=new BlurEffect{Radius=Blur,KernelType=KernelType.Gaussian,RenderingBias=RenderingBias.Performance};
        crop.Children.Add(sample);Children.Add(crop);
        Loaded+=(_,_)=>{
            target.IsVisibleChanged+=TargetVisibleChanged;
            target.SizeChanged+=GeometryChanged;
            target.LayoutUpdated+=LayoutChanged;
            source.SizeChanged+=GeometryChanged;
            source.IsVisibleChanged+=TargetVisibleChanged;
            Synchronize();
        };
        Unloaded+=(_,_)=>{
            target.IsVisibleChanged-=TargetVisibleChanged;
            target.SizeChanged-=GeometryChanged;
            target.LayoutUpdated-=LayoutChanged;
            source.SizeChanged-=GeometryChanged;
            source.IsVisibleChanged-=TargetVisibleChanged;
            StopRendering();
        };
    }
    void TargetVisibleChanged(object sender,DependencyPropertyChangedEventArgs e)=>Synchronize();
    void GeometryChanged(object sender,SizeChangedEventArgs e)=>Synchronize();
    void LayoutChanged(object? sender,EventArgs e){if(enabled&&Visibility==Visibility.Visible)Position();}
    public void SetEnabled(bool value)
    {
        // Visibility and layout changes already have their own subscriptions.
        // RefreshChrome may set the same value repeatedly on busy pages.
        if(enabled==value)return;
        enabled=value;
        Synchronize();
    }
    void Synchronize()
    {
        if(!enabled||!target.IsVisible||!source.IsVisible||!IsLoaded)
        {
            StopRendering();return;
        }
        // Refuse configurations that include our own visual (recursive brush).
        for(DependencyObject? visual=this;visual!=null;visual=VisualTreeHelper.GetParent(visual))
            if(ReferenceEquals(visual,source)){StopRendering();return;}
        if(Visibility!=Visibility.Visible)Visibility=Visibility.Visible;
        if(brush.Visual!=source)brush.Visual=source;
        // LayoutUpdated handles ordinary resize/position changes. Follow the short
        // opening animation only; do not force a perpetual rendering loop.
        followUntil=Stopwatch.GetTimestamp()+Stopwatch.Frequency/3;
        if(!subscribed){CompositionTarget.Rendering+=Render;subscribed=true;}
        Position();
    }
    void StopRendering()
    {
        EndAnimationTracking();
        brush.Visual=null;
        if(Visibility!=Visibility.Collapsed)Visibility=Visibility.Collapsed;
        previousTarget=previousSource=Rect.Empty;
    }
    void EndAnimationTracking()
    {
        if(subscribed){CompositionTarget.Rendering-=Render;subscribed=false;}
    }
    void Render(object? sender,EventArgs e)
    {
        if(!enabled||!target.IsVisible||!source.IsVisible||!IsLoaded){StopRendering();return;}
        Position();
        if(Stopwatch.GetTimestamp()>=followUntil)EndAnimationTracking();
    }
    void Position()
    {
        if(target.ActualWidth<=0||target.ActualHeight<=0||!target.IsLoaded||!source.IsLoaded)return;
        Rect targetRect,sourceRect;
        try
        {
            var bounds=new Rect(0,0,target.ActualWidth,target.ActualHeight);
            targetRect=target.TransformToVisual(this).TransformBounds(bounds);
            sourceRect=target.TransformToVisual(source).TransformBounds(bounds);
        }catch(InvalidOperationException){return;}
        if(targetRect.Width<=0||targetRect.Height<=0||
           !double.IsFinite(targetRect.X)||!double.IsFinite(targetRect.Y)||
           !double.IsFinite(sourceRect.X)||!double.IsFinite(sourceRect.Y))return;
        if(targetRect==previousTarget&&sourceRect==previousSource&&target.CornerRadius==previousCorners)return;
        previousTarget=targetRect;previousSource=sourceRect;previousCorners=target.CornerRadius;
        // Overscan by 2 blur radii so the kernel receives neighboring page pixels
        // instead of blurring the control's raw clip edge.
        Canvas.SetLeft(crop,targetRect.X);Canvas.SetTop(crop,targetRect.Y);
        crop.Width=targetRect.Width;crop.Height=targetRect.Height;
        clip.Rect=new Rect(0,0,crop.Width,crop.Height);
        clip.RadiusX=clip.RadiusY=Math.Min(target.CornerRadius.TopLeft,Math.Min(crop.Width,crop.Height)/2);
        Canvas.SetLeft(sample,-Pad);Canvas.SetTop(sample,-Pad);
        sample.Width=crop.Width+2*Pad;sample.Height=crop.Height+2*Pad;
        brush.Viewbox=new Rect(sourceRect.X-Pad,sourceRect.Y-Pad,sourceRect.Width+2*Pad,sourceRect.Height+2*Pad);
    }
}
