using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shell;
using Microsoft.Win32;

namespace Ash;

internal static class WallpaperFiles
{
    public static BitmapSource? Load(string directory,string name)
    {
        if(!BrowserAppearance.ValidWallpaper(name))return null;
        try{return Read(Path.Combine(directory,"Wallpapers",name));}catch{return null;}
    }
    static BitmapSource Read(string path)
    {
        if(new FileInfo(path).Length>40*1024*1024)throw new IOException("Choose an image smaller than 40 MB.");
        using var stream=File.OpenRead(path);
        var decoder=BitmapDecoder.Create(stream,BitmapCreateOptions.DelayCreation,BitmapCacheOption.None);
        var frame=decoder.Frames[0];
        if(frame.PixelWidth<1||frame.PixelHeight<1||(long)frame.PixelWidth*frame.PixelHeight>64_000_000)throw new IOException("Choose an image smaller than 64 megapixels.");
        double scale=Math.Min(1,Math.Min(2560d/frame.PixelWidth,1600d/frame.PixelHeight));
        BitmapSource image=scale<1?new TransformedBitmap(frame,new ScaleTransform(scale,scale)):frame;
        // Detach from the input stream, remove metadata and avoid retaining file locks.
        var converted=new FormatConvertedBitmap(image,PixelFormats.Bgra32,null,0);
        int stride=checked(converted.PixelWidth*4);var pixels=new byte[checked(stride*converted.PixelHeight)];
        converted.CopyPixels(pixels,stride,0);
        var result=BitmapSource.Create(converted.PixelWidth,converted.PixelHeight,96,96,PixelFormats.Bgra32,null,pixels,stride);
        result.Freeze();return result;
    }
    public static BitmapSource Preview(string path)=>Read(path);
    public static string Import(string directory,BitmapSource image)
    {
        var folder=Path.Combine(directory,"Wallpapers");Directory.CreateDirectory(folder);
        var name=Guid.NewGuid().ToString("N")+".png";var path=Path.Combine(folder,name);
        try{using var stream=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(image));encoder.Save(stream);stream.Flush(true);return name;}
        catch{try{if(File.Exists(path))File.Delete(path);}catch(IOException){}catch(UnauthorizedAccessException){}throw;}
    }
}

