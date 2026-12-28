using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace Ash;

// Capture an extremely low-resolution color mosaic of the current browser only.
// Text/images cannot be recovered from the mosaic, and real views stay hidden and retain their session while this Space owns the window.
// Startup or a switch into another locked Space never captures that Space's hidden pages.
internal sealed class LockWall:Grid
{
    readonly Border tint=new(){IsHitTestVisible=false};
    readonly Grid backdrop=new(){IsHitTestVisible=false};
    readonly TextBlock name=new(){FontSize=29,FontWeight=FontWeights.Medium,TextAlignment=TextAlignment.Center,TextWrapping=TextWrapping.Wrap,MaxWidth=440};
    readonly TextBlock status=new(){FontSize=12,TextAlignment=TextAlignment.Center,TextWrapping=TextWrapping.Wrap,MinHeight=29,Margin=new Thickness(0,9,0,5)};
    readonly PinEntry pin=new("Unlock PIN");
    readonly System.Windows.Shapes.Path lockGlyph=new(){Width=52,Height=56,Stretch=Stretch.Uniform,Stroke=AshTheme.Paint("#efeff5"),StrokeThickness=2.6,StrokeLineJoin=PenLineJoin.Round,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,Data=Geometry.Parse("M5.5 10H18.5V22H5.5Z M8 10V7A4 4 0 0 1 16 7V10 M12 14V18"),Margin=new Thickness(0,0,0,21),HorizontalAlignment=HorizontalAlignment.Center};
    readonly StackPanel form=new(){HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,Width=360};
    BitmapSource? mosaic;
    public Button SwitchButton{get;}
    public string EnteredPin=>pin.Value;
    public LockWall(Action unlock,Action minimize,Action maximize,Action close,Action<Button> switchSpace)
    {
        Visibility=Visibility.Collapsed;ClipToBounds=true;Focusable=false;
        backdrop.Effect=new BlurEffect{Radius=56,KernelType=KernelType.Gaussian,RenderingBias=RenderingBias.Performance};
        Children.Add(backdrop);Children.Add(tint);
        Children.Add(new Image{Source=AshBrand.Icon,Width=22,Height=22,Margin=new Thickness(12,7,0,0),HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Top,IsHitTestVisible=false});
        var controls=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Top,Margin=new Thickness(0,0,4,0)};
        controls.Children.Add(Button("−",minimize,34,34));controls.Children.Add(Button("□",maximize,34,34));controls.Children.Add(Button("×",close,34,34));
        foreach(Button b in controls.Children)b.Background=Brushes.Transparent;Children.Add(controls);
        form.Children.Add(lockGlyph);name.Foreground=AshTheme.Paint("#efeff5");form.Children.Add(name);
        var detail=new TextBlock{Text="This Space is locked. Enter your four-digit PIN to unlock.",TextAlignment=TextAlignment.Center,Foreground=AshTheme.Paint("#bbbeca"),FontSize=12,Margin=new Thickness(0,8,0,25)};
        form.Children.Add(detail);form.Children.Add(pin);status.Foreground=AshTheme.Paint("#bbbeca");form.Children.Add(status);
        SwitchButton=Button("Choose another Space",()=>{},216,34);SwitchButton.Background=Brushes.Transparent;SwitchButton.Margin=new Thickness(0,9,0,0);SwitchButton.Click+=(_,_)=>switchSpace(SwitchButton);form.Children.Add(SwitchButton);
        Children.Add(form);pin.Completed+=(_,_)=>unlock();
    }
    static Button Button(string title,Action action,double width,double height)
    {
        var b=new Button{Content=title,Width=width,Height=height,HorizontalAlignment=HorizontalAlignment.Center,Background=AshTheme.Paint("#30323a"),Foreground=AshTheme.Paint("#efeff5"),Template=AshVisuals.ButtonTemplate(8)};
        b.Click+=(_,_)=>action();return b;
    }
    public void ShowSpace(string title,BrowserAppearance appearance)
    {
        bool entering=Visibility!=Visibility.Visible;
        name.Text=title;
        if(entering){pin.Clear();status.Text="";}
        // Opaque base; an abstract fallback is used for cold/other locked Spaces.
        bool light=appearance.Theme=="Light";
        var baseColor=(Color)ColorConverter.ConvertFromString(light?"#f5f5f5":"#202020");
        Background=new SolidColorBrush(baseColor);backdrop.Children.Clear();backdrop.Background=new SolidColorBrush(baseColor);
        Color Ink(string hex,double amount)=>(Color)ColorConverter.ConvertFromString(BrowserPalette.Mix(hex,appearance.Tint,amount));
        var left=new Border{Width=244,HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(22,35,0,28),CornerRadius=new CornerRadius(28),Background=new SolidColorBrush(Ink(light?"#dddddf":"#343434",.14))};backdrop.Children.Add(left);
        var panel=new Border{HorizontalAlignment=HorizontalAlignment.Stretch,Margin=new Thickness(270,70,38,60),CornerRadius=new CornerRadius(46),Background=new LinearGradientBrush(Ink(light?"#eeeeee":"#282828",.08),Ink(light?"#c6c7d1":"#383b43",.22),35)};backdrop.Children.Add(panel);
        var bar=new Border{Width=530,Height=68,CornerRadius=new CornerRadius(26),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Bottom,Margin=new Thickness(0,0,0,40),Background=new SolidColorBrush(Ink(light?"#cbced6":"#40434a",.16))};backdrop.Children.Add(bar);
        if(mosaic!=null)
        {
            backdrop.Children.Clear();
            var image=new Image{Source=mosaic,Stretch=Stretch.Fill,Margin=new Thickness(-24),IsHitTestVisible=false};
            RenderOptions.SetBitmapScalingMode(image,BitmapScalingMode.HighQuality);backdrop.Children.Add(image);
        }
        tint.Background=new SolidColorBrush(Color.FromArgb(mosaic!=null?(byte)145:(byte)194,baseColor.R,baseColor.G,baseColor.B));
        Visibility=Visibility.Visible;
        if(entering){AshVisuals.Appear(form,8);Dispatcher.BeginInvoke(new Action(pin.FocusFirst),System.Windows.Threading.DispatcherPriority.Input);}
    }
    public void CaptureBackground(FrameworkElement source)
    {
        mosaic=null;
        try
        {
            double width=source.ActualWidth,height=source.ActualHeight;
            if(width<=0||height<=0)return;
            // No full-size screenshot is created. Render directly into a twelve-pixel-wide
            // texture; Gaussian blur applied on display removes even the small color edges.
            int w=12,h=Math.Clamp((int)Math.Round(w*height/width),4,12);
            var drawing=new DrawingVisual();
            using(var dc=drawing.RenderOpen())
            {
                var sample=new VisualBrush(source){Stretch=Stretch.Fill,ViewboxUnits=BrushMappingMode.RelativeToBoundingBox,Viewbox=new Rect(0,0,1,1)};
                dc.DrawRectangle(sample,null,new Rect(0,0,w,h));
            }
            var low=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);low.Render(drawing);low.Freeze();mosaic=low;
        }
        catch(Exception ex){System.Diagnostics.Debug.WriteLine(ex);}
    }
    public void HideWall(){Visibility=Visibility.Collapsed;pin.Clear();status.Text="";mosaic=null;backdrop.Children.Clear();}
    public void FocusPin(){pin.FocusFirst();}
    public void Error(string message){status.Text=message;pin.Clear();pin.FocusFirst();}
}
