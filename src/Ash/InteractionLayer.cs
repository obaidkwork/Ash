using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Ash;

// A template layer: paint effects underneath the content, never take focus or
// intercept input. Rounded clipping avoids a ripple or glow spilling past a tile.
internal sealed class InteractionLayer : FrameworkElement
{
    FrameworkElement? owner;
    Point hotspot, pressOrigin;
    public static readonly DependencyProperty RadiusProperty=DependencyProperty.Register(
        nameof(Radius),typeof(double),typeof(InteractionLayer),new FrameworkPropertyMetadata(8d,FrameworkPropertyMetadataOptions.AffectsRender));
    public double Radius {get=>(double)GetValue(RadiusProperty);set=>SetValue(RadiusProperty,value);}
    static readonly DependencyProperty HoverAmountProperty=DependencyProperty.Register(
        "HoverAmount",typeof(double),typeof(InteractionLayer),new FrameworkPropertyMetadata(0d,FrameworkPropertyMetadataOptions.AffectsRender));
    static readonly DependencyProperty RippleProgressProperty=DependencyProperty.Register(
        "RippleProgress",typeof(double),typeof(InteractionLayer),new FrameworkPropertyMetadata(1d,FrameworkPropertyMetadataOptions.AffectsRender));
    double HoverAmount=> (double)GetValue(HoverAmountProperty);
    double RippleProgress=> (double)GetValue(RippleProgressProperty);
    public InteractionLayer()
    {
        IsHitTestVisible=false;Focusable=false;
        Loaded+=(_,_)=>Bind(TemplatedParent as FrameworkElement??owner);
        Unloaded+=(_,_)=>Disconnect();
    }
    // Explicit owner for the few non-Control click targets (tab rows).
    FrameworkElement? explicitOwner;
    public void SetOwner(FrameworkElement element){explicitOwner=element;if(IsLoaded)Bind(element);}
    void Bind(FrameworkElement? element)
    {
        element??=explicitOwner;
        if(element==null||ReferenceEquals(owner,element))return;
        Disconnect();owner=element;
        owner.MouseEnter+=Enter;owner.MouseLeave+=Leave;owner.MouseMove+=Move;
        owner.AddHandler(Mouse.PreviewMouseDownEvent,new MouseButtonEventHandler(Down),true);
        owner.AddHandler(Mouse.PreviewMouseUpEvent,new MouseButtonEventHandler(Up),true);
        owner.PreviewKeyDown+=OnOwnerKeyDown;owner.PreviewKeyUp+=OnOwnerKeyUp;
        owner.IsEnabledChanged+=EnabledChanged;
        if(owner.IsMouseOver){hotspot=Mouse.GetPosition(this);AnimateHover(1);}
    }
    void Disconnect()
    {
        if(owner==null)return;
        owner.MouseEnter-=Enter;owner.MouseLeave-=Leave;owner.MouseMove-=Move;
        owner.RemoveHandler(Mouse.PreviewMouseDownEvent,new MouseButtonEventHandler(Down));
        owner.RemoveHandler(Mouse.PreviewMouseUpEvent,new MouseButtonEventHandler(Up));
        owner.PreviewKeyDown-=OnOwnerKeyDown;owner.PreviewKeyUp-=OnOwnerKeyUp;owner.IsEnabledChanged-=EnabledChanged;
        owner=null;
        BeginAnimation(HoverAmountProperty,null);SetValue(HoverAmountProperty,0d);
        BeginAnimation(RippleProgressProperty,null);SetValue(RippleProgressProperty,1d);
    }
    void AnimateHover(double value)
    {
        if(!AshVisuals.Motion){BeginAnimation(HoverAmountProperty,null);SetValue(HoverAmountProperty,value);return;}
        BeginAnimation(HoverAmountProperty,new DoubleAnimation(HoverAmount,value,TimeSpan.FromMilliseconds(135)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
    }
    void Enter(object sender,MouseEventArgs e){if(owner?.IsEnabled!=true)return;hotspot=e.GetPosition(this);AnimateHover(1);}
    void Leave(object sender,MouseEventArgs e){AnimateHover(0);if(!AshVisuals.Motion)SetValue(RippleProgressProperty,1d);}
    void Move(object sender,MouseEventArgs e){hotspot=e.GetPosition(this);InvalidateVisual();}
    void EnabledChanged(object sender,DependencyPropertyChangedEventArgs e)
    {if(owner?.IsEnabled==true&&owner.IsMouseOver)AnimateHover(1);else AnimateHover(0);}
    bool IsNestedClick(object source)
    {
        // A row may contain its own close button. Only that button should ripple.
        for(var node=source as DependencyObject;node!=null&&!ReferenceEquals(node,owner);)
        {
            if(node is ButtonBase or MenuItem or ListBoxItem)return true;
            node=node is Visual or System.Windows.Media.Media3D.Visual3D?VisualTreeHelper.GetParent(node):LogicalTreeHelper.GetParent(node);
        }
        return false;
    }
    void Down(object sender,MouseButtonEventArgs e)
    {if(owner?.IsEnabled==true&&e.ChangedButton==MouseButton.Left&&!IsNestedClick(e.OriginalSource))Press(e.GetPosition(this));}
    void Up(object sender,MouseButtonEventArgs e)
    {if(!AshVisuals.Motion&&e.ChangedButton==MouseButton.Left)SetValue(RippleProgressProperty,1d);}
    void OnOwnerKeyDown(object sender,KeyEventArgs e)
    {if(owner?.IsEnabled==true&&owner.IsKeyboardFocused&&!e.IsRepeat&&e.Key is Key.Enter or Key.Space)Press(new Point(ActualWidth/2,ActualHeight/2));}
    void OnOwnerKeyUp(object sender,KeyEventArgs e)
    {if(!AshVisuals.Motion&&e.Key is Key.Enter or Key.Space)SetValue(RippleProgressProperty,1d);}
    void Press(Point point)
    {
        pressOrigin=point;
        // Reduced motion uses a static pressed wash, released on mouse/key up.
        if(!AshVisuals.Motion){BeginAnimation(RippleProgressProperty,null);SetValue(RippleProgressProperty,.18d);InvalidateVisual();return;}
        BeginAnimation(RippleProgressProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(430)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
        InvalidateVisual();
    }
    protected override void OnRender(DrawingContext dc)
    {
        if(ActualWidth<=0||ActualHeight<=0||owner?.IsEnabled!=true)return;
        var bounds=new Rect(0,0,ActualWidth,ActualHeight);
        double r=Math.Min(Radius,Math.Min(ActualWidth,ActualHeight)/2);
        var clip=new RectangleGeometry(bounds,r,r);
        var ink=AshTheme.Paint("#b0a0ff").Color;
        Color Tone(double a)=>Color.FromArgb((byte)Math.Clamp(Math.Round(a*255),0,255),ink.R,ink.G,ink.B);
        dc.PushClip(clip);
        if(HoverAmount>.001)
        {
            // A soft pointer-local tint, not a persistent outline or a heavy shadow.
            var brush=new RadialGradientBrush{MappingMode=BrushMappingMode.Absolute,Center=hotspot,GradientOrigin=hotspot,
                RadiusX=Math.Clamp(ActualWidth*.62,22,110),RadiusY=Math.Clamp(ActualHeight*.9,20,64)};
            brush.GradientStops.Add(new GradientStop(Tone(.24*HoverAmount),0));
            brush.GradientStops.Add(new GradientStop(Tone(.075*HoverAmount),.55));
            brush.GradientStops.Add(new GradientStop(Tone(0),1));
            dc.DrawRoundedRectangle(brush,null,bounds,r,r);
        }
        var p=RippleProgress;
        if(p<.999)
        {
            if(!AshVisuals.Motion)dc.DrawRoundedRectangle(new SolidColorBrush(Tone(.17)),null,bounds,r,r);
            else
            {
                var maxX=Math.Max(Math.Abs(pressOrigin.X),Math.Abs(ActualWidth-pressOrigin.X));
                var maxY=Math.Max(Math.Abs(pressOrigin.Y),Math.Abs(ActualHeight-pressOrigin.Y));
                var reach=Math.Sqrt(maxX*maxX+maxY*maxY)+2;
                var radius=Math.Max(2,reach*p);
                dc.DrawEllipse(new SolidColorBrush(Tone(.24*(1-p))),new Pen(new SolidColorBrush(Tone(.28*(1-p))),1),pressOrigin,radius,radius);
            }
        }
        dc.Pop();
    }
}
