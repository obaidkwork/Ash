using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Ash;

// WPF-native, graphical color picker. No editable hex field and no external dialog.
internal sealed class TintPickerWindow:AshDialog
{
    double hue,saturation,value;
    readonly Grid saturationSurface=new(){Height=158,Background=Brushes.Transparent,ClipToBounds=true,Focusable=true,FocusVisualStyle=AshVisuals.KeyboardCue,Cursor=Cursors.Cross};
    readonly Grid hueSurface=new(){Height=24,Background=Brushes.Transparent,ClipToBounds=true,Focusable=true,FocusVisualStyle=AshVisuals.KeyboardCue,Cursor=Cursors.Hand};
    readonly Border baseHue=new();
    readonly Canvas svOverlay=new(){IsHitTestVisible=false};
    readonly Canvas hueOverlay=new(){IsHitTestVisible=false};
    readonly Ellipse svMark=new(){Width=13,Height=13,Stroke=Brushes.White,StrokeThickness=2,Fill=Brushes.Transparent};
    readonly Border hueMark=new(){Width=8,Height=24,BorderThickness=new Thickness(2),BorderBrush=Brushes.White,CornerRadius=new CornerRadius(3)};
    readonly Border resultChip=new(){Width=44,Height=36,CornerRadius=new CornerRadius(7),Margin=new Thickness(0,0,11,0)};
    readonly TextBlock resultText=new(){FontSize=14,FontWeight=FontWeights.SemiBold,VerticalAlignment=VerticalAlignment.Center};
    public string Result {get;private set;}
    public TintPickerWindow(Window owner,string initial):base(owner,"Choose tint","Choose a hue, then adjust color intensity.",420,408)
    {
        Result=BrowserAppearance.ValidTint(initial)?initial:"#b0a0ff";
        (hue,saturation,value)=ToHsv((Color)ColorConverter.ConvertFromString(Result));
        Body.Children.Add(saturationSurface);
        saturationSurface.Children.Add(baseHue);
        saturationSurface.Children.Add(new Border{Background=new LinearGradientBrush(Colors.White,Color.FromArgb(0,255,255,255),new Point(0,0),new Point(1,0)),IsHitTestVisible=false});
        saturationSurface.Children.Add(new Border{Background=new LinearGradientBrush(Color.FromArgb(0,0,0,0),Colors.Black,new Point(0,0),new Point(0,1)),IsHitTestVisible=false});
        svMark.Effect=new System.Windows.Media.Effects.DropShadowEffect{Color=Colors.Black,BlurRadius=3,ShadowDepth=0,Opacity=.95};
        svOverlay.Children.Add(svMark);saturationSurface.Children.Add(svOverlay);
        Body.Children.Add(Caption("HUE"));
        var rainbow=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(1,0)};
        for(int i=0;i<=6;i++)rainbow.GradientStops.Add(new GradientStop(FromHsv(i/6d,1,1),i/6d));
        hueSurface.Children.Add(new Border{CornerRadius=new CornerRadius(4),Background=rainbow,IsHitTestVisible=false});
        hueMark.Effect=new System.Windows.Media.Effects.DropShadowEffect{Color=Colors.Black,BlurRadius=3,ShadowDepth=0,Opacity=.9};
        hueOverlay.Children.Add(hueMark);hueSurface.Children.Add(hueOverlay);Body.Children.Add(hueSurface);
        var preview=new DockPanel{Margin=new Thickness(0,12,0,0)};
        DockPanel.SetDock(resultChip,Dock.Left);preview.Children.Add(resultChip);preview.Children.Add(resultText);Body.Children.Add(preview);
        System.Windows.Automation.AutomationProperties.SetName(saturationSurface,"Color saturation and brightness; use arrow keys");
        System.Windows.Automation.AutomationProperties.SetName(hueSurface,"Hue; use left and right arrow keys");
        Hook(saturationSurface,p=>{saturation=Math.Clamp(p.X/Math.Max(1,saturationSurface.ActualWidth),0,1);value=1-Math.Clamp(p.Y/Math.Max(1,saturationSurface.ActualHeight),0,1);Refresh();});
        Hook(hueSurface,p=>{hue=Math.Clamp(p.X/Math.Max(1,hueSurface.ActualWidth),0,1);Refresh();});
        saturationSurface.KeyDown+=(_,e)=>
        {
            const double step=.025;
            switch(e.Key){case Key.Left:saturation-=step;break;case Key.Right:saturation+=step;break;case Key.Down:value-=step;break;case Key.Up:value+=step;break;default:return;}
            saturation=Math.Clamp(saturation,0,1);value=Math.Clamp(value,0,1);Refresh();e.Handled=true;
        };
        hueSurface.KeyDown+=(_,e)=>
        {
            if(e.Key!=Key.Left&&e.Key!=Key.Right)return;
            hue=Math.Clamp(hue+(e.Key==Key.Left?-.01:.01),0,1);Refresh();e.Handled=true;
        };
        saturationSurface.SizeChanged+=(_,_)=>Refresh();hueSurface.SizeChanged+=(_,_)=>Refresh();
        var cancel=Button("Cancel",()=>DialogResult=false);cancel.IsCancel=true;var done=Button("Use color",()=>DialogResult=true);done.IsDefault=true;done.Background=B("#393646");SetFooter(cancel,done);
        Refresh();
    }
    static void Hook(Grid target,Action<Point> select)
    {
        target.MouseLeftButtonDown+=(_,e)=>{target.Focus();target.CaptureMouse();select(e.GetPosition(target));e.Handled=true;};
        target.MouseMove+=(_,e)=>{if(target.IsMouseCaptured&&e.LeftButton==MouseButtonState.Pressed)select(e.GetPosition(target));};
        target.MouseLeftButtonUp+=(_,e)=>{if(target.IsMouseCaptured){select(e.GetPosition(target));target.ReleaseMouseCapture();e.Handled=true;}};
    }
    void Refresh()
    {
        var color=FromHsv(hue,saturation,value);
        Result=$"#{color.R:x2}{color.G:x2}{color.B:x2}";
        resultChip.Background=new SolidColorBrush(color);resultText.Text=Result.ToUpperInvariant()+"  ·  Selected color";
        baseHue.Background=new SolidColorBrush(FromHsv(hue,1,1));
        Canvas.SetLeft(svMark,Math.Clamp(saturation*saturationSurface.ActualWidth-svMark.Width/2,0,Math.Max(0,saturationSurface.ActualWidth-svMark.Width)));
        Canvas.SetTop(svMark,Math.Clamp((1-value)*saturationSurface.ActualHeight-svMark.Height/2,0,Math.Max(0,saturationSurface.ActualHeight-svMark.Height)));
        Canvas.SetLeft(hueMark,Math.Clamp(hue*hueSurface.ActualWidth-hueMark.Width/2,0,Math.Max(0,hueSurface.ActualWidth-hueMark.Width)));
    }
    static (double Hue,double Saturation,double Value) ToHsv(Color c)
    {
        double r=c.R/255d,g=c.G/255d,b=c.B/255d,max=Math.Max(r,Math.Max(g,b)),min=Math.Min(r,Math.Min(g,b)),delta=max-min;
        double h=delta==0?0:max==r?((g-b)/delta)%6:max==g?(b-r)/delta+2:(r-g)/delta+4;
        h=(h+6)%6/6;
        return(h,max==0?0:delta/max,max);
    }
    static Color FromHsv(double h,double s,double v)
    {
        h=((h%1)+1)%1;double c=v*s,x=c*(1-Math.Abs((h*6)%2-1)),m=v-c;
        (double r,double g,double b)=(h*6) switch{<1=>(c,x,0d),<2=>(x,c,0d),<3=>(0d,c,x),<4=>(0d,x,c),<5=>(x,0d,c),_=>(c,0d,x)};
        byte Byte(double f)=>(byte)Math.Round(Math.Clamp(f+m,0,1)*255);
        return Color.FromRgb(Byte(r),Byte(g),Byte(b));
    }
}
