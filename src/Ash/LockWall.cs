using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace Ash;

// This wall is drawn from privacy-safe decorative shapes, never a captured page or tab title.
// The real browser visual tree is hidden and disabled while locked.
internal sealed class LockWall:Grid
{
    readonly Border tint=new(){IsHitTestVisible=false};
    readonly Grid backdrop=new(){IsHitTestVisible=false};
    readonly TextBlock name=new(){FontSize=29,FontWeight=FontWeights.Medium,TextAlignment=TextAlignment.Center,TextWrapping=TextWrapping.Wrap,MaxWidth=440};
    readonly TextBlock status=new(){FontSize=12,TextAlignment=TextAlignment.Center,TextWrapping=TextWrapping.Wrap,MinHeight=29,Margin=new Thickness(0,9,0,5)};
    readonly PinEntry pin=new("Unlock PIN");
    readonly Image logo=new(){Width=60,Height=60,Margin=new Thickness(0,0,0,21)};
    readonly Button confirm;
    public Button SwitchButton{get;}
    public string EnteredPin=>pin.Value;
    public LockWall(Action unlock,Action minimize,Action maximize,Action close,Action<Button> switchSpace)
    {
        Visibility=Visibility.Collapsed;ClipToBounds=true;Focusable=false;
        backdrop.Effect=new BlurEffect{Radius=56,KernelType=KernelType.Gaussian,RenderingBias=RenderingBias.Performance};
        Children.Add(backdrop);Children.Add(tint);
        var controls=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Top,Margin=new Thickness(0,0,4,0)};
        controls.Children.Add(Button("−",minimize,34,34));controls.Children.Add(Button("□",maximize,34,34));controls.Children.Add(Button("×",close,34,34));
        foreach(Button b in controls.Children)b.Background=Brushes.Transparent;Children.Add(controls);
        var form=new StackPanel{HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,Width=360};
        form.Children.Add(logo);name.Foreground=AshTheme.Paint("#efeff5");form.Children.Add(name);
        var detail=new TextBlock{Text="This Space is locked. Enter your four-digit PIN.",TextAlignment=TextAlignment.Center,Foreground=AshTheme.Paint("#bbbeca"),FontSize=12,Margin=new Thickness(0,8,0,25)};
        form.Children.Add(detail);form.Children.Add(pin);status.Foreground=AshTheme.Paint("#bbbeca");form.Children.Add(status);
        confirm=Button("Unlock Space",unlock,216,37);confirm.Background=AshTheme.Paint("#393646");form.Children.Add(confirm);
        SwitchButton=Button("Choose another Space",()=>{},216,34);SwitchButton.Background=Brushes.Transparent;SwitchButton.Margin=new Thickness(0,9,0,0);SwitchButton.Click+=(_,_)=>switchSpace(SwitchButton);form.Children.Add(SwitchButton);
        Children.Add(form);pin.SubmitRequested+=(_,_)=>unlock();
    }
    static Button Button(string title,Action action,double width,double height)
    {
        var b=new Button{Content=title,Width=width,Height=height,HorizontalAlignment=HorizontalAlignment.Center,Background=AshTheme.Paint("#30323a"),Foreground=AshTheme.Paint("#efeff5"),Template=AshVisuals.ButtonTemplate(9)};
        b.Click+=(_,_)=>action();return b;
    }
    public void ShowSpace(string title,BrowserAppearance appearance)
    {
        bool entering=Visibility!=Visibility.Visible;
        name.Text=title;logo.Source=AshBrand.Icon;
        if(entering){pin.Clear();status.Text="";}
        // Opaque base with deliberately soft, non-sensitive abstract chrome silhouettes.
        // Contrasting shapes are part of the wall, not a copy of private web pixels.
        bool light=appearance.Theme=="Light";
        var baseColor=(Color)ColorConverter.ConvertFromString(light?"#f5f5f5":"#202020");
        Background=new SolidColorBrush(baseColor);backdrop.Children.Clear();backdrop.Background=new SolidColorBrush(baseColor);
        Color Ink(string hex,double amount)=>(Color)ColorConverter.ConvertFromString(BrowserPalette.Mix(hex,appearance.Tint,amount));
        var left=new Border{Width=244,HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(22,35,0,28),CornerRadius=new CornerRadius(28),Background=new SolidColorBrush(Ink(light?"#dddddf":"#343434",.14))};backdrop.Children.Add(left);
        var panel=new Border{HorizontalAlignment=HorizontalAlignment.Stretch,Margin=new Thickness(270,70,38,60),CornerRadius=new CornerRadius(46),Background=new LinearGradientBrush(Ink(light?"#eeeeee":"#282828",.08),Ink(light?"#c6c7d1":"#383b43",.22),35)};backdrop.Children.Add(panel);
        var bar=new Border{Width=530,Height=68,CornerRadius=new CornerRadius(26),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Bottom,Margin=new Thickness(0,0,0,40),Background=new SolidColorBrush(Ink(light?"#cbced6":"#40434a",.16))};backdrop.Children.Add(bar);
        tint.Background=new SolidColorBrush(Color.FromArgb(194,baseColor.R,baseColor.G,baseColor.B));
        Visibility=Visibility.Visible;
        if(entering)Dispatcher.BeginInvoke(new Action(pin.FocusFirst),System.Windows.Threading.DispatcherPriority.Input);
    }
    public void HideWall(){Visibility=Visibility.Collapsed;pin.Clear();status.Text="";}
    public void FocusPin(){pin.FocusFirst();}
    public void Error(string message){status.Text=message;pin.Clear();pin.FocusFirst();}
}