internal class AshDialog:Window
{
    protected static Brush B(string value)=>AshTheme.Paint(value);
    protected readonly StackPanel Body=new();
    protected AshDialog(Window owner,string heading,string subtitle,double width,double height)
    {
        Title=heading;Owner=owner;WindowStartupLocation=WindowStartupLocation.CenterOwner;Width=width;Height=height;
        ResizeMode=ResizeMode.NoResize;WindowStyle=WindowStyle.None;ShowInTaskbar=false;FontFamily=owner.FontFamily;FontSize=12;
        Background=B("#212328");Foreground=B("#efeff5");
        WindowChrome.SetWindowChrome(this,new WindowChrome{CaptionHeight=0,ResizeBorderThickness=new Thickness(0),GlassFrameThickness=new Thickness(0),CornerRadius=new CornerRadius(12),UseAeroCaptionButtons=false});
        var frame=new Border{BorderBrush=B("#42454e"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(12),Padding=new Thickness(24)};
        var root=new DockPanel();frame.Child=root;Content=frame;
        var head=new StackPanel{Margin=new Thickness(0,0,0,16)};
        head.Children.Add(new Image{Source=new BitmapImage(new Uri("pack://application:,,,/assets/Ash.png")),Width=39,Height=39,HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,0,0,9)});
        head.Children.Add(new TextBlock{Text=heading,FontSize=19,FontWeight=FontWeights.Medium,TextAlignment=TextAlignment.Center});
        head.Children.Add(new TextBlock{Text=subtitle,FontSize=11,Foreground=B("#bbbeca"),TextAlignment=TextAlignment.Center,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,6,0,0)});
        DockPanel.SetDock(head,Dock.Top);root.Children.Add(head);root.Children.Add(Body);
        PreviewKeyDown+=(_,e)=>{if(e.Key==System.Windows.Input.Key.Escape){DialogResult=false;e.Handled=true;}};
    }
    protected Button Button(string text,Action action,double width=106)
    {
        var b=new Button{Content=text,Width=width,Height=34,Background=B("#30323a"),Foreground=B("#efeff5"),Template=AshVisuals.ButtonTemplate(8),Cursor=System.Windows.Input.Cursors.Hand,Margin=new Thickness(4,0,4,0)};
        b.Click+=(_,_)=>action();return b;
    }
    protected static TextBlock Caption(string text)=>new(){Text=text,Foreground=B("#9396a5"),FontSize=10,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,9,0,6)};
}
internal sealed class AboutWindow:AshDialog
{
    public AboutWindow(Window owner):base(owner,"About Ash Browser","Version "+typeof(MainWindow).Assembly.GetName().Version!.ToString(3)+"  •  Developer preview",470,365)
    {
        Body.Children.Add(new Border{Background=B("#292c33"),CornerRadius=new CornerRadius(8),Padding=new Thickness(14),Child=new TextBlock{Text="A little more room for what matters.\nChromium-based browsing powered by Microsoft Edge WebView2.\n\nSpaces organize tabs and share browsing data. Extension installation and site permissions are disabled in this preview.",TextWrapping=TextWrapping.Wrap,LineHeight=18,Foreground=B("#bbbeca")}});
        var close=Button("Close",()=>Close());close.IsCancel=true;close.HorizontalAlignment=HorizontalAlignment.Center;close.Margin=new Thickness(0,16,0,0);Body.Children.Add(close);
    }
}
internal sealed class BrowserAppearanceWindow:AshDialog
{
    public BrowserAppearance Result {get;}
    readonly string directory;
    readonly Dictionary<string,Button> themes=new();
    readonly Dictionary<string,Button> swatches=new();
    readonly TextBox tint=new();
    readonly Border preview=new(){Height=80,CornerRadius=new CornerRadius(8),ClipToBounds=true,Margin=new Thickness(0,0,0,8)};
    readonly TextBlock wallpaperLabel=new(){FontSize=11,TextTrimming=TextTrimming.CharacterEllipsis,VerticalAlignment=VerticalAlignment.Center};
    readonly TextBlock info=new(){FontSize=10,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,8)};
    BitmapSource? image;bool imported;
    public BrowserAppearanceWindow(Window owner,string directory,BrowserAppearance existing):base(owner,"Change appearance","Make Ash yours. Changes are saved locally.",470,570)
    {
        this.directory=directory;Result=existing.Copy();image=WallpaperFiles.Load(directory,Result.Wallpaper);
        Body.Children.Add(Caption("BACKGROUND THEME"));
        var themeRow=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center};Body.Children.Add(themeRow);
        foreach(var theme in new[]{"Light","Dark","Glass"})
        {
            var b=Button(theme,()=>{Result.Theme=theme;Refresh();},124);themes[theme]=b;themeRow.Children.Add(b);
        }
        Body.Children.Add(Caption("TINT COLOR"));
        var tintRow=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Center};Body.Children.Add(tintRow);
        foreach(var (name,color) in AppearanceCatalog.Colors)
        {
            var tile=new Border{Background=(Brush)new BrushConverter().ConvertFromString(color)!,Width=20,Height=20,CornerRadius=new CornerRadius(5)};
            var b=Button("",()=>tint.Text=color,40);b.Content=tile;b.ToolTip=name;System.Windows.Automation.AutomationProperties.SetName(b,name);swatches[color]=b;tintRow.Children.Add(b);
        }
        tint.Text=Result.Tint;tint.MaxLength=7;tint.Height=30;tint.Width=120;tint.HorizontalAlignment=HorizontalAlignment.Center;tint.Margin=new Thickness(0,8,0,2);tint.Background=B("#17191f");tint.Foreground=Foreground;tint.BorderBrush=B("#42454e");tint.Padding=new Thickness(8,3,8,3);System.Windows.Automation.AutomationProperties.SetName(tint,"Custom hex tint color");Body.Children.Add(tint);
        Body.Children.Add(Caption("NEW TAB WALLPAPER"));
        Body.Children.Add(preview);
        var fileRow=new DockPanel();var pick=Button("Choose image",Choose,112);DockPanel.SetDock(pick,Dock.Right);fileRow.Children.Add(pick);var reset=Button("Reset",()=>{image=null;Result.Wallpaper="";imported=false;Refresh();},68);DockPanel.SetDock(reset,Dock.Right);fileRow.Children.Add(reset);fileRow.Children.Add(wallpaperLabel);Body.Children.Add(fileRow);
        info.Foreground=B("#9396a5");Body.Children.Add(info);
        var footer=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center};var cancel=Button("Cancel",()=>DialogResult=false);cancel.IsCancel=true;footer.Children.Add(cancel);
        var apply=Button("Apply",()=>{if(!BrowserAppearance.ValidTint(tint.Text))return;try{if(imported&&image!=null)Result.Wallpaper=WallpaperFiles.Import(directory,image);Result.Normalize();DialogResult=true;}catch(Exception ex){info.Text="Could not save wallpaper: "+ex.Message;}},130);apply.IsDefault=true;footer.Children.Add(apply);Body.Children.Add(footer);
        tint.TextChanged+=(_,_)=>{apply.IsEnabled=BrowserAppearance.ValidTint(tint.Text);if(apply.IsEnabled){Result.Tint=tint.Text.ToLowerInvariant();Refresh();}else info.Text="Enter a color such as #B0A0FF.";};
        Refresh();
    }
    void Choose()
    {
        var chooser=new OpenFileDialog{Title="Choose new tab wallpaper",Filter="Images (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp",CheckFileExists=true,Multiselect=false};
        if(chooser.ShowDialog(this)!=true)return;
        try{image=WallpaperFiles.Preview(chooser.FileName);imported=true;Refresh();}catch(Exception ex){info.Text="Could not use image: "+ex.Message;}
    }
    Brush P(string s)=>(Brush)new BrushConverter().ConvertFromString(BrowserPalette.Color(s,Result))!;
    void Refresh()
    {
        foreach(var (theme,b) in themes)b.Background=theme==Result.Theme?P("#393646"):B("#30323a");
        foreach(var (hex,b) in swatches)b.Background=hex==Result.Tint?P("#393646"):B("#30323a");
        preview.Background=image!=null?new ImageBrush(image){Stretch=Stretch.UniformToFill}:P("#232730");
        var mockBar=new Border{Width=180,Height=22,CornerRadius=new CornerRadius(6),Background=P("#27292e"),BorderBrush=P("#b0a0ff"),BorderThickness=new Thickness(1),VerticalAlignment=VerticalAlignment.Bottom,HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,0,0,8),Child=new TextBlock{Text="Search or enter address",FontSize=9,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,Foreground=P("#efeff5")}};preview.Child=mockBar;
        wallpaperLabel.Text=image==null?"Default background":imported?"New image selected":"Custom wallpaper";
        info.Text=BrowserAppearance.ValidTint(tint.Text)?"Wallpaper stays on this device. Glass uses translucent chrome over page content.":"Enter a color such as #B0A0FF.";
    }
}
