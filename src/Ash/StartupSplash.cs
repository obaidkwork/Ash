using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shell;
using System.Windows.Threading;

namespace Ash;

// Deliberately local and short-lived. There are no network calls, delayed
// startup tasks, or always-on-top windows; only the branded opening/closing
// transitions of a genuinely fresh profile.
internal sealed class StartupSplash : Window
{
    readonly StackPanel brand=new(){Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
    public StartupSplash()
    {
        var light=AshTheme.IsLight;
        Title="Ash";Icon=AshBrand.Icon;Width=390;Height=218;
        WindowStartupLocation=WindowStartupLocation.CenterScreen;
        WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;ShowInTaskbar=false;
        Background=new SolidColorBrush(light?Color.FromRgb(245,245,245):Color.FromRgb(32,32,32));
        Foreground=new SolidColorBrush(light?Color.FromRgb(32,32,32):Color.FromRgb(245,245,245));
        FontFamily=new FontFamily(new Uri("pack://application:,,,/"),"./assets/fonts/#Inter, Segoe UI");
        UseLayoutRounding=true;SnapsToDevicePixels=true;
        WindowChrome.SetWindowChrome(this,WindowPlacement.CreateChrome(0));
        SourceInitialized+=(_,_)=>WindowPlacement.ApplyAppearance(new WindowInteropHelper(this).Handle,light);
        var root=new Grid{Background=Background};
        var frame=new Border{BorderThickness=new Thickness(WindowPlacement.UsesNativeCorners?0:1),BorderBrush=AshTheme.Paint("#42454e"),CornerRadius=new CornerRadius(WindowPlacement.UsesNativeCorners?0:12),Child=root};
        brand.Children.Add(new Image{Source=AshBrand.Icon,Width=58,Height=58,Margin=new Thickness(0,0,14,0)});
        var word=new TextBlock{FontSize=54,FontWeight=FontWeights.SemiBold,Foreground=Foreground,VerticalAlignment=VerticalAlignment.Center};
        word.Inlines.Add(new Run("ash"));
        word.Inlines.Add(new Run("."){Foreground=AshTheme.Paint("#b0a0ff")});
        brand.Children.Add(word);root.Children.Add(brand);Content=frame;
        bool motion=AshVisuals.Motion;brand.Opacity=motion?0:1;
        ContentRendered+=(_,_)=>StartTransition(motion);
    }

    bool started;
    void StartTransition(bool motion)
    {
        if(started)return;started=true;
        if(motion)brand.BeginAnimation(OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(420))
        {
            EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}
        });
        var timer=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(motion?850:300)};
        EventHandler handler=null!;
        handler=(_,_)=>{timer.Stop();timer.Tick-=handler;if(IsVisible)Close();};
        timer.Tick+=handler;Closed+=(_,_)=>{timer.Stop();timer.Tick-=handler;};timer.Start();
    }
    public static void Play()=>new StartupSplash().ShowDialog();
}
