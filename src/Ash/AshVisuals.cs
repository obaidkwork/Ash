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
    static Brush Paint(string value) => AshTheme.Paint(value);
    static void Theme(FrameworkElementFactory f,DependencyProperty p,string hex)=>f.SetResourceReference(p,AshTheme.Resource(hex));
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
        var line=new FrameworkElementFactory(typeof(Border));line.SetValue(Border.CornerRadiusProperty,new CornerRadius(8));Theme(line,Border.BorderBrushProperty,"#9094a0");line.SetValue(Border.BorderThicknessProperty,new Thickness(1));line.SetValue(FrameworkElement.MarginProperty,new Thickness(1));line.SetValue(UIElement.IsHitTestVisibleProperty,false);template.VisualTree=line;
        style.Setters.Add(new Setter(Control.TemplateProperty,template));return style;
    }
    public static Style ButtonStyle()
    {
        var style=new Style(typeof(Button));style.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty,KeyboardCue));style.Setters.Add(new Setter(Control.BorderThicknessProperty,new Thickness(0)));return style;
    }
    public static Style TextFieldStyle()
    {
        var style=new Style(typeof(TextBox));
        style.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty,KeyboardCue));
        var template=new ControlTemplate(typeof(TextBox));
        var border=new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.CornerRadiusProperty,new CornerRadius(8));
        border.SetBinding(Border.BackgroundProperty,Parent("Background"));
        border.SetBinding(Border.BorderBrushProperty,Parent("BorderBrush"));
        border.SetBinding(Border.BorderThicknessProperty,Parent("BorderThickness"));
        var host=new FrameworkElementFactory(typeof(ScrollViewer));host.Name="PART_ContentHost";
        host.SetValue(UIElement.FocusableProperty,false);host.SetBinding(FrameworkElement.VerticalAlignmentProperty,Parent("VerticalContentAlignment"));
        host.SetBinding(FrameworkElement.MarginProperty,Parent("Padding"));
        host.SetBinding(ScrollViewer.VerticalScrollBarVisibilityProperty,Parent("VerticalScrollBarVisibility"));
        host.SetBinding(ScrollViewer.HorizontalScrollBarVisibilityProperty,Parent("HorizontalScrollBarVisibility"));
        border.AppendChild(host);template.VisualTree=border;
        style.Setters.Add(new Setter(Control.TemplateProperty,template));return style;
    }
    public static ControlTemplate ButtonTemplate(double radius)
    {
        var t=new ControlTemplate(typeof(Button));
        var outer=new FrameworkElementFactory(typeof(Border));outer.SetValue(Border.CornerRadiusProperty,new CornerRadius(radius));outer.SetBinding(Border.BackgroundProperty,Parent("Background"));
        outer.SetBinding(Border.BorderBrushProperty,Parent("BorderBrush"));outer.SetBinding(Border.BorderThicknessProperty,Parent("BorderThickness"));
        var g=new FrameworkElementFactory(typeof(Grid));outer.AppendChild(g);
        var overlay=new FrameworkElementFactory(typeof(Border));overlay.Name="Highlight";overlay.SetValue(Border.CornerRadiusProperty,new CornerRadius(radius));Theme(overlay,Border.BackgroundProperty,"#51545f");overlay.SetValue(UIElement.OpacityProperty,0d);g.AppendChild(overlay);g.AppendChild(Interaction(radius));
        var cp=new FrameworkElementFactory(typeof(ContentPresenter));cp.SetBinding(ContentPresenter.HorizontalAlignmentProperty,Parent("HorizontalContentAlignment"));cp.SetBinding(ContentPresenter.MarginProperty,Parent("Padding"));cp.SetValue(ContentPresenter.VerticalAlignmentProperty,VerticalAlignment.Center);g.AppendChild(cp);
        t.VisualTree=outer;
        var hover=new Trigger{Property=UIElement.IsMouseOverProperty,Value=true};hover.EnterActions.Add(Alpha("Highlight",.28,140));hover.ExitActions.Add(Alpha("Highlight",0,140));t.Triggers.Add(hover);
        var disabled=new Trigger{Property=UIElement.IsEnabledProperty,Value=false};disabled.Setters.Add(new Setter(UIElement.OpacityProperty,.35));t.Triggers.Add(disabled);return t;
    }

    // Insert this before a template's content so all glyphs remain crisp above the effect.
    public static FrameworkElementFactory Interaction(double radius=8)
    {
        var effect=new FrameworkElementFactory(typeof(InteractionLayer));
        effect.SetValue(InteractionLayer.RadiusProperty,radius);return effect;
    }
    // Manually drawn clickable rows also use the same visual treatment.
    public static void Interactive(FrameworkElement element,double radius=8)
    {
        // Border rows have a single child. Wrap it without changing its layout.
        if(element is not Border border)return;
        if(border.Child is Grid existing&&existing.Children.OfType<InteractionLayer>().Any())return;
        var content=border.Child;border.Child=null;
        var layer=new InteractionLayer{Radius=radius};layer.SetOwner(border);
        var host=new Grid();host.Children.Add(layer);if(content!=null)host.Children.Add(content);
        border.Child=host;
    }
    public static Separator Divider()
    {
        // Explicit style prevents the stock WPF menu separator template and double bevel.
        var line=new FrameworkElementFactory(typeof(Border));Theme(line,Border.BackgroundProperty,"#3c3f47");line.SetValue(FrameworkElement.HeightProperty,1d);line.SetValue(FrameworkElement.MarginProperty,new Thickness(10,5,10,5));line.SetValue(UIElement.SnapsToDevicePixelsProperty,true);
        var t=new ControlTemplate(typeof(Separator)){VisualTree=line};
        return new Separator{Template=t,Style=null,Margin=new Thickness(0),Padding=new Thickness(0),HorizontalAlignment=HorizontalAlignment.Stretch,Focusable=false,IsHitTestVisible=false};
    }
    // Ash owns every pixel of the matte menu, including the single hairline divider.
    public static ContextMenu Menu()
    {
        var menu=new ContextMenu{Background=Paint("#292b31"),Foreground=Paint("#efeff5"),BorderBrush=Paint("#42454e"),BorderThickness=new Thickness(1),Padding=new Thickness(6),MinWidth=224,MaxWidth=340,FontSize=12,FontFamily=new FontFamily(new Uri("pack://application:,,,/"),"./assets/fonts/#Inter, Segoe UI"),FocusVisualStyle=null,UseLayoutRounding=true,SnapsToDevicePixels=true};
        var template=new ControlTemplate(typeof(ContextMenu));
        var shell=new FrameworkElementFactory(typeof(Grid));shell.Name="MenuShell";shell.SetValue(Panel.BackgroundProperty,Brushes.Transparent);
        var border=new FrameworkElementFactory(typeof(Border));border.Name="Panel";border.SetValue(Border.CornerRadiusProperty,new CornerRadius(12));border.SetBinding(Border.BackgroundProperty,Parent("Background"));border.SetBinding(Border.BorderBrushProperty,Parent("BorderBrush"));border.SetBinding(Border.BorderThicknessProperty,Parent("BorderThickness"));border.SetBinding(Border.PaddingProperty,Parent("Padding"));
        var scroll=new FrameworkElementFactory(typeof(ScrollViewer));scroll.SetValue(FrameworkElement.StyleProperty,FloatingScrollViewer());scroll.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty,ScrollBarVisibility.Auto);scroll.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty,ScrollBarVisibility.Disabled);scroll.SetValue(ScrollViewer.CanContentScrollProperty,false);scroll.AppendChild(new FrameworkElementFactory(typeof(ItemsPresenter)));border.AppendChild(scroll);shell.AppendChild(border);
        var pointer=new FrameworkElementFactory(typeof(Canvas));pointer.Name="Pointer";pointer.SetValue(UIElement.IsHitTestVisibleProperty,false);pointer.SetValue(Panel.ZIndexProperty,2);shell.AppendChild(pointer);template.VisualTree=shell;menu.Template=template;
        var itemStyle=new Style(typeof(MenuItem));itemStyle.Setters.Add(new Setter(Control.ForegroundProperty,new DynamicResourceExtension(AshTheme.Resource("#efeff5"))));itemStyle.Setters.Add(new Setter(Control.PaddingProperty,new Thickness(11,6,11,6)));itemStyle.Setters.Add(new Setter(FrameworkElement.MinHeightProperty,32d));itemStyle.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty,null));
        var itemTemplate=new ControlTemplate(typeof(MenuItem));
        var grid=new FrameworkElementFactory(typeof(Grid));grid.SetValue(Panel.BackgroundProperty,Brushes.Transparent);
        var highlight=new FrameworkElementFactory(typeof(Border));highlight.Name="RowHover";Theme(highlight,Border.BackgroundProperty,"#3b3e46");highlight.SetValue(Border.CornerRadiusProperty,new CornerRadius(8));highlight.SetValue(UIElement.OpacityProperty,0d);grid.AppendChild(highlight);grid.AppendChild(Interaction());
        var layout=new FrameworkElementFactory(typeof(DockPanel));layout.SetBinding(FrameworkElement.MarginProperty,Parent("Padding"));
        var keys=new FrameworkElementFactory(typeof(TextBlock)); keys.SetValue(DockPanel.DockProperty,Dock.Right);keys.SetBinding(TextBlock.TextProperty,Parent("InputGestureText"));keys.SetValue(TextBlock.FontSizeProperty,9d);keys.SetValue(TextBlock.FontWeightProperty,FontWeights.Medium);Theme(keys,TextBlock.ForegroundProperty,"#9396a5");keys.SetValue(FrameworkElement.MarginProperty,new Thickness(16,0,0,0));keys.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);keys.Name="Shortcut";layout.AppendChild(keys);
        var icon=new FrameworkElementFactory(typeof(ContentPresenter));icon.Name="MenuIcon";icon.SetValue(DockPanel.DockProperty,Dock.Left);icon.SetBinding(ContentPresenter.ContentProperty,Parent("Icon"));icon.SetValue(FrameworkElement.WidthProperty,18d);icon.SetValue(FrameworkElement.HeightProperty,18d);icon.SetValue(FrameworkElement.MarginProperty,new Thickness(0,0,10,0));icon.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);icon.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Center);layout.AppendChild(icon);
        var header=new FrameworkElementFactory(typeof(ContentPresenter));header.SetValue(ContentPresenter.ContentSourceProperty,"Header");header.SetValue(ContentPresenter.RecognizesAccessKeyProperty,true);header.SetValue(ContentPresenter.VerticalAlignmentProperty,VerticalAlignment.Center);layout.AppendChild(header);grid.AppendChild(layout);itemTemplate.VisualTree=grid;
        var noIcon=new Trigger{Property=MenuItem.IconProperty,Value=null};noIcon.Setters.Add(new Setter(UIElement.VisibilityProperty,Visibility.Collapsed,"MenuIcon"));itemTemplate.Triggers.Add(noIcon);
        var noKeys=new Trigger{Property=MenuItem.InputGestureTextProperty,Value=""};noKeys.Setters.Add(new Setter(UIElement.VisibilityProperty,Visibility.Collapsed,"Shortcut"));itemTemplate.Triggers.Add(noKeys);
        var hi=new Trigger{Property=MenuItem.IsHighlightedProperty,Value=true};hi.EnterActions.Add(Alpha("RowHover",.7,115));hi.ExitActions.Add(Alpha("RowHover",0,115));itemTemplate.Triggers.Add(hi);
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
    // ToolTipService.Top anchors an edge (and can change with handedness).
    // Use the measured popup and target sizes, so every hint is centered.
    static CustomPopupPlacement[] TooltipPlacement(Size popup,Size target,Point offset,bool above)
    {
        double x=(target.Width-popup.Width)/2+offset.X;
        var top=new CustomPopupPlacement(new Point(x,-popup.Height-8+offset.Y),PopupPrimaryAxis.Horizontal);
        var bottom=new CustomPopupPlacement(new Point(x,target.Height+8+offset.Y),PopupPrimaryAxis.Horizontal);
        return above?new[]{top,bottom}:new[]{bottom,top};
    }
    public static void CenterTooltip(FrameworkElement element,string text,bool preferAbove=true)
    {
        // Keep service lifecycle, keyboard access and hover delays; only replace geometry.
        ToolTipService.SetPlacement(element,PlacementMode.Custom);
        ToolTipService.SetHorizontalOffset(element,0);
        ToolTipService.SetVerticalOffset(element,0);
        element.ToolTip=new ToolTip{Content=text,Placement=PlacementMode.Custom,PlacementTarget=element,
            CustomPopupPlacementCallback=(p,t,o)=>TooltipPlacement(p,t,o,preferAbove)};
    }
    public static Style TooltipStyle()
    {
        var style=new Style(typeof(ToolTip));style.Setters.Add(new Setter(Control.FontFamilyProperty,new FontFamily(new Uri("pack://application:,,,/"),"./assets/fonts/#Inter, Segoe UI")));
        style.Setters.Add(new Setter(Control.FontSizeProperty,11d));style.Setters.Add(new Setter(Control.ForegroundProperty,new DynamicResourceExtension(AshTheme.Resource("#efeff5"))));
        style.Setters.Add(new Setter(ToolTip.PlacementProperty,PlacementMode.Custom));
        style.Setters.Add(new Setter(ToolTip.CustomPopupPlacementCallbackProperty,new CustomPopupPlacementCallback((p,t,o)=>TooltipPlacement(p,t,o,true))));
        style.Setters.Add(new Setter(FrameworkElement.MaxWidthProperty,340d));
        var template=new ControlTemplate(typeof(ToolTip));var panel=new FrameworkElementFactory(typeof(Border));Theme(panel,Border.BackgroundProperty,"#292b31");Theme(panel,Border.BorderBrushProperty,"#42454e");panel.SetValue(Border.BorderThicknessProperty,new Thickness(1));panel.SetValue(Border.CornerRadiusProperty,new CornerRadius(8));panel.SetValue(Border.PaddingProperty,new Thickness(10,6,10,6));panel.SetValue(UIElement.SnapsToDevicePixelsProperty,true);
        var label=new FrameworkElementFactory(typeof(TextBlock));label.SetBinding(TextBlock.TextProperty,Parent("Content"));label.SetValue(TextBlock.TextWrappingProperty,TextWrapping.Wrap);label.SetValue(TextBlock.TextAlignmentProperty,TextAlignment.Center);panel.AppendChild(label);template.VisualTree=panel;style.Setters.Add(new Setter(Control.TemplateProperty,template));return style;
    }
    static ResourceDictionary? scrollStyles;
    static ResourceDictionary ScrollStyles()
    {
        AshTheme.Resource("#9396a5");
        return scrollStyles??=new ResourceDictionary{Source=new Uri("pack://application:,,,/Scrollbars.xaml")};
    }
    public static Style ThinScrollbars()=>(Style)ScrollStyles()["ThinScrollbars"];
    public static Style FloatingScrollViewer()=>(Style)ScrollStyles()["FloatingScrollViewer"];

    public static Brush NewTabBackground(BrowserAppearance appearance)
    {
        var (start,middle,end)=BrowserPalette.NewTabGradient(appearance);
        Color C(string hex)=>(Color)ColorConverter.ConvertFromString(hex);
        var gradient=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(1,1)};
        gradient.GradientStops.Add(new GradientStop(C(start),0));
        gradient.GradientStops.Add(new GradientStop(C(middle),.47));
        gradient.GradientStops.Add(new GradientStop(C(end),1));
        gradient.Freeze();return gradient;
    }

    // Colored glass coating. For real controls FrostedBackdrop underneath
    // supplies live Gaussian blur; foreground actions and text are not blurred.
    public static void ApplyGlassSurface(Border surface,BrowserAppearance appearance,bool shelf)
    {
        if(!appearance.GlassEnabled)
        {
            surface.Background=(Brush)new BrushConverter().ConvertFromString(BrowserPalette.Color(shelf?"#30333a":"#27292e",appearance))!;
            surface.BorderBrush=Brushes.Transparent;return;
        }
        bool light=appearance.Theme=="Light";
        var tint=BrowserAppearance.ValidTint(appearance.Tint)?appearance.Tint:"#b0a0ff";
        Color Shade(string value,byte alpha,double mix)
        {
            var c=(Color)ColorConverter.ConvertFromString(BrowserPalette.Mix(value,tint,mix));
            return Color.FromArgb(alpha,c.R,c.G,c.B);
        }
        var glass=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(1,1)};
        // Dark glass remains graphite and light glass stays light over both
        // bright and dark pages. The address well adds contrast for tiny text.
        if(light)
        {
            glass.GradientStops.Add(new GradientStop(Shade("#ffffff",shelf?(byte)143:(byte)171,.035),0));
            glass.GradientStops.Add(new GradientStop(Shade("#f5f5f5",shelf?(byte)156:(byte)182,.025),.48));
            glass.GradientStops.Add(new GradientStop(Shade("#ffffff",shelf?(byte)142:(byte)170,.04),1));
        }
        else
        {
            glass.GradientStops.Add(new GradientStop(Shade("#181818",shelf?(byte)142:(byte)177,.05),0));
            glass.GradientStops.Add(new GradientStop(Shade("#151515",shelf?(byte)164:(byte)187,.035),.48));
            glass.GradientStops.Add(new GradientStop(Shade("#1c1c1c",shelf?(byte)140:(byte)175,.06),1));
        }
        surface.Background=glass;
        var rim=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(1,1)};
        if(light)
        {
            rim.GradientStops.Add(new GradientStop(Color.FromArgb(240,255,255,255),0));
            rim.GradientStops.Add(new GradientStop(Color.FromArgb(96,175,175,175),.50));
            rim.GradientStops.Add(new GradientStop(Color.FromArgb(155,255,255,255),1));
        }
        else
        {
            rim.GradientStops.Add(new GradientStop(Color.FromArgb(138,248,248,248),0));
            rim.GradientStops.Add(new GradientStop(Color.FromArgb(57,195,195,195),.50));
            rim.GradientStops.Add(new GradientStop(Color.FromArgb(83,235,235,235),1));
        }
        surface.BorderBrush=rim;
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
        var fill=new System.Windows.Shapes.Path{Data=Geometry.Parse(above?"M0,0 L8,8 L16,0 Z":"M0,8 L8,0 L16,8 Z"),Fill=menu.Background,Stretch=Stretch.None};
        var edge=new System.Windows.Shapes.Path{Data=Geometry.Parse(above?"M0,0 L8,8 L16,0":"M0,8 L8,0 L16,8"),Stroke=menu.BorderBrush,StrokeThickness=1,StrokeLineJoin=PenLineJoin.Round,Stretch=Stretch.None};
        double y=above?menu.ActualHeight-9:1;
        foreach(var shape in new Shape[]{fill,edge}){Canvas.SetLeft(shape,x-8);Canvas.SetTop(shape,y);canvas.Children.Add(shape);}
    }
    public static void Open(ContextMenu menu, FrameworkElement anchor, bool above=true,double gap=12)
    {
        menu.PlacementTarget=anchor;menu.Placement=PlacementMode.Custom;
        // Natural content height on normal windows; restrict only to space actually
        // available beside the anchor, accounting for the monitor work area at its DPI.
        bool placementAbove=above;
        var owner=Window.GetWindow(anchor);
        double naturalMin=menu.MinWidth,naturalMax=menu.MaxWidth;
        (double Left,double Right) horizontal=(double.NegativeInfinity,double.PositiveInfinity);
        void FitMenu()
        {
            if(owner==null||!anchor.IsLoaded||owner.ActualWidth<=0)return;
            var position=anchor.TranslatePoint(new Point(),owner);
            double upper=Math.Max(0,position.Y),lower=Math.Max(0,owner.ActualHeight-position.Y-anchor.ActualHeight);
            double monitorLeft=double.NegativeInfinity,monitorRight=double.PositiveInfinity;
            var hwnd=new System.Windows.Interop.WindowInteropHelper(owner).Handle;
            if(hwnd!=IntPtr.Zero&&WindowPlacement.MonitorWorkArea(hwnd) is PixelRect work)
            {
                try
                {
                    var dpi=VisualTreeHelper.GetDpi(anchor);
                    var origin=anchor.PointToScreen(new Point());
                    double anchorBottom=anchor.PointToScreen(new Point(0,anchor.ActualHeight)).Y;
                    upper=Math.Max(0,Math.Min(upper,(origin.Y-work.Top)/dpi.DpiScaleY));
                    lower=Math.Max(0,Math.Min(lower,(work.Bottom-anchorBottom)/dpi.DpiScaleY));
                    monitorLeft=(work.Left-origin.X)/dpi.DpiScaleX;
                    monitorRight=(work.Right-origin.X)/dpi.DpiScaleX;
                }catch(InvalidOperationException){}
            }
            horizontal=MenuPointerGeometry.HorizontalBounds(owner.ActualWidth,position.X,monitorLeft,monitorRight);
            // Keep the original natural minimum/maximum, shrinking only when
            // the window/monitor intersection cannot accommodate them.
            var width=Math.Max(1,Math.Floor(horizontal.Right-horizontal.Left));
            var min=Math.Min(naturalMin,width);var max=Math.Min(naturalMax,width);
            if(menu.MinWidth!=min)menu.MinWidth=min;
            if(menu.MaxWidth!=max)menu.MaxWidth=max;
            placementAbove=MenuPointerGeometry.PreferAbove(above,upper,lower,gap);
            var height=MenuPointerGeometry.FitHeight(placementAbove?upper:lower,gap);
            if(menu.MaxHeight!=height)menu.MaxHeight=height;
        }
        FitMenu();
        menu.CustomPopupPlacementCallback=(popup,target,offset)=>{
            double x=MenuPointerGeometry.FitX(popup.Width,target.Width,horizontal.Left,horizontal.Right,offset.X);
            var top=new CustomPopupPlacement(new Point(x,-popup.Height-gap+offset.Y),PopupPrimaryAxis.Horizontal);
            var bottom=new CustomPopupPlacement(new Point(x,target.Height+gap+offset.Y),PopupPrimaryAxis.Horizontal);
            return placementAbove?new[]{top,bottom}:new[]{bottom,top};
        };
        menu.ApplyTemplate();
        if(menu.Template.FindName("Panel",menu) is Border body)body.Margin=new Thickness(0,8,0,8);
        // Refit horizontal and vertical geometry when the owning window changes,
        // or the sidebar moves the anchor. Refresh the tail from actual screen coordinates.
        (Point Origin,double Width,double Height,double Left,double Right,double AnchorWidth,bool Above)? last=null;
        EventHandler reposition=(_,_)=>{
            if(!menu.IsOpen||!anchor.IsLoaded)return;
            FitMenu();
            Point now;try{now=anchor.PointToScreen(new Point());}catch(InvalidOperationException){return;}
            var current=(now,owner?.ActualWidth??0,owner?.ActualHeight??0,horizontal.Left,horizontal.Right,anchor.ActualWidth,placementAbove);
            if(last==current)return;last=current;
            menu.HorizontalOffset=menu.HorizontalOffset==0?.001:0; // invalidate native popup placement
            menu.Dispatcher.BeginInvoke(DispatcherPriority.Loaded,new Action(()=>UpdatePointer(menu)));
        };
        SizeChangedEventHandler resized=(sender,args)=>reposition(sender,args);
        anchor.LayoutUpdated+=reposition;
        if(owner!=null){owner.LocationChanged+=reposition;owner.SizeChanged+=resized;}
        menu.Closed+=(_,_)=>{
            anchor.LayoutUpdated-=reposition;
            if(owner!=null){owner.LocationChanged-=reposition;owner.SizeChanged-=resized;}
        };
        menu.IsOpen=true;
    }
}
