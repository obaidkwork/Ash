using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Data;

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
    public static ControlTemplate ButtonTemplate(double radius)
    {
        var t=new ControlTemplate(typeof(Button));
        var outer=new FrameworkElementFactory(typeof(Border));outer.SetValue(Border.CornerRadiusProperty,new CornerRadius(radius));outer.SetBinding(Border.BackgroundProperty,Parent("Background"));
        var g=new FrameworkElementFactory(typeof(Grid));outer.AppendChild(g);
        var overlay=new FrameworkElementFactory(typeof(Border));overlay.Name="Highlight";overlay.SetValue(Border.CornerRadiusProperty,new CornerRadius(radius));overlay.SetValue(Border.BackgroundProperty,Paint("#51545f"));overlay.SetValue(UIElement.OpacityProperty,0d);g.AppendChild(overlay);
        var cp=new FrameworkElementFactory(typeof(ContentPresenter));cp.SetBinding(ContentPresenter.HorizontalAlignmentProperty,Parent("HorizontalContentAlignment"));cp.SetBinding(ContentPresenter.MarginProperty,Parent("Padding"));cp.SetValue(ContentPresenter.VerticalAlignmentProperty,VerticalAlignment.Center);g.AppendChild(cp);
        var focus=new FrameworkElementFactory(typeof(Border));focus.Name="FocusRing";focus.SetValue(Border.CornerRadiusProperty,new CornerRadius(radius));focus.SetValue(Border.BorderThicknessProperty,new Thickness(1));focus.SetValue(Border.BorderBrushProperty,Paint("#b0a0ff"));focus.SetValue(UIElement.IsHitTestVisibleProperty,false);focus.SetValue(UIElement.OpacityProperty,0d);g.AppendChild(focus);t.VisualTree=outer;
        var hover=new Trigger{Property=UIElement.IsMouseOverProperty,Value=true};hover.EnterActions.Add(Alpha("Highlight",.65,140));hover.ExitActions.Add(Alpha("Highlight",0,140));t.Triggers.Add(hover);
        var press=new Trigger{Property=ButtonBase.IsPressedProperty,Value=true};press.Setters.Add(new Setter(UIElement.OpacityProperty,.75));t.Triggers.Add(press);
        var keyboard=new Trigger{Property=UIElement.IsKeyboardFocusedProperty,Value=true};keyboard.Setters.Add(new Setter(UIElement.OpacityProperty,1d,"FocusRing"));t.Triggers.Add(keyboard);
        var disabled=new Trigger{Property=UIElement.IsEnabledProperty,Value=false};disabled.Setters.Add(new Setter(UIElement.OpacityProperty,.35));t.Triggers.Add(disabled);return t;
    }
    // All Ash menus share the same matte surface, padding, row radius and keyboard highlight.
    public static ContextMenu Menu()
    {
        var menu=new ContextMenu{Background=Paint("#27292e"),Foreground=Paint("#efeff5"),BorderBrush=Paint("#454852"),BorderThickness=new Thickness(1),Padding=new Thickness(6),MinWidth=224,MaxWidth=340,MaxHeight=440,FontSize=12,FontFamily=new FontFamily(new Uri("pack://application:,,,/"),"./assets/fonts/#Inter, Segoe UI")};
        var template=new ControlTemplate(typeof(ContextMenu));
        var border=new FrameworkElementFactory(typeof(Border));border.Name="Panel";border.SetValue(Border.CornerRadiusProperty,new CornerRadius(12));border.SetBinding(Border.BackgroundProperty,Parent("Background"));border.SetBinding(Border.BorderBrushProperty,Parent("BorderBrush"));border.SetBinding(Border.BorderThicknessProperty,Parent("BorderThickness"));border.SetBinding(Border.PaddingProperty,Parent("Padding"));
        var scroll=new FrameworkElementFactory(typeof(ScrollViewer));scroll.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty,ScrollBarVisibility.Auto);scroll.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty,ScrollBarVisibility.Disabled);scroll.AppendChild(new FrameworkElementFactory(typeof(ItemsPresenter)));border.AppendChild(scroll);template.VisualTree=border;menu.Template=template;
        var itemStyle=new Style(typeof(MenuItem));itemStyle.Setters.Add(new Setter(Control.ForegroundProperty,Paint("#efeff5")));itemStyle.Setters.Add(new Setter(Control.PaddingProperty,new Thickness(10,7,10,7)));itemStyle.Setters.Add(new Setter(FrameworkElement.MinHeightProperty,34d));
        var itemTemplate=new ControlTemplate(typeof(MenuItem));
        var root=new FrameworkElementFactory(typeof(Border));root.SetValue(Border.CornerRadiusProperty,new CornerRadius(7));root.SetValue(Border.BackgroundProperty,Brushes.Transparent);root.SetBinding(Border.PaddingProperty,Parent("Padding"));
        var grid=new FrameworkElementFactory(typeof(Grid));root.AppendChild(grid);
        var highlight=new FrameworkElementFactory(typeof(Border));highlight.Name="RowHover";highlight.SetValue(Border.BackgroundProperty,Paint("#3b3e46"));highlight.SetValue(Border.CornerRadiusProperty,new CornerRadius(7));highlight.SetValue(FrameworkElement.MarginProperty,new Thickness(-10,-7,-10,-7));highlight.SetValue(UIElement.OpacityProperty,0d);grid.AppendChild(highlight);
        var header=new FrameworkElementFactory(typeof(ContentPresenter));header.SetValue(ContentPresenter.ContentSourceProperty,"Header");header.SetValue(ContentPresenter.RecognizesAccessKeyProperty,true);header.SetValue(ContentPresenter.VerticalAlignmentProperty,VerticalAlignment.Center);grid.AppendChild(header);itemTemplate.VisualTree=root;
        var hi=new Trigger{Property=MenuItem.IsHighlightedProperty,Value=true};hi.EnterActions.Add(Alpha("RowHover",1,115));hi.ExitActions.Add(Alpha("RowHover",0,115));itemTemplate.Triggers.Add(hi);
        var off=new Trigger{Property=UIElement.IsEnabledProperty,Value=false};off.Setters.Add(new Setter(UIElement.OpacityProperty,.65));itemTemplate.Triggers.Add(off);
        itemStyle.Setters.Add(new Setter(Control.TemplateProperty,itemTemplate));menu.Resources.Add(typeof(MenuItem),itemStyle);
        var sep=new Style(typeof(Separator));var sepTemplate=new ControlTemplate(typeof(Separator));var line=new FrameworkElementFactory(typeof(Border));line.SetValue(Border.BackgroundProperty,Paint("#41444d"));line.SetValue(FrameworkElement.HeightProperty,1d);line.SetValue(FrameworkElement.MarginProperty,new Thickness(8,5,8,5));sepTemplate.VisualTree=line;sep.Setters.Add(new Setter(Control.TemplateProperty,sepTemplate));menu.Resources.Add(typeof(Separator),sep);
        menu.Opened+=(_,_)=>{if(menu.Template.FindName("Panel",menu) is UIElement p)Appear(p);else if(VisualTreeHelper.GetChildrenCount(menu)>0 && VisualTreeHelper.GetChild(menu,0) is UIElement child)Appear(child);};
        return menu;
    }
    public static void Open(ContextMenu menu, FrameworkElement anchor, bool above=true)
    {
        menu.PlacementTarget=anchor;
        menu.Placement=PlacementMode.Custom;
        menu.CustomPopupPlacementCallback=(popup,target,offset)=>{
            double x=(target.Width-popup.Width)/2;
            var top=new CustomPopupPlacement(new Point(x,-popup.Height-8),PopupPrimaryAxis.Horizontal);
            var bottom=new CustomPopupPlacement(new Point(x,target.Height+8),PopupPrimaryAxis.Horizontal);
            return above?new[]{top,bottom}:new[]{bottom,top};
        };
        menu.IsOpen=true;
    }
}
