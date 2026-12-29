using System.IO;
using System.Runtime.InteropServices;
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
    readonly StackPanel footer=new(){Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
    readonly Border footerHost;
    protected AshDialog(Window owner,string heading,string subtitle,double width,double height)
    {
        Title=heading;Owner=owner;WindowStartupLocation=WindowStartupLocation.CenterOwner;Width=width;Height=height;
        // Keep actions available on narrow screens/DPI scales; the scrollable body adapts
        // when the available working area is smaller than the ideal dialog height.
        var work=WorkArea(owner);
        MaxWidth=Math.Max(240,work.Width-32);
        MaxHeight=Math.Max(280,work.Height-32);
        ResizeMode=ResizeMode.NoResize;WindowStyle=WindowStyle.None;ShowInTaskbar=false;FontFamily=owner.FontFamily;FontSize=12;
        Background=B("#212328");Foreground=B("#efeff5");UseLayoutRounding=true;SnapsToDevicePixels=true;
        WindowChrome.SetWindowChrome(this,WindowPlacement.CreateChrome(0));
        SourceInitialized+=(_,_)=>WindowPlacement.ApplyAppearance(new System.Windows.Interop.WindowInteropHelper(this).Handle,AshTheme.IsLight);
        var frame=new Border{BorderBrush=B("#42454e"),BorderThickness=new Thickness(WindowPlacement.UsesNativeCorners?0:1),CornerRadius=new CornerRadius(WindowPlacement.UsesNativeCorners?0:12),Padding=new Thickness(22,16,22,18)};
        var root=new DockPanel();frame.Child=root;Content=frame;
        var header=new Grid{Margin=new Thickness(0,0,0,16)};
        header.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(46)});
        header.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
        header.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(30)});
        var mark=new Image{Source=AshBrand.Icon,Width=34,Height=34,HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Center};
        header.Children.Add(mark);
        var headings=new StackPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,1,10,1)};
        headings.Children.Add(new TextBlock{Text=heading,FontSize=19,FontWeight=FontWeights.SemiBold,TextTrimming=TextTrimming.CharacterEllipsis});
        headings.Children.Add(new TextBlock{Text=subtitle,FontSize=11,Foreground=B("#bbbeca"),TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,4,0,0),LineHeight=15});
        Grid.SetColumn(headings,1);header.Children.Add(headings);
        var close=Button("×",Close,30);close.FontSize=19;close.FontWeight=FontWeights.Normal;close.Height=30;close.Margin=new Thickness(0);close.Background=Brushes.Transparent;close.VerticalAlignment=VerticalAlignment.Top;
        System.Windows.Automation.AutomationProperties.SetName(close,"Close");
        AshVisuals.CenterTooltip(close,"Close",false);
        Grid.SetColumn(close,2);header.Children.Add(close);
        var top=new StackPanel();top.Children.Add(header);top.Children.Add(new Border{Height=1,Background=B("#393b43"),Margin=new Thickness(0,0,0,14)});
        DockPanel.SetDock(top,Dock.Top);root.Children.Add(top);
        footerHost=new Border{BorderThickness=new Thickness(0,1,0,0),BorderBrush=B("#393b43"),Padding=new Thickness(0,14,0,0),Margin=new Thickness(0,14,0,0),Child=footer,Visibility=Visibility.Collapsed};
        DockPanel.SetDock(footerHost,Dock.Bottom);root.Children.Add(footerHost);
        root.Children.Add(new ScrollViewer{Style=AshVisuals.FloatingScrollViewer(),Content=Body,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,CanContentScroll=false,Focusable=false});
        PreviewKeyDown+=(_,e)=>{if(e.Key==System.Windows.Input.Key.Escape){Close();e.Handled=true;}};
        header.MouseLeftButtonDown+=(_,e)=>
        {
            if(e.OriginalSource is DependencyObject source)
            {
                for(DependencyObject? d=source;d!=null;d=d is Visual?VisualTreeHelper.GetParent(d):LogicalTreeHelper.GetParent(d))
                    if(d is Button)return;
            }
            try{DragMove();}catch(InvalidOperationException){}
        };
    }
    [StructLayout(LayoutKind.Sequential)] struct NativeRect{public int Left,Top,Right,Bottom;}
    [StructLayout(LayoutKind.Sequential)] struct NativeMonitorInfo{public int Size;public NativeRect Monitor,Work;public uint Flags;}
    [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr hwnd,uint flags);
    [DllImport("user32.dll",CharSet=CharSet.Auto)]
    [return:MarshalAs(UnmanagedType.Bool)]
    static extern bool GetMonitorInfo(IntPtr monitor,ref NativeMonitorInfo info);
    static Size WorkArea(Window owner)
    {
        // Position relative to the owner, but size for its actual monitor's work area,
        // not the primary display. Convert device pixels using the owner's WPF DPI transform.
        try
        {
            var hwnd=new System.Windows.Interop.WindowInteropHelper(owner).Handle;
            var monitor=MonitorFromWindow(hwnd,2);
            var info=new NativeMonitorInfo{Size=Marshal.SizeOf<NativeMonitorInfo>()};
            var target=PresentationSource.FromVisual(owner)?.CompositionTarget;
            if(monitor!=IntPtr.Zero&&target!=null&&GetMonitorInfo(monitor,ref info))
            {
                var size=target.TransformFromDevice.Transform(new Vector(info.Work.Right-info.Work.Left,info.Work.Bottom-info.Work.Top));
                if(size.X>0&&size.Y>0)return new Size(size.X,size.Y);
            }
        }catch(Exception ex)when(ex is InvalidOperationException or DllNotFoundException or EntryPointNotFoundException){}
        return SystemParameters.WorkArea.Size;
    }
    protected Button Button(string text,Action action,double width=106)
    {
        var b=new Button{Content=text,Width=width,Height=34,Background=B("#30323a"),Foreground=B("#efeff5"),Template=AshVisuals.ButtonTemplate(8),Cursor=System.Windows.Input.Cursors.Hand,Margin=new Thickness(6,0,0,0),HorizontalContentAlignment=HorizontalAlignment.Center,Padding=new Thickness(8,0,8,0)};
        b.Click+=(_,_)=>action();return b;
    }
    protected void SetFooter(params Button[] buttons)
    {
        footer.Children.Clear();
        foreach(var b in buttons)footer.Children.Add(b);
        footerHost.Visibility=buttons.Length>0?Visibility.Visible:Visibility.Collapsed;
    }
    protected static TextBlock Caption(string text)=>new(){Text=text,Foreground=B("#9396a5"),FontSize=10,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,12,0,8)};
    protected static Border Card(UIElement child,double padding=12)=>new(){Background=B("#292c33"),CornerRadius=new CornerRadius(10),BorderBrush=B("#393b43"),BorderThickness=new Thickness(1),Padding=new Thickness(padding),Child=child};
    protected static TextBlock Detail(string text)=>new(){Text=text,FontSize=12,Foreground=B("#bbbeca"),TextWrapping=TextWrapping.Wrap,LineHeight=18};
}
internal sealed class AboutWindow:AshDialog
{
    public AboutWindow(Window owner):base(owner,"About Ash Browser","A little more room for what matters.",470,390)
    {
        var info=new StackPanel();
        var versionRow=new DockPanel{LastChildFill=true};
        var version=new Border{CornerRadius=new CornerRadius(5),Background=B("#393646"),Padding=new Thickness(7,3,7,3),VerticalAlignment=VerticalAlignment.Center,Child=new TextBlock{Text="DEVELOPER PREVIEW",FontSize=9,Foreground=B("#b0a0ff"),FontWeight=FontWeights.SemiBold}};
        DockPanel.SetDock(version,Dock.Right);versionRow.Children.Add(version);
        versionRow.Children.Add(new TextBlock{Text="Version "+typeof(MainWindow).Assembly.GetName().Version!.ToString(3),FontWeight=FontWeights.SemiBold,FontSize=15,VerticalAlignment=VerticalAlignment.Center});
        info.Children.Add(versionRow);
        var summary=Detail("Ash is a Chromium-based Windows browser powered by Microsoft Edge WebView2.");summary.Margin=new Thickness(0,9,0,0);info.Children.Add(summary);
        Body.Children.Add(Card(info,14));
        Body.Children.Add(Caption("DESIGNED FOR FOCUS"));
        Body.Children.Add(Detail("A floating navigation bar, organized tabs, customizable Spaces and a personal new-tab workspace."));
        Body.Children.Add(Caption("BROWSING DATA"));
        Body.Children.Add(Detail("Normal browsing and Space settings are stored on this device. A Space lock limits access in the Ash interface; it is not a separate encrypted browser profile."));
        var close=Button("Done",Close);close.IsDefault=true;SetFooter(close);
    }
}
internal sealed class BrowserAppearanceWindow:AshDialog
{
    public BrowserAppearance Result {get;}
    readonly string directory;
    readonly Dictionary<string,Button> themes=new();
    readonly Dictionary<string,Button> swatches=new();
    readonly Button customTint;
    readonly CheckBox glassToggle;
    readonly Border preview=new(){Height=108,CornerRadius=new CornerRadius(9),ClipToBounds=true,Margin=new Thickness(0,0,0,10)};
    readonly TextBlock wallpaperLabel=new(){FontSize=11,TextTrimming=TextTrimming.CharacterEllipsis,VerticalAlignment=VerticalAlignment.Center};
    readonly TextBlock info=new(){FontSize=10,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,0)};
    BitmapSource? image;bool imported;
    public BrowserAppearanceWindow(Window owner,string directory,BrowserAppearance existing):base(owner,"Appearance","Personalize Ash on this device.",510,676)
    {
        this.directory=directory;Result=existing.Copy();Result.Normalize();image=WallpaperFiles.Load(directory,Result.Wallpaper);
        Body.Children.Add(Caption("BACKGROUND THEME"));
        var themeRow=new System.Windows.Controls.Primitives.UniformGrid{Columns=2,Rows=1};Body.Children.Add(themeRow);
        foreach(var theme in new[]{"Light","Dark"})
        {
            var b=Button(theme,()=>{Result.Theme=theme;Refresh();});b.Width=double.NaN;b.Height=69;b.Margin=new Thickness(0,0,5,0);
            var stack=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
            var miniature=new Grid{Width=54,Height=29,Margin=new Thickness(0,0,0,5)};
            var miniSettings=Result.Copy();miniSettings.Theme=theme;miniSettings.GlassEnabled=false;
            Brush Sample(string s)=>(Brush)new BrushConverter().ConvertFromString(BrowserPalette.Color(s,miniSettings))!;
            miniature.Children.Add(new Border{Background=Sample("#232730"),CornerRadius=new CornerRadius(5),BorderThickness=new Thickness(1),BorderBrush=Sample("#42454e")});
            var sidebar=new Border{Width=11,HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(2),Background=Sample("#212328"),CornerRadius=new CornerRadius(3)};
            miniature.Children.Add(sidebar);
            miniature.Children.Add(new Border{Height=6,Width=30,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Bottom,Margin=new Thickness(8,0,0,3),Background=Sample("#27292e"),CornerRadius=new CornerRadius(2),BorderBrush=Sample("#42454e"),BorderThickness=new Thickness(1)});
            stack.Children.Add(miniature);stack.Children.Add(new TextBlock{Text=theme,TextAlignment=TextAlignment.Center,FontSize=11,FontWeight=FontWeights.Medium});
            b.Content=stack;themes[theme]=b;themeRow.Children.Add(b);
            AshVisuals.CenterTooltip(b,theme+" theme");
            System.Windows.Automation.AutomationProperties.SetName(b,theme+" theme");
        }
        Body.Children.Add(Caption("MATERIAL"));
        var material=new DockPanel();
        glassToggle=new CheckBox{IsChecked=Result.GlassEnabled,Content=Result.GlassEnabled?"On":"Off",Template=GlassSwitchTemplate(),FocusVisualStyle=AshVisuals.KeyboardCue,Cursor=System.Windows.Input.Cursors.Hand,Width=82,Height=33,FontSize=11,Foreground=B("#efeff5"),VerticalAlignment=VerticalAlignment.Center};
        System.Windows.Automation.AutomationProperties.SetName(glassToggle,"Glass effect");
        AshVisuals.CenterTooltip(glassToggle,"Turn frosted glass on or off");
        DockPanel.SetDock(glassToggle,Dock.Right);material.Children.Add(glassToggle);
        var materialLabels=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
        materialLabels.Children.Add(new TextBlock{Text="Glass effect",FontSize=12,FontWeight=FontWeights.Medium});
        materialLabels.Children.Add(new TextBlock{Text="Blur behind floating controls. Off uses matte.",FontSize=10,Foreground=B("#9396a5"),TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,4,8,0)});
        material.Children.Add(materialLabels);Body.Children.Add(Card(material,10));
        glassToggle.Checked+=(_,_)=>{Result.GlassEnabled=true;Refresh();};
        glassToggle.Unchecked+=(_,_)=>{Result.GlassEnabled=false;Refresh();};
        Body.Children.Add(Caption("TINT COLOR"));
        var tintRow=new DockPanel();Body.Children.Add(tintRow);
        customTint=Button("Custom color",()=>
        {
            var picker=new TintPickerWindow(this,Result.Tint);
            if(picker.ShowDialog()==true){Result.Tint=picker.Result;Refresh();}
        },106);customTint.Height=38;DockPanel.SetDock(customTint,Dock.Right);tintRow.Children.Add(customTint);
        var colors=new System.Windows.Controls.Primitives.UniformGrid{Columns=AppearanceCatalog.Colors.Length,Rows=1,HorizontalAlignment=HorizontalAlignment.Stretch};
        tintRow.Children.Add(colors);
        foreach(var (name,color) in AppearanceCatalog.Colors)
        {
            var tile=new Border{Background=(Brush)new BrushConverter().ConvertFromString(color)!,Width=21,Height=21,CornerRadius=new CornerRadius(5)};
            var b=Button("",()=>{Result.Tint=color;Refresh();});b.Width=double.NaN;b.Height=38;b.Margin=new Thickness(0,0,4,0);b.Content=tile;
            AshVisuals.CenterTooltip(b,name);System.Windows.Automation.AutomationProperties.SetName(b,name);
            swatches[color]=b;colors.Children.Add(b);
        }
        Body.Children.Add(Caption("NEW TAB WALLPAPER"));
        Body.Children.Add(preview);
        var fileRow=new DockPanel();var pick=Button("Choose image",Choose,111);DockPanel.SetDock(pick,Dock.Right);fileRow.Children.Add(pick);
        var reset=Button("Reset",()=>{image=null;Result.Wallpaper="";imported=false;Refresh();},68);DockPanel.SetDock(reset,Dock.Right);fileRow.Children.Add(reset);fileRow.Children.Add(wallpaperLabel);Body.Children.Add(fileRow);
        info.Foreground=B("#9396a5");Body.Children.Add(info);
        var cancel=Button("Cancel",()=>DialogResult=false);cancel.IsCancel=true;
        var apply=Button("Apply",()=>{try{if(imported&&image!=null)Result.Wallpaper=WallpaperFiles.Import(directory,image);Result.Normalize();DialogResult=true;}catch(Exception ex){info.Text="Could not save wallpaper: "+ex.Message;}},120);apply.IsDefault=true;apply.Background=B("#393646");SetFooter(cancel,apply);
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
        foreach(var (theme,b) in themes)b.Background=theme==Result.Theme?B("#393646"):B("#30323a");
        foreach(var (hex,b) in swatches)b.Background=hex==Result.Tint?B("#393646"):B("#30323a");
        customTint.Background=swatches.ContainsKey(Result.Tint)?B("#30323a"):B("#393646");
        glassToggle.Content=Result.GlassEnabled?"On":"Off";
        var chip=new DockPanel{LastChildFill=true};
        var sq=new Border{Width=14,Height=14,Background=(Brush)new BrushConverter().ConvertFromString(Result.Tint)!,CornerRadius=new CornerRadius(4),Margin=new Thickness(0,0,7,0),VerticalAlignment=VerticalAlignment.Center};
        DockPanel.SetDock(sq,Dock.Left);chip.Children.Add(sq);chip.Children.Add(new TextBlock{Text="Custom color",VerticalAlignment=VerticalAlignment.Center,FontSize=11});customTint.Content=chip;
        preview.Background=P("#232730");
        var grid=new Grid{ClipToBounds=true};
        // Same independent source + clipped blur path used by the browser bar.
        var samplePage=new Grid{ClipToBounds=true,Background=image!=null?new ImageBrush(image){Stretch=Stretch.UniformToFill}:AshVisuals.NewTabBackground(Result)};
        var greeting=new StackPanel{HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,0,24)};
        Brush greetingInk=image!=null?(WallpaperContrast.UseDarkInk(image)?Brushes.Black:Brushes.White):P("#efeff5");
        greeting.Children.Add(new Image{Width=22,Height=22,Source=AshBrand.Flame(greetingInk)});
        var sampleLabel=new TextBlock{Text="Where to next?",FontSize=13,FontWeight=FontWeights.Medium,Foreground=greetingInk,HorizontalAlignment=HorizontalAlignment.Center,TextAlignment=TextAlignment.Center};
        greeting.Children.Add(sampleLabel);
        if(image!=null)greeting.Effect=new System.Windows.Media.Effects.DropShadowEffect{Color=ReferenceEquals(greetingInk,Brushes.Black)?Colors.White:Colors.Black,Opacity=.65,ShadowDepth=1,BlurRadius=4};
        samplePage.Children.Add(greeting);grid.Children.Add(samplePage);
        var mockBar=new Border{Width=181,Height=24,CornerRadius=new CornerRadius(7),Background=P("#27292e"),BorderThickness=Result.GlassEnabled?new Thickness(1):new Thickness(0),VerticalAlignment=VerticalAlignment.Bottom,HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,0,0,9),Child=new TextBlock{Text="Search or enter address",FontSize=9,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,Foreground=P("#efeff5")}};
        var frost=new FrostedBackdrop(samplePage,mockBar);grid.Children.Add(frost);
        grid.Children.Add(mockBar);AshVisuals.ApplyGlassSurface(mockBar,Result,false);frost.SetEnabled(Result.GlassEnabled);preview.Child=grid;
        wallpaperLabel.Text=image==null?"Default background":imported?"New image selected":"Custom wallpaper";
        info.Text="Your wallpaper stays on this device. Glass blurs the page and wallpaper behind the floating controls.";
    }
    internal static ControlTemplate GlassSwitchTemplate()
    {
        var template=new ControlTemplate(typeof(CheckBox));
        var switchHost=new FrameworkElementFactory(typeof(Grid));switchHost.AppendChild(AshVisuals.Interaction());
        var row=new FrameworkElementFactory(typeof(DockPanel));row.SetValue(Panel.BackgroundProperty,Brushes.Transparent);
        var track=new FrameworkElementFactory(typeof(Border));track.Name="Track";track.SetValue(DockPanel.DockProperty,Dock.Right);track.SetValue(FrameworkElement.WidthProperty,38d);track.SetValue(FrameworkElement.HeightProperty,22d);track.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);track.SetValue(Border.CornerRadiusProperty,new CornerRadius(11));track.SetResourceReference(Border.BackgroundProperty,AshTheme.Resource("#3b3e46"));track.SetResourceReference(Border.BorderBrushProperty,AshTheme.Resource("#42454e"));track.SetValue(Border.BorderThicknessProperty,new Thickness(1));
        var thumb=new FrameworkElementFactory(typeof(Border));thumb.Name="Thumb";thumb.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Left);thumb.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);thumb.SetValue(FrameworkElement.WidthProperty,14d);thumb.SetValue(FrameworkElement.HeightProperty,14d);thumb.SetValue(FrameworkElement.MarginProperty,new Thickness(3,0,3,0));thumb.SetResourceReference(Border.BackgroundProperty,AshTheme.Resource("#bbbeca"));thumb.SetValue(Border.CornerRadiusProperty,new CornerRadius(7));track.AppendChild(thumb);row.AppendChild(track);
        var label=new FrameworkElementFactory(typeof(ContentPresenter));label.SetValue(ContentPresenter.VerticalAlignmentProperty,VerticalAlignment.Center);label.SetValue(ContentPresenter.HorizontalAlignmentProperty,HorizontalAlignment.Center);row.AppendChild(label);switchHost.AppendChild(row);template.VisualTree=switchHost;
        var active=new Trigger{Property=System.Windows.Controls.Primitives.ToggleButton.IsCheckedProperty,Value=true};active.Setters.Add(new Setter(Border.BackgroundProperty,new DynamicResourceExtension(AshTheme.Resource("#393646")),"Track"));active.Setters.Add(new Setter(Border.BorderBrushProperty,new DynamicResourceExtension(AshTheme.Resource("#b0a0ff")),"Track"));active.Setters.Add(new Setter(Border.BackgroundProperty,new DynamicResourceExtension(AshTheme.Resource("#b0a0ff")),"Thumb"));active.Setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Right,"Thumb"));template.Triggers.Add(active);
        return template;
    }

}
