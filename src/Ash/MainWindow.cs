using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Animation;
using System.Windows.Shell;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using ShapePath=System.Windows.Shapes.Path;

namespace Ash;
public sealed class MainWindow : Window
{
    static Brush B(string hex) => AshTheme.Paint(hex);
    static readonly Brush Chrome=B("#212328"), Page=B("#232730"), Bar=B("#27292e"), Shelf=B("#30333a"), Hover=B("#3b3e46"), Selected=B("#393646"), Text=B("#efeff5"), Muted=B("#bbbeca"), Dim=B("#9396a5"), AddressSurface=B("#17191f"), Card=B("#30323a"), Subtle=B("#2b2d35"), Accent=B("#b0a0ff");
    static readonly Dictionary<string,string> Symbols = new(){
        ["sidebar"]="M3 4H21V20H3Z M9 4V20", ["back"]="M14 6L8 12L14 18", ["forward"]="M10 6L16 12L10 18", ["reload"]="M20 5v5h-5M20 10a8 8 0 1 0-.9 8", ["star"]="m12 3 2.8 5.8 6.4.9-4.6 4.5 1.1 6.4-5.7-3-5.7 3 1.1-6.4-4.6-4.5 6.4-.9z", ["extensions"]="M4 7H8V5A2.5 2.5 0 0 1 13 5V7H17V11H19A2.5 2.5 0 0 1 19 16H17V20H13V18A2.5 2.5 0 0 0 8 18V20H4V15H6A2 2 0 1 0 6 11H4Z", ["download"]="M12 3v12m-5-5 5 5 5-5M4 16v4a1 1 0 0 0 1 1h14a1 1 0 0 0 1-1v-4", ["menu"]="M4 12H6 M11 12H13 M18 12H20", ["search"]="M16.5 10.5A6 6 0 1 1 4.5 10.5A6 6 0 1 1 16.5 10.5 M15 15L21 21", ["briefcase"]="M3 7H21V20H3Z M8 7V4H16V7 M3 12H21", ["mail"]="M3 5H21V19H3Z M3 5L12 12L21 5", ["calendar"]="M4 5H20V21H4Z M8 3V7 M16 3V7 M4 10H20 M8 14H10", ["play"]="M8 4L20 12L8 20Z", ["square"]="M6 6H18V18H6Z", ["lock"]="M5.5 10H18.5V21H5.5Z M8 10V7A4 4 0 0 1 16 7V10 M12 14V17", ["plus"]="M12 5V19 M5 12H19", ["close"]="M6 6L18 18 M18 6L6 18", ["min"]="M5 12H19", ["max"]="M5 5H19V19H5Z", ["restore"]="M8 5H19V16 M5 8H16V19H5Z", ["chevron"]="M7 9L12 14L17 9", ["right"]="M9 6L15 12L9 18", ["folder"]="M3 6a2 2 0 0 1 2-2h5l2 3h7a2 2 0 0 1 2 2v9a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2Z", ["home"]="M3 11L12 3 21 11M5 10V21H19V10M9 21V15H15V21", ["code"]="M8 7L3 12 8 17M16 7L21 12 16 17M14 4L10 20", ["palette"]="M12 3A9 9 0 1 0 12 21H14A2 2 0 0 0 14 17A2 2 0 0 1 16 15H19A2 2 0 0 0 21 13A9 9 0 0 0 12 3Z M7 10L7.1 10 M11 7L11.1 7 M15 8L15.1 8", ["globe"]="M12 3A9 9 0 1 0 12 21A9 9 0 1 0 12 3 M3 12H21 M12 3C6 7 6 17 12 21 M12 3C18 7 18 17 12 21"};
    readonly string directory; readonly StateStore store; readonly BrowserState state; readonly DispatcherTimer saveTimer;
    readonly Dictionary<Guid,WebView2CompositionControl> views=new(); readonly Dictionary<Guid,Task> initializing=new();
    readonly Dictionary<Guid,ImageSource> favicons=new(); readonly HashSet<Guid> secureNavigations=new(); readonly Dictionary<Guid,string> errors=new();
    CoreWebView2Environment? environment; Task<CoreWebView2Environment>? environmentTask;
    readonly Grid content=new(), pageViews=new(), side=new(); readonly ColumnDefinition sideColumn=new(){Width=GridLength.Auto};
    readonly Border sideHost=new(){Width=0,ClipToBounds=true};
    readonly StackPanel tabList=new(), shortcuts=new(){Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center};
    readonly TextBlock tabCount=new(), pageTitle=new(), errorText=new(); readonly Image titleIcon=new();
    readonly TextBox address=new(); readonly TextBlock addressDisplay=new(); readonly ContentControl addressGlyph=new(); readonly Border newTab=new(), shelf=new(), error=new(); readonly Border toolbar=new(); readonly Border greetingSurface=new();
    readonly Button back, forward, reload, star, download, maximize, sideToggle;
    readonly Border downloadBadge=new(){Width=13,Height=13,CornerRadius=new CornerRadius(7),Background=B("#7766ed"),BorderThickness=new Thickness(1),BorderBrush=B("#24262c"),HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Top,Margin=new Thickness(0,-2,-3,0),IsHitTestVisible=false,Visibility=Visibility.Collapsed};
    readonly TextBlock downloadCount=Label("",8,Brushes.White,FontWeights.Bold,true);
    readonly List<CoreWebView2DownloadOperation> downloads=new();
    ContextMenu? openMenu; FrameworkElement? openMenuAnchor;
    ShortcutDockLayout? lastDockLayout;
    bool closing, savingFailed; bool chromeReady;
    Workspace Work => state.Workspaces.First(w=>w.Id==state.ActiveWorkspace);
    BrowserTab Active => Work.Tabs.First(t=>t.Id==Work.ActiveTab);
    WebView2CompositionControl? ActiveView => views.GetValueOrDefault(Active.Id);
    CoreWebView2? Core => ActiveView?.CoreWebView2;
    ImageSource appIcon = new BitmapImage(new Uri("pack://application:,,,/assets/Ash.png"));

