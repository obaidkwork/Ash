using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Data;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace Ash;

internal static class AshVisuals
{
    static Brush Paint(string value) => (Brush)new BrushConverter().ConvertFromString(value)!;
    static Binding Parent(string property) => new(property){RelativeSource=new RelativeSource(RelativeSourceMode.TemplatedParent)};
    public static bool Motion => SystemParameters.ClientAreaAnimation && SystemParameters.MenuAnimation;
    public static void Appear(UIElement element, double fromY=5)
    {
        if (!Motion) return;
        var move=new TranslateTransform(0,fromY);
        element.RenderTransform=move;
        var ease=new CubicEase{EasingMode=EasingMode.EaseOut};
        element.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(165)){EasingFunction=ease});
        move.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(fromY,0,TimeSpan.FromMilliseconds(185)){EasingFunction=ease});
    }
    public static void FadeBrush(Border border, Brush target)
    {
        if(!Motion || target is not SolidColorBrush end){border.Background=target;return;}
        var current=border.Background as SolidColorBrush;
        var brush=new SolidColorBrush(current?.Color??Colors.Transparent);
        border.Background=brush;
        brush.BeginAnimation(SolidColorBrush.ColorProperty,new ColorAnimation(end.Color,TimeSpan.FromMilliseconds(140)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
    }
    static BeginStoryboard Alpha(string target, double value, int ms) {
        var a=new DoubleAnimation{To=value,Duration=TimeSpan.FromMilliseconds(Motion?ms:0)};
        Storyboard.SetTargetName(a,target);Storyboard.SetTargetProperty(a,new PropertyPath(UIElement.OpacityProperty));
        var sb=new Storyboard();sb.Children.Add(a);return new BeginStoryboard{Storyboard=sb};
    }
    // WPF focus adorners appear for keyboard navigation, unlike IsKeyboardFocused (which
    // remains true after mouse clicks). Use a quiet neutral cue without a persistent blue ring.
    public static readonly Style KeyboardCue=CreateKeyboardCue();
    static Style CreateKeyboardCue()
    {
        var style=new Style(typeof(Control));var template=new ControlTemplate(typeof(Control));
        var line=new FrameworkElementFactory(typeof(Border));line.SetValue(Border.CornerRadiusProperty,new CornerRadius(7));line.SetValue(Border.BorderBrushProperty,Paint("#9094a0"));line.SetValue(Border.BorderThicknessProperty,new Thickness(1));line.SetValue(FrameworkElement.MarginProperty,new Thickness(1));line.SetValue(UIElement.IsHitTestVisibleProperty,false);template.VisualTree=line;
        style.Setters.Add(new Setter(Control.TemplateProperty,template));return style;
    }
    public static Style ButtonStyle()
    {
        var style=new Style(typeof(Button));style.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty,KeyboardCue));return style;
    }
    public static ControlTemplate ButtonTemplate(double radius)
    {
        var t=new ControlTemplate(typeof(Button));
        var outer=new FrameworkElementFactory(typeof(Border));outer.SetValue(Border.CornerRadiusProperty,new CornerRadius(radius));outer.SetBinding(Border.BackgroundProperty,Parent("Background"));
        var g=new FrameworkElementFactory(typeof(Grid));outer.AppendChild(g);
        var overlay=new FrameworkElementFactory(typeof(Border));overlay.Name="Highlight";overlay.SetValue(Border.CornerRadiusProperty,new CornerRadius(radius));overlay.SetValue(Border.BackgroundProperty,Paint("#51545f"));overlay.SetValue(UIElement.OpacityProperty,0d);g.AppendChild(overlay);
        var cp=new FrameworkElementFactory(typeof(ContentPresenter));cp.SetBinding(ContentPresenter.HorizontalAlignmentProperty,Parent("HorizontalContentAlignment"));cp.SetBinding(ContentPresenter.MarginProperty,Parent("Padding"));cp.SetValue(ContentPresenter.VerticalAlignmentProperty,VerticalAlignment.Center);g.AppendChild(cp);
        t.VisualTree=outer;
        var hover=new Trigger{Property=UIElement.IsMouseOverProperty,Value=true};hover.EnterActions.Add(Alpha("Highlight",.65,140));hover.ExitActions.Add(Alpha("Highlight",0,140));t.Triggers.Add(hover);
        var press=new Trigger{Property=ButtonBase.IsPressedProperty,Value=true};press.Setters.Add(new Setter(UIElement.OpacityProperty,.75));t.Triggers.Add(press);
        var disabled=new Trigger{Property=UIElement.IsEnabledProperty,Value=false};disabled.Setters.Add(new Setter(UIElement.OpacityProperty,.35));t.Triggers.Add(disabled);return t;
    }
    static readonly Brush MenuFill=Paint("#292b31"), MenuEdge=Paint("#42454e");
    public static Separator Divider()
    {
        // Explicit style prevents the stock WPF menu separator template and double bevel.
        var line=new FrameworkElementFactory(typeof(Border));line.SetValue(Border.BackgroundProperty,Paint("#3c3f47"));line.SetValue(FrameworkElement.HeightProperty,1d);line.SetValue(FrameworkElement.MarginProperty,new Thickness(10,5,10,5));line.SetValue(UIElement.SnapsToDevicePixelsProperty,true);
        var t=new ControlTemplate(typeof(Separator)){VisualTree=line};
        return new Separator{Template=t,Style=null,Margin=new Thickness(0),Padding=new Thickness(0),HorizontalAlignment=HorizontalAlignment.Stretch,Focusable=false,IsHitTestVisible=false};
    }
    // Ash owns every pixel of the matte menu, including the single hairline divider.
    public static ContextMenu Menu()
    {
        var menu=new ContextMenu{Background=MenuFill,Foreground=Paint("#efeff5"),BorderBrush=MenuEdge,BorderThickness=new Thickness(1),Padding=new Thickness(6),MinWidth=224,MaxWidth=340,MaxHeight=440,FontSize=12,FontFamily=new FontFamily(new Uri("pack://application:,,,/"),"./assets/fonts/#Inter, Segoe UI"),FocusVisualStyle=null,UseLayoutRounding=true,SnapsToDevicePixels=true};
        var template=new ControlTemplate(typeof(ContextMenu));
        var shell=new FrameworkElementFactory(typeof(Grid));shell.Name="MenuShell";shell.SetValue(Panel.BackgroundProperty,Brushes.Transparent);
        var border=new FrameworkElementFactory(typeof(Border));border.Name="Panel";border.SetValue(Border.CornerRadiusProperty,new CornerRadius(12));border.SetBinding(Border.BackgroundProperty,Parent("Background"));border.SetBinding(Border.BorderBrushProperty,Parent("BorderBrush"));border.SetBinding(Border.BorderThicknessProperty,Parent("BorderThickness"));border.SetBinding(Border.PaddingProperty,Parent("Padding"));
        var scroll=new FrameworkElementFactory(typeof(ScrollViewer));scroll.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty,ScrollBarVisibility.Auto);scroll.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty,ScrollBarVisibility.Disabled);scroll.SetValue(ScrollViewer.CanContentScrollProperty,false);scroll.AppendChild(new FrameworkElementFactory(typeof(ItemsPresenter)));border.AppendChild(scroll);shell.AppendChild(border);
        var pointer=new FrameworkElementFactory(typeof(Canvas));pointer.Name="Pointer";pointer.SetValue(UIElement.IsHitTestVisibleProperty,false);pointer.SetValue(Panel.ZIndexProperty,2);shell.AppendChild(pointer);template.VisualTree=shell;menu.Template=template;
        var itemStyle=new Style(typeof(MenuItem));itemStyle.Setters.Add(new Setter(Control.ForegroundProperty,Paint("#efeff5")));itemStyle.Setters.Add(new Setter(Control.PaddingProperty,new Thickness(11,6,11,6)));itemStyle.Setters.Add(new Setter(FrameworkElement.MinHeightProperty,32d));itemStyle.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty,null));
        var itemTemplate=new ControlTemplate(typeof(MenuItem));
        var grid=new FrameworkElementFactory(typeof(Grid));grid.SetValue(Panel.BackgroundProperty,Brushes.Transparent);
        var highlight=new FrameworkElementFactory(typeof(Border));highlight.Name="RowHover";highlight.SetValue(Border.BackgroundProperty,Paint("#3b3e46"));highlight.SetValue(Border.CornerRadiusProperty,new CornerRadius(7));highlight.SetValue(UIElement.OpacityProperty,0d);grid.AppendChild(highlight);
        var header=new FrameworkElementFactory(typeof(ContentPresenter));header.SetValue(ContentPresenter.ContentSourceProperty,"Header");header.SetValue(ContentPresenter.RecognizesAccessKeyProperty,true);header.SetValue(ContentPresenter.VerticalAlignmentProperty,VerticalAlignment.Center);header.SetBinding(FrameworkElement.MarginProperty,Parent("Padding"));grid.AppendChild(header);itemTemplate.VisualTree=grid;
        var hi=new Trigger{Property=MenuItem.IsHighlightedProperty,Value=true};hi.EnterActions.Add(Alpha("RowHover",1,115));hi.ExitActions.Add(Alpha("RowHover",0,115));itemTemplate.Triggers.Add(hi);
        var off=new Trigger{Property=UIElement.IsEnabledProperty,Value=false};off.Setters.Add(new Setter(UIElement.OpacityProperty,.8));itemTemplate.Triggers.Add(off);
        itemStyle.Setters.Add(new Setter(Control.TemplateProperty,itemTemplate));menu.Resources.Add(typeof(MenuItem),itemStyle);
        menu.Opened+=(_,_)=>{
            foreach(var row in menu.Items.OfType<MenuItem>())row.Style=itemStyle;
            menu.ApplyTemplate();
            if(menu.Template.FindName("Panel",menu) is Border body)body.Margin=menu.Placement==PlacementMode.Custom?new Thickness(0,8,0,8):new Thickness(0);
            if(menu.Template.FindName("MenuShell",menu) is UIElement panel)Appear(panel,0);
            menu.Dispatcher.BeginInvoke(DispatcherPriority.Loaded,new Action(()=>UpdatePointer(menu)));
        };
        menu.SizeChanged+=(_,_)=>{if(menu.IsOpen)menu.Dispatcher.BeginInvoke(DispatcherPriority.Loaded,new Action(()=>UpdatePointer(menu)));};
        return menu;
    }
    static void UpdatePointer(ContextMenu menu)
    {
        if(!menu.IsOpen||menu.Template.FindName("Pointer",menu) is not Canvas canvas)return;
        canvas.Children.Clear();
        if(menu.Placement!=PlacementMode.Custom||menu.PlacementTarget is not FrameworkElement target||!target.IsLoaded||menu.ActualWidth<36||menu.ActualHeight<16)return;
        Point p;
        try{p=menu.PointFromScreen(target.PointToScreen(new Point(target.ActualWidth/2,target.ActualHeight/2)));}catch(InvalidOperationException){return;}
        var x=MenuPointerGeometry.TipX(p.X,menu.ActualWidth);
        bool above=MenuPointerGeometry.IsAbove(p.Y,menu.ActualHeight);
        // Pointer base overlaps the panel's one-pixel stroke, so no seam crosses the tail.
        var fill=new System.Windows.Shapes.Path{Data=Geometry.Parse(above?"M0,0 L8,8 L16,0 Z":"M0,8 L8,0 L16,8 Z"),Fill=MenuFill,Stretch=Stretch.None};
        var edge=new System.Windows.Shapes.Path{Data=Geometry.Parse(above?"M0,0 L8,8 L16,0":"M0,8 L8,0 L16,8"),Stroke=MenuEdge,StrokeThickness=1,StrokeLineJoin=PenLineJoin.Round,Stretch=Stretch.None};
        double y=above?menu.ActualHeight-9:1;
        foreach(var shape in new Shape[]{fill,edge}){Canvas.SetLeft(shape,x-8);Canvas.SetTop(shape,y);canvas.Children.Add(shape);}
    }
    public static void Open(ContextMenu menu, FrameworkElement anchor, bool above=true)
    {
        menu.PlacementTarget=anchor;menu.Placement=PlacementMode.Custom;
        menu.CustomPopupPlacementCallback=(popup,target,offset)=>{
            double x=(target.Width-popup.Width)/2+offset.X;
            var top=new CustomPopupPlacement(new Point(x,-popup.Height-3+offset.Y),PopupPrimaryAxis.Horizontal);
            var bottom=new CustomPopupPlacement(new Point(x,target.Height+3+offset.Y),PopupPrimaryAxis.Horizontal);
            return above?new[]{top,bottom}:new[]{bottom,top};
        };
        menu.ApplyTemplate();
        if(menu.Template.FindName("Panel",menu) is Border body)body.Margin=new Thickness(0,8,0,8);
        // Keep menus connected to their real button when the sidebar slides or the window moves.
        Point last=new(double.NaN,double.NaN);
        EventHandler reposition=(_,_)=>{
            if(!menu.IsOpen||!anchor.IsLoaded)return;
            Point now;try{now=anchor.PointToScreen(new Point());}catch(InvalidOperationException){return;}
            if(now==last)return;last=now;
            menu.HorizontalOffset=menu.HorizontalOffset==0?.001:0; // invalidate native popup placement
            menu.Dispatcher.BeginInvoke(DispatcherPriority.Loaded,new Action(()=>UpdatePointer(menu)));
        };
        anchor.LayoutUpdated+=reposition;
        menu.Closed+=(_,_)=>anchor.LayoutUpdated-=reposition;
        menu.IsOpen=true;
    }
}