    public MainWindow(string directory)
    {
        this.directory=directory; store=new StateStore(directory); state=store.Load(); AshTheme.Apply(state.Appearance);
        saveTimer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(350)}; saveTimer.Tick+=(_,_)=>{saveTimer.Stop();Save();};
        Title="Ash"; Icon=appIcon; Background=Chrome; Foreground=Text; FontFamily=new FontFamily(new Uri("pack://application:,,,/"), "./assets/fonts/#Inter, Segoe UI"); FontSize=12;
        Width=1408;Height=868;MinWidth=720;MinHeight=480;WindowStartupLocation=WindowStartupLocation.CenterScreen; WindowStyle=WindowStyle.None; ResizeMode=ResizeMode.CanResize;
        WindowChrome.SetWindowChrome(this,new WindowChrome{CaptionHeight=0,ResizeBorderThickness=new Thickness(6),GlassFrameThickness=new Thickness(0),CornerRadius=new CornerRadius(12),UseAeroCaptionButtons=false});
        SourceInitialized+=(_,_)=>{var hwnd=new WindowInteropHelper(this).Handle; var source=HwndSource.FromHwnd(hwnd); source?.AddHook(WindowMessage); WindowPlacement.ApplyAppearance(hwnd);};
        var root=new Grid{UseLayoutRounding=true,SnapsToDevicePixels=true}; root.RowDefinitions.Add(new RowDefinition{Height=new GridLength(36)});root.RowDefinitions.Add(new RowDefinition()); Content=root;
        var titleBar=new Grid{Background=Chrome,Margin=new Thickness(6,0,4,0)};
        titleBar.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(122)});titleBar.ColumnDefinitions.Add(new ColumnDefinition());titleBar.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(122)});root.Children.Add(titleBar);
        var titleLeft=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};titleBar.Children.Add(titleLeft);
        titleLeft.Children.Add(new Image{Source=appIcon,Width=22,Height=22,Margin=new Thickness(6,0,4,0)});
        sideToggle=IconButton("sidebar","Toggle sidebar (Ctrl+B)",()=>SetSidebar(!state.SidebarOpen),26,26);titleLeft.Children.Add(sideToggle);
        tabCount.Foreground=Dim;tabCount.FontSize=11.1;tabCount.VerticalAlignment=VerticalAlignment.Center;tabCount.Margin=new Thickness(7,0,0,0);titleLeft.Children.Add(tabCount);
        var titleCenter=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};Grid.SetColumn(titleCenter,1);titleBar.Children.Add(titleCenter);
        titleIcon.Width=14;titleIcon.Height=14;titleIcon.Margin=new Thickness(0,0,7,0);titleCenter.Children.Add(titleIcon);pageTitle.TextTrimming=TextTrimming.CharacterEllipsis;pageTitle.MaxWidth=500;pageTitle.Foreground=B("#d5d6de");pageTitle.FontSize=11.4;titleCenter.Children.Add(pageTitle);
        titleBar.MouseLeftButtonDown+=(_,e)=>{if(e.ChangedButton!=MouseButton.Left||e.OriginalSource is DependencyObject d&&AncestorButton(d))return;if(e.ClickCount==2) ToggleMaximize();else try{DragMove();}catch(InvalidOperationException){}};
        var windowButtons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};Grid.SetColumn(windowButtons,2);titleBar.Children.Add(windowButtons);
        windowButtons.Children.Add(IconButton("min","Minimize",()=>WindowState=WindowState.Minimized,33,34));maximize=IconButton("max","Maximize",ToggleMaximize,33,34);windowButtons.Children.Add(maximize);windowButtons.Children.Add(IconButton("close","Close",Close,33,34));
        StateChanged+=(_,_)=>maximize.Content=Glyph(WindowState==WindowState.Maximized?"restore":"max",Text,14);
        var body=new Grid{Margin=new Thickness(6,0,6,6)};body.ColumnDefinitions.Add(sideColumn);body.ColumnDefinitions.Add(new ColumnDefinition());Grid.SetRow(body,1);root.Children.Add(body);
        side.Background=Chrome;side.Width=246;side.HorizontalAlignment=HorizontalAlignment.Left;sideHost.Child=side;body.Children.Add(sideHost);Grid.SetColumn(content,1);body.Children.Add(content);content.ClipToBounds=true;content.Background=Page;
        // Clip the actual webpage and every overlay to the available content surface.
        content.SizeChanged+=(_,_)=>{content.Clip=new RectangleGeometry(new Rect(0,0,Math.Max(0,content.ActualWidth),Math.Max(0,content.ActualHeight)),12,12);};
        content.Children.Add(pageViews);content.Children.Add(newTab);content.Children.Add(error);content.Children.Add(shelf);content.Children.Add(toolbar);
        var frame=new Border{BorderBrush=B("#383b41"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(12),IsHitTestVisible=false};
        Grid.SetRowSpan(frame,2);Panel.SetZIndex(frame,100);root.Children.Add(frame);
        StateChanged+=(_,_)=>frame.Visibility=WindowState==WindowState.Maximized?Visibility.Collapsed:Visibility.Visible;
        newTab.Background=Page; var greeting=new StackPanel{VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center};
        greeting.Children.Add(new Image{Source=appIcon,Width=64,Height=64,Margin=new Thickness(0,0,0,25)});
        greeting.Children.Add(Label("Where to next?",36,B("#eff0f9"),FontWeights.Medium,true));var tagline=Label("A little more room for what matters.",14,B("#aeb1c5"),FontWeights.Normal,true);tagline.Margin=new Thickness(0,8,0,0);greeting.Children.Add(tagline);greetingSurface.Child=greeting;greetingSurface.HorizontalAlignment=HorizontalAlignment.Center;greetingSurface.VerticalAlignment=VerticalAlignment.Center;greetingSurface.CornerRadius=new CornerRadius(14);greetingSurface.Padding=new Thickness(25,20,25,20);newTab.Child=greetingSurface;ApplyWallpaper();
        error.Background=Page;error.Visibility=Visibility.Collapsed;var errorStack=new StackPanel{VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center,MaxWidth=460};errorText.FontSize=15;errorText.Foreground=Text;errorText.TextWrapping=TextWrapping.Wrap;errorText.TextAlignment=TextAlignment.Center;errorStack.Children.Add(errorText);errorStack.Children.Add(ActionButton("Try again",()=>_ = Retry(),new Thickness(0,18,0,0)));error.Child=errorStack;
        shelf.Background=Shelf;shelf.CornerRadius=new CornerRadius(14);shelf.Width=112;shelf.MaxWidth=656;shelf.Height=94;shelf.HorizontalAlignment=HorizontalAlignment.Center;shelf.VerticalAlignment=VerticalAlignment.Bottom;shelf.Margin=new Thickness(0,0,0,32);shelf.Padding=new Thickness(0,14,0,0);shelf.Child=shortcuts;shortcuts.VerticalAlignment=VerticalAlignment.Top;
        toolbar.Background=Bar;toolbar.CornerRadius=new CornerRadius(12);toolbar.Width=706;toolbar.MaxWidth=706;toolbar.Height=42;toolbar.HorizontalAlignment=HorizontalAlignment.Center;toolbar.VerticalAlignment=VerticalAlignment.Bottom;toolbar.Margin=new Thickness(12,0,12,16);toolbar.Padding=new Thickness(7,6,7,6);toolbar.Effect=new System.Windows.Media.Effects.DropShadowEffect{BlurRadius=15,ShadowDepth=3,Opacity=.28,Color=Colors.Black};
        content.SizeChanged+=(_,_)=>{toolbar.Width=Math.Min(706,Math.Max(0,content.ActualWidth-24));pageTitle.MaxWidth=Math.Max(40,Math.Min(500,ActualWidth-300));if(chromeReady)RenderShortcuts(false);};
        var controls=new DockPanel{LastChildFill=true};toolbar.Child=controls;
        back=IconButton("back","Back (Alt+Left)",()=>{if(Core?.CanGoBack==true)Core.GoBack();},29,30);forward=IconButton("forward","Forward (Alt+Right)",()=>{if(Core?.CanGoForward==true)Core.GoForward();},29,30);reload=IconButton("reload","Reload (Ctrl+R)",ReloadActive,29,30);
        foreach(var b in new[]{back,forward,reload}){DockPanel.SetDock(b,Dock.Left);controls.Children.Add(b);}
        var menu=IconButton("menu","Browser menu",()=>{},32,30);menu.Click+=(_,_)=>ShowMainMenu(menu);
        download=IconButton("download","Downloads",()=>{},32,30);
        var downloadIcon=new Grid{Width=24,Height=24};downloadIcon.Children.Add(Glyph("download",Text,17));downloadBadge.Child=downloadCount;downloadIcon.Children.Add(downloadBadge);download.Content=downloadIcon;download.Click+=(_,_)=>ShowDownloads(download);
        var extensions=IconButton("extensions","Extensions",()=>{},32,30);extensions.Click+=(_,_)=>ShowExtensions(extensions);
        star=IconButton("star","Bookmark this page",ToggleBookmark,29,30);
        foreach(var b in new[]{menu,download,extensions}){DockPanel.SetDock(b,Dock.Right);controls.Children.Add(b);}
        var urlBorder=new Border{CornerRadius=new CornerRadius(8),Background=AddressSurface,Margin=new Thickness(18,0,9,0),Padding=new Thickness(12,0,3,0)};controls.Children.Add(urlBorder);
        var urlDock=new DockPanel();urlBorder.Child=urlDock;
        addressGlyph.Content=Glyph("search",Dim,14);addressGlyph.Margin=new Thickness(0,0,7,0);DockPanel.SetDock(addressGlyph,Dock.Left);urlDock.Children.Add(addressGlyph);
        DockPanel.SetDock(star,Dock.Right);urlDock.Children.Add(star);
        address.Background=Brushes.Transparent;address.Foreground=Text;address.BorderThickness=new Thickness(0);address.VerticalContentAlignment=VerticalAlignment.Center;address.FontSize=11.5;address.Padding=new Thickness(0);address.CaretBrush=Text;
        var addressHost=new Grid();addressHost.Children.Add(address);addressDisplay.FontSize=11.5;addressDisplay.VerticalAlignment=VerticalAlignment.Center;addressDisplay.TextTrimming=TextTrimming.CharacterEllipsis;addressDisplay.IsHitTestVisible=false;addressHost.Children.Add(addressDisplay);urlDock.Children.Add(addressHost);
        address.GotKeyboardFocus+=(_,_)=>{address.Foreground=Text;addressDisplay.Visibility=Visibility.Collapsed;address.SelectAll();};
        address.LostKeyboardFocus+=(_,_)=>RefreshAddress();
        address.PreviewKeyDown+=async(_,e)=>{if(e.Key==Key.Enter){e.Handled=true;await NavigateInput(address.Text);}else if(e.Key==Key.Escape){e.Handled=true;RefreshAddress(true);Keyboard.ClearFocus();}};
        AddHandler(Mouse.PreviewMouseUpEvent,new MouseButtonEventHandler(OutsideSidebar),true);
        PreviewKeyDown+=Keys;Closing+=(_,_)=>{closing=true;saveTimer.Stop();Save();};Closed+=(_,_)=>{foreach(var v in views.Values)try{v.Dispose();}catch(Exception ex){System.Diagnostics.Debug.WriteLine(ex);}views.Clear();};
        BuildSidebar();SetSidebar(state.SidebarOpen);chromeReady=true;ApplyGlassTreatment();RenderShortcuts();
        Loaded+=async(_,_)=>{
            if(store.RecoveredFromBackup)MessageBox.Show(this,"Ash recovered your previous session from its local backup.","Ash");
            else if(store.LoadFailed)MessageBox.Show(this,"Your session file couldn't be read. Ash will preserve it before saving a new session.","Ash");
            await SelectTab(Active);
        };
    }
    static bool IsInside(DependencyObject? child,DependencyObject target)
    {
        while(child!=null)
        {
            if(ReferenceEquals(child,target))return true;
            child=child is Visual or System.Windows.Media.Media3D.Visual3D?VisualTreeHelper.GetParent(child):LogicalTreeHelper.GetParent(child);
        }
        return false;
    }
    void OutsideSidebar(object sender,MouseButtonEventArgs e)
    {
        if(!state.SidebarOpen||e.OriginalSource is not DependencyObject source||IsInside(source,sideHost)||IsInside(source,sideToggle))return;
        // Let the original mouse-up/click reach the page or toolbar first; resizing before
        // dispatch could shift a link or button out from under the pointer.
        Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(()=>{
            if(!closing&&state.SidebarOpen)SetSidebar(false,false);
        }));
    }
    static bool AncestorButton(DependencyObject d){while(d!=null){if(d is ButtonBase)return true;d=d is Visual or System.Windows.Media.Media3D.Visual3D?VisualTreeHelper.GetParent(d):LogicalTreeHelper.GetParent(d);}return false;}
    static TextBlock Label(string s,double size,Brush color,FontWeight weight,bool centered=false)=>new(){Text=s,FontSize=size,Foreground=color,FontWeight=weight,TextAlignment=centered?TextAlignment.Center:TextAlignment.Left,VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis};
    static FrameworkElement Glyph(string name,Brush color,double size=17)
    {
        var canvas=new Canvas{Width=24,Height=24};
        var geometry=new GeometryGroup();
        void Round(double x,double y,double w,double h,double r)=>geometry.Children.Add(new RectangleGeometry(new Rect(x,y,w,h),r,r));
        void PathData(string d)=>geometry.Children.Add(Geometry.Parse(d));
        switch(name)
        {
            case "sidebar": Round(3,4,18,16,3);PathData("M9 4V20");break;
            case "max": Round(5,5,14,14,1);break;
            case "lock": Round(5.5,10,13,11,2);PathData("M8 10V7a4 4 0 0 1 8 0v3m-4 4v3");break;
            case "search": geometry.Children.Add(new EllipseGeometry(new Point(10.5,10.5),6.5,6.5));PathData("m16 16 5 5");break;
            case "mail": Round(3,5,18,14,2);PathData("m4 7 8 6 8-6");break;
            case "calendar": Round(4,5,16,16,2);PathData("M8 3v4m8-4v4M4 10h16m-9 5h2");break;
            case "briefcase": Round(3,7,18,13,2);PathData("M8 7V5a1 1 0 0 1 1-1h6a1 1 0 0 1 1 1v2M3 12h18");break;
            case "menu": foreach(var x in new[]{5,12,19})geometry.Children.Add(new EllipseGeometry(new Point(x,12),1.2,1.2));break;
            default: PathData(Symbols[name]);break;
        }
        canvas.Children.Add(new ShapePath{Data=geometry,Stroke=color,StrokeThickness=1.65,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round,Fill=name=="play"?color:Brushes.Transparent,Stretch=Stretch.None});
        return new Viewbox{Width=size,Height=size,Stretch=Stretch.Uniform,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center,Child=canvas};
    }
    IntPtr WindowMessage(IntPtr hwnd,int message,IntPtr wParam,IntPtr lParam,ref bool handled)
    {
        if(message==WindowPlacement.GetMinMaxInfo && WindowPlacement.ApplyWorkArea(hwnd,lParam,MinWidth,MinHeight))handled=true;
        return IntPtr.Zero;
    }
    static readonly ControlTemplate ButtonSkin=AshVisuals.ButtonTemplate(8), TileSkin=AshVisuals.ButtonTemplate(10);
    static Button IconButton(string name,string help,Action action,double width=32,double height=32){var b=new Button{Content=Glyph(name,Text,16),Width=width,Height=height,HorizontalContentAlignment=HorizontalAlignment.Center,Background=Brushes.Transparent,Foreground=Text,Template=ButtonSkin,ToolTip=help,Cursor=Cursors.Hand};ToolTipService.SetInitialShowDelay(b,450);ToolTipService.SetShowDuration(b,7000);ToolTipService.SetPlacement(b,PlacementMode.Top);ToolTipService.SetVerticalOffset(b,-12);System.Windows.Automation.AutomationProperties.SetName(b,help);b.Click+=(_,_)=>action();return b;}
    static Button ActionButton(string title,Action action,Thickness? margin=null){var b=new Button{Content=title,Foreground=Text,Background=Hover,Height=34,HorizontalContentAlignment=HorizontalAlignment.Center,Template=ButtonSkin,Margin=margin??new Thickness(0),Padding=new Thickness(10,0,10,0),Cursor=Cursors.Hand};b.Click+=(_,_)=>action();return b;}
    void ToggleMaximize()=>WindowState=WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;
    void SetSidebar(bool open,bool dismissMenu=true)
    {
        if(dismissMenu||(openMenuAnchor!=null&&IsInside(openMenuAnchor,sideHost)))DismissMenu();state.SidebarOpen=open;double target=open?246:0;double from=sideHost.Width;
        sideHost.BeginAnimation(WidthProperty,null);sideHost.Width=target;
        if(chromeReady&&AshVisuals.Motion&&from!=target)
            sideHost.BeginAnimation(WidthProperty,new DoubleAnimation(from,target,TimeSpan.FromMilliseconds(190)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut},FillBehavior=FillBehavior.Stop});
        side.IsEnabled=open;sideToggle.Background=open?B("#494355"):Brushes.Transparent;
        if(chromeReady){if(open)AshVisuals.Appear(side,0);QueueSave();}
    }
    void QueueSave(){if(closing)return;saveTimer.Stop();saveTimer.Start();}
    void Save(){try{store.Save(state);savingFailed=false;}catch(Exception ex){if(!savingFailed){savingFailed=true;MessageBox.Show(this,"Ash couldn't save your session.\n"+ex.Message,"Ash");}}}
    static Button CardButton(FrameworkElement content,Brush background,double height,Action action)
    {
        var button=new Button{Content=content,Height=height,Background=background,Foreground=Text,Template=ButtonSkin,HorizontalContentAlignment=HorizontalAlignment.Stretch,Padding=new Thickness(8,0,8,0),Cursor=Cursors.Hand};
        button.Click+=(_,_)=>action();return button;
    }
    void BuildSidebar()
    {
        // Reuse the existing tab list; detach it from the previous ScrollViewer.
        if(tabList.Parent is ScrollViewer old)old.Content=null;
        side.Children.Clear();side.RowDefinitions.Clear();side.RowDefinitions.Add(new RowDefinition{Height=new GridLength(44)});side.RowDefinitions.Add(new RowDefinition());side.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        var header=new DockPanel{Margin=new Thickness(11,0,10,0)};
        var more=IconButton("menu","Tab menu",()=>{},25,28);more.Click+=(_,_)=>OpenMenu(Menu(new("New tab",()=>_ = AddTab(),"Ctrl+T"),new("Create space",CreateWorkspace),new("Toggle sidebar",()=>SetSidebar(false),"Ctrl+B")),more,false);
        DockPanel.SetDock(more,Dock.Right);header.Children.Add(more);header.Children.Add(Label("Open tabs",13.5,Text,FontWeights.SemiBold));side.Children.Add(header);
        var scroller=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Content=tabList,Margin=new Thickness(9,0,15,0)};Grid.SetRow(scroller,1);side.Children.Add(scroller);
        var bottom=new StackPanel{Margin=new Thickness(8,8,16,17)};
        bottom.Children.Add(new Border{Height=1,Background=B("#3b3d43"),Margin=new Thickness(0,0,0,8)});
        bottom.Children.Add(Label("SPACES",10,Dim,FontWeights.SemiBold));
        var workspaceRow=new DockPanel();
        var caret=Glyph("chevron",Muted,13);DockPanel.SetDock(caret,Dock.Right);workspaceRow.Children.Add(caret);
        var badge=AppearanceBadge(Work.Icon,AppearanceCatalog.WorkspaceColor(Work.Color),24,14);badge.Margin=new Thickness(0,0,8,0);DockPanel.SetDock(badge,Dock.Left);workspaceRow.Children.Add(badge);
        var names=new StackPanel{VerticalAlignment=VerticalAlignment.Center};names.Children.Add(Label(Work.Name,12,Text,FontWeights.SemiBold));names.Children.Add(Label(state.Workspaces.Count==1?"1 space":$"{state.Workspaces.Count} spaces",10,B("#abb0bf"),FontWeights.Normal));workspaceRow.Children.Add(names);
        var workspaceButton=CardButton(workspaceRow,Card,42,()=>{});workspaceButton.Margin=new Thickness(0,8,0,7);
        workspaceButton.ToolTip="Switch or customize spaces";
        workspaceButton.Click+=(_,_)=>{
            var menu=Menu();MenuHeading(menu,"Spaces");
            foreach(var w in state.Workspaces)
            {
                var header=new DockPanel();var icon=AppearanceBadge(w.Icon,AppearanceCatalog.WorkspaceColor(w.Color),22,13);icon.Margin=new Thickness(0,0,10,0);DockPanel.SetDock(icon,Dock.Left);header.Children.Add(icon);
                if(w.Id==Work.Id){var check=Label("✓",13,Accent,FontWeights.SemiBold);DockPanel.SetDock(check,Dock.Right);header.Children.Add(check);}
                header.Children.Add(Label(w.Name,12,Text,FontWeights.Medium));
                var entry=Item(w.Name,()=>{if(w.Id==Work.Id)return;state.ActiveWorkspace=w.Id;BuildSidebar();_ = SelectTab(Active);QueueSave();});entry.Header=header;menu.Items.Add(entry);
            }
            menu.Items.Add(AshVisuals.Divider());menu.Items.Add(Item("Customize space",()=>NextMenu(()=>CustomizeWorkspace(Work))));menu.Items.Add(Item("Create space",()=>NextMenu(CreateWorkspace)));OpenMenu(menu,workspaceButton);
        };
        workspaceButton.ContextMenu=Menu(new MenuEntry("Customize space",()=>CustomizeWorkspace(Work)));bottom.Children.Add(workspaceButton);
        var addWorkspace=new DockPanel();var wp=Glyph("plus",Accent,15);wp.Margin=new Thickness(4,0,10,0);DockPanel.SetDock(wp,Dock.Left);addWorkspace.Children.Add(wp);addWorkspace.Children.Add(Label("Create space",11.5,Muted,FontWeights.Medium));bottom.Children.Add(CardButton(addWorkspace,Subtle,38,CreateWorkspace));Grid.SetRow(bottom,2);side.Children.Add(bottom);RenderTabs();
    }
    void RenderTabs()
    {
        tabList.Children.Clear();
        int groupIndex=0;
        foreach(var group in Work.Groups)
        {
            var dock=new DockPanel();
            var count=Label(Work.Tabs.Count(t=>t.GroupId==group.Id).ToString(),10,Dim,FontWeights.Normal);DockPanel.SetDock(count,Dock.Right);dock.Children.Add(count);
            var arrow=Glyph(group.Collapsed?"right":"chevron",Muted,12);DockPanel.SetDock(arrow,Dock.Left);dock.Children.Add(arrow);
            var groupColor=AppearanceCatalog.GroupColor(group.Color,groupIndex);
            var dot=new Grid{Width=15,Margin=new Thickness(2,0,4,0),VerticalAlignment=VerticalAlignment.Center};dot.Children.Add(AppearanceBadge(group.Icon,groupColor,group.Icon=="dot"?9:15,11));DockPanel.SetDock(dot,Dock.Left);dock.Children.Add(dot);
            dock.Children.Add(Label(group.Name,11.7,B("#dce0e9"),FontWeights.SemiBold));
            var head=CardButton(dock,Brushes.Transparent,25,()=>{group.Collapsed=!group.Collapsed;RenderTabs();QueueSave();});head.Margin=new Thickness(0,groupIndex++==0?4:6,0,0);head.Padding=new Thickness(2,0,5,0);head.ToolTip="Click to collapse or expand • Right-click to customize";
            head.ContextMenu=Menu(new("Customize group",()=>CustomizeGroup(group)),new("Ungroup tabs",()=>{foreach(var t in Work.Tabs.Where(t=>t.GroupId==group.Id))t.GroupId=null;Work.Groups.Remove(group);RenderTabs();QueueSave();}));tabList.Children.Add(head);
            if(!group.Collapsed)foreach(var t in Work.Tabs.Where(t=>t.GroupId==group.Id))AddRow(t,true);
        }
        if(Work.Tabs.Any(t=>t.GroupId==null))
        {
            var heading=Label("UNGROUPED",10,Dim,FontWeights.SemiBold);heading.Margin=new Thickness(3,Work.Groups.Count>0?20:4,0,9);tabList.Children.Add(heading);
            foreach(var t in Work.Tabs.Where(t=>t.GroupId==null))AddRow(t,false);
        }
        var addRow=new DockPanel();var shortcut=Label("CTRL+T",9,Dim,FontWeights.Medium);DockPanel.SetDock(shortcut,Dock.Right);addRow.Children.Add(shortcut);
        var plus=Glyph("plus",Muted,13);plus.Margin=new Thickness(2,0,10,0);DockPanel.SetDock(plus,Dock.Left);addRow.Children.Add(plus);addRow.Children.Add(Label("New tab",11.5,Muted,FontWeights.Normal));
        var newTabButton=CardButton(addRow,Subtle,32,()=>_ = AddTab());newTabButton.Margin=new Thickness(0,10,0,0);tabList.Children.Add(newTabButton);
        tabCount.Text=state.Workspaces.Sum(w=>w.Tabs.Count).ToString();tabCount.ToolTip=$"{tabCount.Text} open tabs across spaces";
    }
    void AddRow(BrowserTab tab,bool grouped)
    {
        var row=new Border{Height=33,CornerRadius=new CornerRadius(7),Background=tab.Id==Active.Id?Selected:Brushes.Transparent,Margin=new Thickness(grouped?16:0,1,0,1)};
        var g=new Grid();g.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(32)});g.ColumnDefinitions.Add(new ColumnDefinition());g.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(28)});row.Child=g;
        var iconTile=new Border{Width=17,Height=17,CornerRadius=new CornerRadius(4),Background=B("#494b58"),VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center};
        if(favicons.TryGetValue(tab.Id,out var fav)){iconTile.Background=Brushes.Transparent;iconTile.Child=new Image{Source=fav,Width=17,Height=17};}
        else if(string.IsNullOrEmpty(tab.Url))iconTile.Child=Glyph("square",Text,13);
        else iconTile.Child=Label(tab.Title.Length>0?tab.Title[..1].ToUpperInvariant():"?",10,Text,FontWeights.Bold,true);
        g.Children.Add(iconTile);
        var label=Label(tab.Title,11.5,tab.Id==Active.Id?Text:Muted,FontWeights.Normal);Grid.SetColumn(label,1);g.Children.Add(label);
        var x=IconButton("close","Close tab",()=>CloseTab(tab),22,24);x.Content=Glyph("close",Dim,13);Grid.SetColumn(x,2);g.Children.Add(x);
        row.MouseEnter+=(_,_)=>{if(tab.Id!=Active.Id)AshVisuals.FadeBrush(row,Hover);};row.MouseLeave+=(_,_)=>AshVisuals.FadeBrush(row,tab.Id==Active.Id?Selected:Brushes.Transparent);row.MouseLeftButtonDown+=(_,e)=>{if(e.OriginalSource is DependencyObject d&&AncestorButton(d))return;e.Handled=true;_ = SelectTab(tab);};row.ToolTip=tab.Url.Length>0?tab.Url:tab.Title;
        var cm=Menu(new("New tab",()=>_ = AddTab(),"Ctrl+T"),new("New group",()=>CreateGroup(tab)));
        foreach(var group in Work.Groups)cm.Items.Add(Item("Move to "+group.Name,()=>{tab.GroupId=group.Id;group.Collapsed=false;RenderTabs();QueueSave();}));if(tab.GroupId!=null)cm.Items.Add(Item("Remove from group",()=>{tab.GroupId=null;RenderTabs();QueueSave();}));cm.Items.Add(AshVisuals.Divider());cm.Items.Add(Item("Close tab",()=>CloseTab(tab)));row.ContextMenu=cm;tabList.Children.Add(row);
    }
    static Border AppearanceBadge(string icon,string color,double size,double glyphSize)
    {
        var badge=new Border{Width=size,Height=size,CornerRadius=new CornerRadius(size<=10?3:6),Background=(Brush)new BrushConverter().ConvertFromString(color)!,VerticalAlignment=VerticalAlignment.Center};
        var c=(Color)ColorConverter.ConvertFromString(color);
        var foreground=(.2126*c.R+.7152*c.G+.0722*c.B)>150?(Brush)new BrushConverter().ConvertFromString("#25252b")!:(Brush)new BrushConverter().ConvertFromString("#eae8f5")!;
        if(icon!="dot")badge.Child=Glyph(icon,foreground,glyphSize);
        return badge;
    }
    AppearanceDialog Appearance(string title,string name,string color,string icon,bool workspace,string fallbackColor)
       =>new(this,title,name,color,icon,workspace,fallbackColor,Glyph);
    void CustomizeGroup(TabGroup group)
    {
        var dialog=Appearance("Customize group",group.Name,group.Color,group.Icon,false,AppearanceCatalog.GroupColor(group.Color,Work.Groups.IndexOf(group)));
        if(dialog.ShowDialog()!=true)return;
        group.Name=dialog.ResultName;group.Color=dialog.ResultColor;group.Icon=dialog.ResultIcon;RenderTabs();QueueSave();
    }
    void CreateGroup(BrowserTab tab)
    {
        var dialog=Appearance("Create tab group","Group","","dot",false,AppearanceCatalog.GroupColor("",Work.Groups.Count));
        if(dialog.ShowDialog()!=true)return;
        var group=new TabGroup{Name=dialog.ResultName,Color=dialog.ResultColor,Icon=dialog.ResultIcon};Work.Groups.Add(group);tab.GroupId=group.Id;RenderTabs();QueueSave();
    }
    void CustomizeWorkspace(Workspace workspace)
    {
        var dialog=Appearance("Customize space",workspace.Name,workspace.Color,workspace.Icon,true,"#61538b");
        if(dialog.ShowDialog()!=true)return;
        workspace.Name=dialog.ResultName;workspace.Color=dialog.ResultColor;workspace.Icon=dialog.ResultIcon;BuildSidebar();QueueSave();
    }
    void CreateWorkspace()
    {
        var dialog=Appearance("Create space","Space","#61538b","briefcase",true,"#61538b");
        if(dialog.ShowDialog()!=true)return;
        var w=new Workspace{Name=dialog.ResultName,Color=dialog.ResultColor,Icon=dialog.ResultIcon};w.ActiveTab=w.Tabs[0].Id;state.Workspaces.Add(w);state.ActiveWorkspace=w.Id;BuildSidebar();_ = SelectTab(Active);QueueSave();
    }
    async Task AddTab(string? url=null){var tab=new BrowserTab{Url=url??"",Title=url==null?"New tab":"Loading…"};Work.Tabs.Add(tab);await SelectTab(tab);if(url==null){address.Focus();address.SelectAll();}}
    void CloseTab(BrowserTab tab){var w=Work;var idx=w.Tabs.IndexOf(tab);if(idx<0)return;bool wasActive=w.ActiveTab==tab.Id;w.Tabs.RemoveAt(idx);if(views.Remove(tab.Id,out var v)){pageViews.Children.Remove(v);v.Dispose();}favicons.Remove(tab.Id);secureNavigations.Remove(tab.Id);errors.Remove(tab.Id);if(w.Tabs.Count==0)w.Tabs.Add(new());if(wasActive){w.ActiveTab=w.Tabs[Math.Min(idx,w.Tabs.Count-1)].Id;_ = SelectTab(Active);}else{RenderTabs();QueueSave();}}
    async Task SelectTab(BrowserTab tab){if(closing||!Work.Tabs.Contains(tab))return;DismissMenu();Work.ActiveTab=tab.Id;foreach(var pair in views)pair.Value.Visibility=pair.Key==tab.Id?Visibility.Visible:Visibility.Collapsed;RefreshChrome(true);QueueSave();if(Address.IsWeb(tab.Url))await EnsureView(tab);}
    async Task EnsureView(BrowserTab tab)
    {
        if(initializing.TryGetValue(tab.Id,out var ongoing)){await ongoing;return;}if(views.ContainsKey(tab.Id))return;
        var task=CreateView(tab);initializing[tab.Id]=task;try{await task;}finally{initializing.Remove(tab.Id);}
    }
    bool Exists(BrowserTab tab)=>!closing&&state.Workspaces.Any(w=>w.Tabs.Contains(tab));
    async Task CreateView(BrowserTab tab)
    {
        WebView2CompositionControl? view=null;
        try
        {
            environmentTask??=CoreWebView2Environment.CreateAsync(userDataFolder:Path.Combine(directory,"WebView2"));environment=await environmentTask;
            if(!Exists(tab))return;
            view=new WebView2CompositionControl{Visibility=Active.Id==tab.Id?Visibility.Visible:Visibility.Collapsed};views[tab.Id]=view;pageViews.Children.Add(view);
            await view.EnsureCoreWebView2Async(environment);if(!Exists(tab)||!views.ContainsKey(tab.Id))return;
            var core=view.CoreWebView2;core.Settings.AreHostObjectsAllowed=false;core.Settings.IsWebMessageEnabled=false;
            core.DownloadStarting+=(_,e)=>{e.Handled=true;downloads.Insert(0,e.DownloadOperation);e.DownloadOperation.StateChanged+=(_,_)=>Dispatcher.BeginInvoke(new Action(RefreshDownloadBadge));RefreshDownloadBadge();};
            core.NavigationStarting+=(_,e)=>{if(!Address.IsWeb(e.Uri)){e.Cancel=true;return;}secureNavigations.Remove(tab.Id);favicons.Remove(tab.Id);tab.Url=e.Uri;tab.Title="Loading…";if(Active.Id==tab.Id)RefreshChrome(false);else RenderTabs();QueueSave();};
            core.SourceChanged+=(_,_)=>{if(Address.IsWeb(core.Source)){tab.Url=core.Source;if(Active.Id==tab.Id)RefreshAddress();QueueSave();}};
            core.DocumentTitleChanged+=(_,_)=>{tab.Title=string.IsNullOrWhiteSpace(core.DocumentTitle)?tab.Url:core.DocumentTitle;RenderTabs();if(Active.Id==tab.Id)RefreshTitle();QueueSave();};
            core.HistoryChanged+=(_,_)=>{if(Active.Id==tab.Id)RefreshNavigation();};
            core.NavigationCompleted+=(_,e)=>{if(Address.IsWeb(core.Source))tab.Url=core.Source;if(!e.IsSuccess&&e.WebErrorStatus!=CoreWebView2WebErrorStatus.OperationCanceled){tab.Title="Page unavailable";}else if(e.IsSuccess){if(Uri.TryCreate(core.Source,UriKind.Absolute,out var uri)&&uri.Scheme=="https")secureNavigations.Add(tab.Id);else secureNavigations.Remove(tab.Id);tab.Title=string.IsNullOrWhiteSpace(core.DocumentTitle)?tab.Url:core.DocumentTitle;errors.Remove(tab.Id);}if(Active.Id==tab.Id)RefreshChrome(false);else RenderTabs();QueueSave();};
            core.FaviconChanged+=async(_,_)=>{try{using var stream=await core.GetFaviconAsync(CoreWebView2FaviconImageFormat.Png);if(stream==null||!Exists(tab))return;var bitmap=new BitmapImage();bitmap.BeginInit();bitmap.CacheOption=BitmapCacheOption.OnLoad;bitmap.StreamSource=stream;bitmap.EndInit();bitmap.Freeze();favicons[tab.Id]=bitmap;RenderTabs();if(Active.Id==tab.Id)RefreshTitle();}catch{}};
            core.NewWindowRequested+=(_,e)=>{e.Handled=true;if(e.IsUserInitiated&&Address.IsWeb(e.Uri)){var target=e.Uri;Dispatcher.BeginInvoke(new Action(()=>{if(!closing&&Active.Id==tab.Id)_ = AddTab(target);}));}};
            // Deny privileged site requests by default; no blind host access, permissions or custom scheme handling.
            core.PermissionRequested+=(_,e)=>{e.SavesInProfile=false;e.State=CoreWebView2PermissionState.Deny;};
            core.LaunchingExternalUriScheme+=(_,e)=>e.Cancel=true;
            core.ProcessFailed+=(_,_)=>{
                if(!Exists(tab))return;
                Dispatcher.BeginInvoke(new Action(()=>{
                    if(!Exists(tab)||!views.TryGetValue(tab.Id,out var current)||current!=view)return;
                    secureNavigations.Remove(tab.Id);errors[tab.Id]="The webpage process stopped. Select Try again to reload it.";
                    if(Active.Id==tab.Id)RefreshChrome(false);
                }));
            };
            if(Address.IsWeb(tab.Url))core.Navigate(tab.Url);if(Active.Id==tab.Id)RefreshChrome(false);
        }
        catch(Exception ex){if(!Exists(tab))return;if(view!=null){views.Remove(tab.Id);pageViews.Children.Remove(view);view.Dispose();}environmentTask=null;errors[tab.Id]="Unable to start the browser engine. Check that Microsoft Edge WebView2 Runtime is installed.\n\n"+ex.Message;if(Active.Id==tab.Id)RefreshChrome(false);}
    }
    void ReloadActive()
    {
        if(errors.ContainsKey(Active.Id)){_ = Retry();return;}
        if(Core!=null)Core.Reload();
    }
    async Task Retry()
    {
        var tab=Active;
        if(!errors.Remove(tab.Id))return; // Repeated clicks must not dispose a new view.
        if(initializing.TryGetValue(tab.Id,out var ongoing))await ongoing;
        if(!Exists(tab))return;
        if(views.Remove(tab.Id,out var v)){pageViews.Children.Remove(v);v.Dispose();}
        environmentTask=null;
        favicons.Remove(tab.Id);
        if(Active.Id==tab.Id)RefreshChrome(false);
        await EnsureView(tab);
    }
    async Task NavigateInput(string input){var url=Address.Interpret(input);if(url==null){if(!string.IsNullOrWhiteSpace(input))MessageBox.Show(this,"Ash supports HTTP and HTTPS web addresses. Other URL schemes are blocked.","Ash");return;}var tab=Active;secureNavigations.Remove(tab.Id);tab.Url=url;tab.Title="Loading…";errors.Remove(tab.Id);Keyboard.ClearFocus();RefreshChrome(true);var prior=views.TryGetValue(tab.Id,out var v)&&v.CoreWebView2!=null;await EnsureView(tab);if(prior&&views.TryGetValue(tab.Id,out var existing)&&existing.CoreWebView2!=null)existing.CoreWebView2.Navigate(url);if(Active.Id==tab.Id)ActiveView?.Focus();QueueSave();}
    void RefreshAddress(bool force=false)
    {
        if(force||!address.IsKeyboardFocusWithin)address.Text=Active.Url;
        address.ToolTip=Active.Url.Length>0?Active.Url:"Enter full web address or search";
        bool editing=address.IsKeyboardFocusWithin;
        address.Foreground=editing?Text:Brushes.Transparent;
        addressDisplay.Visibility=editing?Visibility.Collapsed:Visibility.Visible;
        addressDisplay.Inlines.Clear();
        if(Uri.TryCreate(Active.Url,UriKind.Absolute,out var uri)&&Address.IsWeb(Active.Url))
        {
            var secure=uri.Scheme=="https"&&secureNavigations.Contains(Active.Id)&&!errors.ContainsKey(Active.Id);
            addressGlyph.Content=Glyph(secure?"lock":"globe",secure?B("#80c3a2"):Dim,14);
            // Keep the full actual origin visible, including port and scheme for HTTP.
            string origin=(uri.Scheme=="https"?"":uri.Scheme+"://")+uri.Authority;
            addressDisplay.Inlines.Add(new System.Windows.Documents.Run(origin){Foreground=B("#e2e5ed"),FontWeight=FontWeights.Medium});
            var suffix=uri.PathAndQuery+uri.Fragment;
            if(suffix!="/")addressDisplay.Inlines.Add(new System.Windows.Documents.Run("   "+suffix){Foreground=B("#9296a4")});
        }
        else
        {
            addressGlyph.Content=Glyph("search",B("#a7aab6"),14);
            addressDisplay.Inlines.Add(new System.Windows.Documents.Run("Search or enter address"){Foreground=B("#b5b8c6")});
        }
    }
    void RefreshTitle(){pageTitle.Text=Active.Title;pageTitle.ToolTip=Active.Title;titleIcon.Source=favicons.GetValueOrDefault(Active.Id);titleIcon.Visibility=titleIcon.Source==null?Visibility.Collapsed:Visibility.Visible;}
    void RefreshNavigation(){back.IsEnabled=Core?.CanGoBack==true;forward.IsEnabled=Core?.CanGoForward==true;reload.IsEnabled=Core!=null||errors.ContainsKey(Active.Id);star.IsEnabled=Address.IsWeb(Active.Url);star.Background=state.Bookmarks.Any(b=>b.Url==Active.Url)?Selected:Brushes.Transparent;}
    void RefreshChrome(bool force){bool blank=string.IsNullOrEmpty(Active.Url);bool enteringBlank=blank&&newTab.Visibility!=Visibility.Visible;newTab.Visibility=blank?Visibility.Visible:Visibility.Collapsed;shelf.Visibility=blank?Visibility.Visible:Visibility.Collapsed;if(enteringBlank){AshVisuals.Appear(newTab,0);AshVisuals.Appear(shelf,6);}error.Visibility=errors.TryGetValue(Active.Id,out var message)?Visibility.Visible:Visibility.Collapsed;errorText.Text=message??"";RefreshAddress(force);RefreshTitle();RefreshNavigation();RenderTabs();}
    void ToggleBookmark(){if(!Address.IsWeb(Active.Url))return;var found=state.Bookmarks.FirstOrDefault(b=>b.Url==Active.Url);if(found==null)state.Bookmarks.Add(new(){Title=Active.Title,Url=Active.Url});else state.Bookmarks.Remove(found);RefreshNavigation();QueueSave();}
    record MenuEntry(string Label,Action Action,string? Shortcut=null);
    static MenuItem Item(string label,Action action,string? shortcut=null){var item=new MenuItem{Header=Label(label,12,Text,FontWeights.Normal),Foreground=Text,InputGestureText=shortcut?.ToUpperInvariant()??""};System.Windows.Automation.AutomationProperties.SetName(item,label);item.Click+=(_,_)=>action();return item;}
    static ContextMenu Menu(params MenuEntry[] entries){var m=AshVisuals.Menu();foreach(var entry in entries)m.Items.Add(Item(entry.Label,entry.Action,entry.Shortcut));return m;}
    void DismissMenu(){if(openMenu!=null)openMenu.IsOpen=false;openMenu=null;openMenuAnchor=null;}
    void OpenMenu(ContextMenu m,FrameworkElement anchor,bool above=true)
    {
        DismissMenu();openMenu=m;openMenuAnchor=anchor;m.Closed+=(_,_)=>{if(ReferenceEquals(openMenu,m)){openMenu=null;openMenuAnchor=null;}};AshVisuals.Open(m,anchor,above,IsInside(anchor,toolbar)?18:IsInside(anchor,shelf)?16:12);
    }
    static void MenuHeading(ContextMenu menu,string title,string? subtitle=null)
    {
        var header=new StackPanel{Margin=new Thickness(0,2,0,2)};header.Children.Add(Label(title,14,Text,FontWeights.SemiBold));if(subtitle!=null){var detail=Label(subtitle,11,Muted,FontWeights.Normal);detail.TextWrapping=TextWrapping.Wrap;detail.MaxWidth=290;detail.Margin=new Thickness(0,5,0,0);header.Children.Add(detail);}menu.Items.Add(new MenuItem{Header=header,IsEnabled=false,Padding=new Thickness(10,6,10,8)});menu.Items.Add(AshVisuals.Divider());
    }
    void NextMenu(Action action)=>Dispatcher.BeginInvoke(action,DispatcherPriority.Input);
    void ShowMainMenu(Button anchor)
    {
        var m=Menu(new("New tab",()=>_ = AddTab(),"Ctrl+T"),new("Toggle sidebar",()=>SetSidebar(!state.SidebarOpen),"Ctrl+B"),new("Create space",CreateWorkspace));
        if(Address.IsWeb(Active.Url))m.Items.Add(Item("Add current page to shortcuts",()=>{state.Shortcuts.Add(new(){Title=Active.Title,Url=Active.Url});RenderShortcuts();QueueSave();}));
        m.Items.Add(Item("Bookmarks",()=>NextMenu(()=>{var book=Menu();MenuHeading(book,"Bookmarks");foreach(var s in state.Bookmarks)book.Items.Add(Item(s.Title,()=>_ = AddTab(s.Url)));if(state.Bookmarks.Count==0)book.Items.Add(new MenuItem{Header="No bookmarks yet",IsEnabled=false});OpenMenu(book,anchor);})));
        m.Items.Add(AshVisuals.Divider());m.Items.Add(Item("Check for updates",()=>NextMenu(ShowUpdates)));m.Items.Add(Item("Change appearance",()=>NextMenu(ShowAppearance)));m.Items.Add(Item("About Ash Browser",()=>NextMenu(()=>new AboutWindow(this).ShowDialog())));OpenMenu(m,anchor);
    }
    void ShowUpdates()
    {
        var current=typeof(MainWindow).Assembly.GetName().Version!;
        var dialog=new UpdateWindow(this,directory,new Version(current.Major,current.Minor,current.Build));
        if(dialog.ShowDialog()==true)Close();
    }
    void ApplyWallpaper()
    {
        var wallpaper=WallpaperFiles.Load(directory,state.Appearance.Wallpaper);
        newTab.Background=wallpaper!=null?new ImageBrush(wallpaper){Stretch=Stretch.UniformToFill}:state.Appearance.Theme=="Glass"?
            new LinearGradientBrush((Color)ColorConverter.ConvertFromString(BrowserPalette.Mix("#151923",state.Appearance.Tint,.12)),(Color)ColorConverter.ConvertFromString(BrowserPalette.Mix("#303e51",state.Appearance.Tint,.30)),38):Page;
        greetingSurface.Background=wallpaper==null?Brushes.Transparent:B("#212328");
        greetingSurface.Opacity=1;
    }
    void ApplyGlassTreatment()
    {
        bool glass=state.Appearance.Theme=="Glass";
        toolbar.BorderThickness=glass?new Thickness(1):new Thickness(0);
        toolbar.BorderBrush=glass?new SolidColorBrush((Color)ColorConverter.ConvertFromString("#656d7486")):Brushes.Transparent;
        toolbar.Padding=glass?new Thickness(6,5,6,5):new Thickness(7,6,7,6);
        shelf.BorderThickness=glass?new Thickness(1):new Thickness(0);
        shelf.BorderBrush=toolbar.BorderBrush;shelf.Padding=new Thickness(0,glass?13:14,0,0);
    }
    void ShowAppearance()
    {
        var dialog=new BrowserAppearanceWindow(this,directory,state.Appearance);
        if(dialog.ShowDialog()!=true)return;
        state.Appearance=dialog.Result;AshTheme.Apply(state.Appearance);
        ApplyWallpaper();ApplyGlassTreatment();BuildSidebar();SetSidebar(state.SidebarOpen);RenderShortcuts();RefreshChrome(true);Save();
    }
    void ShowExtensions(Button anchor)
    {
        var m=Menu();MenuHeading(m,"Extensions","Your browser extensions will appear here.");
        m.Items.Add(new MenuItem{Header=new TextBlock{Text="Extension installation is not available in this developer preview.",TextWrapping=TextWrapping.Wrap,MaxWidth=274,Foreground=Muted},IsEnabled=false});OpenMenu(m,anchor);
    }
    void RefreshDownloadBadge()
    {
        if(closing)return;int active=downloads.Count(d=>d.State==CoreWebView2DownloadState.InProgress);downloadBadge.Visibility=active==0?Visibility.Collapsed:Visibility.Visible;downloadCount.Text=active>9?"9+":active.ToString();
    }
    static string DownloadStatus(CoreWebView2DownloadOperation d)=>d.State switch
    {
        CoreWebView2DownloadState.Completed=>"Completed",
        CoreWebView2DownloadState.Interrupted=>"Interrupted",
        _=>d.TotalBytesToReceive is ulong total&&total>0?$"{Math.Clamp(d.BytesReceived*100d/total,0,100):0}% • Downloading":$"{d.BytesReceived/1024d:0} KB • Downloading"
    };
    void ShowDownloads(Button anchor)
    {
        var m=Menu();MenuHeading(m,"Downloads","This session");
        if(downloads.Count==0)m.Items.Add(new MenuItem{Header="No downloads yet",IsEnabled=false});
        var refresh=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(350)};
        var rows=new List<(CoreWebView2DownloadOperation Operation,TextBlock Status,MenuItem Cancel)>();
        foreach(var d in downloads)
        {
            if(rows.Count>0)m.Items.Add(AshVisuals.Divider());
            var panel=new StackPanel();var name=Label(Path.GetFileName(d.ResultFilePath),12,Text,FontWeights.Medium);name.MaxWidth=278;panel.Children.Add(name);
            var status=Label(DownloadStatus(d),10,Muted,FontWeights.Normal);status.Margin=new Thickness(0,4,0,0);panel.Children.Add(status);
            m.Items.Add(new MenuItem{Header=panel,IsEnabled=false,ToolTip=d.ResultFilePath});
            var cancel=Item("Cancel download",()=>{if(d.State==CoreWebView2DownloadState.InProgress)d.Cancel();});cancel.Visibility=d.State==CoreWebView2DownloadState.InProgress?Visibility.Visible:Visibility.Collapsed;m.Items.Add(cancel);rows.Add((d,status,cancel));
        }
        refresh.Tick+=(_,_)=>{foreach(var r in rows){r.Status.Text=DownloadStatus(r.Operation);r.Cancel.Visibility=r.Operation.State==CoreWebView2DownloadState.InProgress?Visibility.Visible:Visibility.Collapsed;}};
        m.Closed+=(_,_)=>refresh.Stop();m.Opened+=(_,_)=>refresh.Start();OpenMenu(m,anchor);
    }
    void RenderShortcuts(bool force=true)
    {
        var layout=ShortcutDockLayout.Calculate(state.Shortcuts.Count,toolbar.Width);
        if(!force&&lastDockLayout==layout)return;
        if(openMenuAnchor!=null&&IsInside(openMenuAnchor,shortcuts))DismissMenu();lastDockLayout=layout;shelf.Width=layout.Width;shortcuts.Children.Clear();
        foreach(var s in state.Shortcuts.Take(layout.VisibleCount))shortcuts.Children.Add(ShortcutTile(s));
        var add=IconButton("plus","Add shortcut or folder",()=>{},46,42);add.Template=TileSkin;add.Background=B("#373a42");add.Content=Glyph("plus",B("#daddf0"),22);add.Click+=(_,_)=>OpenMenu(Menu(new("Add website",()=>AddShortcut(null)),new("Create shortcut folder",()=>{var name=Prompt("Shortcut folder","Folder name");if(string.IsNullOrWhiteSpace(name))return;state.Shortcuts.Add(new(){Title=name.Trim(),Children=[]});RenderShortcuts();QueueSave();})),add);shortcuts.Children.Add(add);
        if(layout.Overflow)
        {
            var more=IconButton("menu","More shortcuts",()=>{},46,42);more.Template=TileSkin;more.Background=Hover;more.Content=Glyph("menu",Text,23);
            more.Click+=(_,_)=>{var menu=Menu();MenuHeading(menu,"More shortcuts");foreach(var s in state.Shortcuts.Skip(layout.VisibleCount)){var item=Item(s.Title+(s.Children!=null?"   ›":""),()=>{if(s.Children!=null)NextMenu(()=>ShowFolder(s,more));else _ = NavigateInput(s.Url);});menu.Items.Add(item);}menu.Items.Add(AshVisuals.Divider());menu.Items.Add(Item("Manage hidden shortcuts",()=>NextMenu(()=>{var manage=Menu();MenuHeading(manage,"Manage shortcuts");foreach(var s in state.Shortcuts.Skip(layout.VisibleCount))manage.Items.Add(Item(s.Title,()=>NextMenu(()=>OpenMenu(ShortcutMenu(s),more))));OpenMenu(manage,more);})));OpenMenu(menu,more);};shortcuts.Children.Add(more);
        }
        for(int i=0;i<shortcuts.Children.Count;i++)if(shortcuts.Children[i] is FrameworkElement tile)tile.Margin=new Thickness(i==0?0:ShortcutDockLayout.Gap,0,0,0);
    }
    void ShowFolder(Shortcut folder,FrameworkElement anchor)
    {
        var menu=Menu();MenuHeading(menu,folder.Title);
        foreach(var site in folder.Children!)menu.Items.Add(Item(site.Title,()=>_ = NavigateInput(site.Url)));
        if(folder.Children.Count==0)menu.Items.Add(new MenuItem{Header="No shortcuts in this folder",IsEnabled=false});
        menu.Items.Add(AshVisuals.Divider());menu.Items.Add(Item("Add site",()=>AddShortcut(folder)));OpenMenu(menu,anchor);
    }
    ContextMenu ShortcutMenu(Shortcut s)
    {
        var cm=Menu(new MenuEntry("Remove shortcut",()=>{state.Shortcuts.Remove(s);RenderShortcuts();QueueSave();}));
        if(s.Children==null)foreach(var folder in state.Shortcuts.Where(x=>x.Children!=null).ToList())cm.Items.Add(Item("Move to "+folder.Title,()=>{folder.Children!.Add(s);state.Shortcuts.Remove(s);RenderShortcuts();QueueSave();}));
        return cm;
    }
    Button ShortcutTile(Shortcut s)
    {
        var button=new Button{Width=46,Height=42,HorizontalContentAlignment=HorizontalAlignment.Center,Background=Hover,Template=TileSkin,ToolTip=s.Title,Foreground=Text,Cursor=Cursors.Hand};
        System.Windows.Automation.AutomationProperties.SetName(button,s.Title);
        if(s.Children!=null)
        {
            var mini=new UniformGrid{Columns=2,Rows=2,Width=24,Height=24};var tileColors=new[]{"#d7ac6b","#7eaa8c","#9fa8c7","#d495a0"};
            for(int i=0;i<4;i++){var c=s.Children.ElementAtOrDefault(i);mini.Children.Add(new Border{Background=B(c==null?"#565965":tileColors[i]),CornerRadius=new CornerRadius(2.8),Margin=new Thickness(1),Child=c==null?null:Label(c.Title.Length>0?c.Title[..1].ToUpperInvariant():"?",6,B("#25252b"),FontWeights.Bold,true)});}
            button.Content=mini;button.Click+=(_,_)=>ShowFolder(s,button);
        }
        else
        {
            button.Content=s.Title switch{"YouTube"=>Glyph("play",B("#ff7779"),24),"Gmail"=>Glyph("mail",B("#8cb9ef"),22),"Calendar"=>Glyph("calendar",B("#a2d2aa"),22),"GitHub"=>Label("⌘",19,B("#d4c7fc"),FontWeights.Bold,true),_=>Label(s.Title.Length>0?s.Title[..1].ToUpperInvariant():"?",19,s.Title=="Google"?B("#e7c579"):s.Title=="GitHub"?B("#d4c7fc"):Text,FontWeights.Bold,true)};button.Click+=(_,_)=>_ = NavigateInput(s.Url);
        }
        button.ContextMenuOpening+=(_,e)=>{e.Handled=true;OpenMenu(ShortcutMenu(s),button);};button.ContextMenu=ShortcutMenu(s);return button;
    }
    void AddShortcut(Shortcut? folder){var name=Prompt("Add shortcut","Name");if(string.IsNullOrWhiteSpace(name))return;var url=Prompt("Add shortcut","Web address","https://");if(url==null)return;if(!Address.IsWeb(url)){MessageBox.Show(this,"Enter a complete HTTP or HTTPS address.","Ash");return;}(folder?.Children??state.Shortcuts).Add(new(){Title=name.Trim(),Url=new Uri(url).AbsoluteUri});RenderShortcuts();QueueSave();}
    string? Prompt(string title,string label,string initial="") {var w=new Window{Title=title,Owner=this,WindowStartupLocation=WindowStartupLocation.CenterOwner,Width=372,Height=194,FontFamily=FontFamily,ResizeMode=ResizeMode.NoResize,Background=Chrome,Foreground=Text,Icon=appIcon,ShowInTaskbar=false};var stack=new StackPanel{Margin=new Thickness(20)};stack.Children.Add(Label(label,12,Muted,FontWeights.Medium));var field=new TextBox{Text=initial,Background=Hover,Foreground=Text,BorderThickness=new Thickness(0),Margin=new Thickness(0,10,0,13),Padding=new Thickness(8),Height=32};stack.Children.Add(field);var buttons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};var cancel=ActionButton("Cancel",()=>w.DialogResult=false);cancel.Width=95;cancel.IsCancel=true;var ok=ActionButton("Save",()=>w.DialogResult=true,new Thickness(8,0,0,0));ok.Width=95;ok.IsDefault=true;buttons.Children.Add(cancel);buttons.Children.Add(ok);stack.Children.Add(buttons);w.Content=stack;w.Loaded+=(_,_)=>{field.Focus();field.SelectAll();};return w.ShowDialog()==true?field.Text:null;}
    void Keys(object sender,KeyEventArgs e){var k=e.Key==Key.System?e.SystemKey:e.Key;var ctrl=Keyboard.Modifiers.HasFlag(ModifierKeys.Control);var alt=Keyboard.Modifiers.HasFlag(ModifierKeys.Alt);if(ctrl&&k==Key.L){address.Focus();address.SelectAll();}else if(ctrl&&k==Key.T)_ = AddTab();else if(ctrl&&k==Key.W)CloseTab(Active);else if(ctrl&&k==Key.B)SetSidebar(!state.SidebarOpen);else if((ctrl&&k==Key.R)||k==Key.F5)ReloadActive();else if(alt&&k==Key.Left){if(Core?.CanGoBack==true)Core.GoBack();}else if(alt&&k==Key.Right){if(Core?.CanGoForward==true)Core.GoForward();}else if(ctrl&&k==Key.Tab){var index=Work.Tabs.IndexOf(Active);var step=Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)?-1:1;_ = SelectTab(Work.Tabs[(index+step+Work.Tabs.Count)%Work.Tabs.Count]);}else return;e.Handled=true;}
}
