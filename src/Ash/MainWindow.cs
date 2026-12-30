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
public sealed partial class MainWindow : Window
{
    static Brush B(string hex) => AshTheme.Paint(hex);
    static readonly Brush Chrome=B("#212328"), Page=B("#232730"), Bar=B("#27292e"), Shelf=B("#30333a"), Hover=B("#3b3e46"), Selected=B("#393646"), Text=B("#efeff5"), Muted=B("#bbbeca"), Dim=B("#9396a5"), AddressSurface=B("#17191f"), Card=B("#30323a"), Subtle=B("#2b2d35"), Accent=B("#b0a0ff");
    static readonly Dictionary<string,string> Symbols = new(){
        ["pin"]="M8 3H16L15 8L19 12H5L9 8Z M12 12V21", ["window"]="M3 4H21V20H3Z M3 9H21 M6 6.5H7", ["private"]="M3 14H21 M6 14L8 6H16L18 14 M4 17A3 3 0 1 0 10 17A3 3 0 1 0 4 17 M14 17A3 3 0 1 0 20 17A3 3 0 1 0 14 17 M10 17H14", ["history"]="M3 11A9 9 0 1 1 5 18 M3 5V11H9 M12 7V12L15 14", ["key"]="M14 8A5 5 0 1 0 4 8A5 5 0 1 0 14 8 M12 12L21 21 M17 17L20 14", ["info"]="M12 3A9 9 0 1 0 12 21A9 9 0 1 0 12 3 M12 10V17 M12 7L12.1 7",
        ["sidebar"]="M3 4H21V20H3Z M9 4V20", ["back"]="M14 6L8 12L14 18", ["forward"]="M10 6L16 12L10 18", ["reload"]="M20 5v5h-5M20 10a8 8 0 1 0-.9 8", ["star"]="m12 3 2.8 5.8 6.4.9-4.6 4.5 1.1 6.4-5.7-3-5.7 3 1.1-6.4-4.6-4.5 6.4-.9z", ["extensions"]="M4 7H8V5A2.5 2.5 0 0 1 13 5V7H17V11H19A2.5 2.5 0 0 1 19 16H17V20H13V18A2.5 2.5 0 0 0 8 18V20H4V15H6A2 2 0 1 0 6 11H4Z", ["download"]="M12 3v12m-5-5 5 5 5-5M4 16v4a1 1 0 0 0 1 1h14a1 1 0 0 0 1-1v-4", ["menu"]="M4 12H6 M11 12H13 M18 12H20", ["search"]="M16.5 10.5A6 6 0 1 1 4.5 10.5A6 6 0 1 1 16.5 10.5 M15 15L21 21", ["briefcase"]="M3 7H21V20H3Z M8 7V4H16V7 M3 12H21", ["mail"]="M3 5H21V19H3Z M3 5L12 12L21 5", ["calendar"]="M4 5H20V21H4Z M8 3V7 M16 3V7 M4 10H20 M8 14H10", ["play"]="M8 4L20 12L8 20Z", ["square"]="M6 6H18V18H6Z",["newtab"]="M12 3A9 9 0 1 1 12 21A9 9 0 1 1 12 3 M15.8 8.2L13.3 13.3L8.2 15.8L10.7 10.7Z", ["lock"]="M5.5 10H18.5V21H5.5Z M8 10V7A4 4 0 0 1 16 7V10 M12 14V17", ["plus"]="M12 5V19 M5 12H19", ["close"]="M6 6L18 18 M18 6L6 18", ["min"]="M5 12H19", ["max"]="M5 5H19V19H5Z", ["restore"]="M8 5H19V16 M5 8H16V19H5Z", ["chevron"]="M7 9L12 14L17 9", ["right"]="M9 6L15 12L9 18", ["folder"]="M3 6a2 2 0 0 1 2-2h5l2 3h7a2 2 0 0 1 2 2v9a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2Z", ["home"]="M3 11L12 3 21 11M5 10V21H19V10M9 21V15H15V21", ["code"]="M8 7L3 12 8 17M16 7L21 12 16 17M14 4L10 20", ["palette"]="M12 3A9 9 0 1 0 12 21H14A2 2 0 0 0 14 17A2 2 0 0 1 16 15H19A2 2 0 0 0 21 13A9 9 0 0 0 12 3Z M7 10L7.1 10 M11 7L11.1 7 M15 8L15.1 8", ["globe"]="M12 3A9 9 0 1 0 12 21A9 9 0 1 0 12 3 M3 12H21 M12 3C6 7 6 17 12 21 M12 3C18 7 18 17 12 21"};
    readonly string directory; readonly BrowserState state;
    readonly BrowserSession session;readonly bool isPrivate;readonly string webDataDirectory;readonly SiteIcons siteIcons;
    Guid activeWorkspace;bool lockedSpace,sidebarOpen;int viewEpoch;bool initialLoad;
    public bool IsPrivate=>isPrivate;
    internal bool CanAcceptExternalUrl=>!isPrivate&&!lockedSpace&&!closing&&IsEnabled;
    internal void OpenExternalUrl(string url)
    {
        if(!CanAcceptExternalUrl)return;
        if(WindowState==WindowState.Minimized)WindowState=WindowState.Normal;
        Activate();_ = AddTab(url);
    }
    public Guid SpaceId=>activeWorkspace;
    readonly LockWall lockOverlay;readonly Grid chromeRoot=new(),pageBackdrop=new(){ClipToBounds=true};
    readonly Grid titleBar=new(),body=new();readonly Border frame=new();
    readonly Border recoveryBanner=new(){Visibility=Visibility.Collapsed};
    bool recoveryNoticeVisible;
    readonly Border fullscreenHint=new(){Background=Brushes.Black,CornerRadius=new CornerRadius(8),Padding=new Thickness(18,12,18,12),Margin=new Thickness(12),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Top,IsHitTestVisible=false,Visibility=Visibility.Collapsed};
    readonly TextBlock fullscreenHintText=new(){Foreground=Brushes.White,FontSize=13,TextWrapping=TextWrapping.Wrap,MaxWidth=540};
    DispatcherTimer? fullscreenHintTimer;
    Guid? fullscreenTab;bool changingFullscreen;WindowState beforeFullscreen;
    Thickness beforeFullscreenResize,beforeFullscreenGlass;
    long fullscreenGeneration;
    WindowState? restoreAfterFullscreenMinimize;
    readonly FrostedBackdrop shelfFrost,toolbarFrost;
    readonly NavigationActivity navigationActivity=new();readonly ToolbarLoadTrace loadTrace=new();
    readonly StackPanel greeting=new(){VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center};
    readonly Image greetingIcon=new();readonly TextBlock greetingTitle=new(),greetingTagline=new();
    BitmapSource? wallpaper;

    readonly Dictionary<Guid,WebView2CompositionControl> views=new(); readonly Dictionary<Guid,Task> initializing=new();
    // Native popup links belong to a live WebView, never a restored session tab.
    readonly Dictionary<Guid,Guid> popupParents=new();
    readonly HashSet<Guid> pendingPopups=new();
    // One never-navigated, noninteractive child per browsing window. Prepare it
    // while no native popup request is outstanding (not in a renderer deferral).
    BrowserTab? popupSpare;
    CoreWebView2? popupSpareCore;
    Task<CoreWebView2Environment>? popupSpareGeneration;
    bool popupWarmQueued;
    readonly Dictionary<Guid,ImageSource> favicons=new(); readonly HashSet<Guid> secureNavigations=new(); readonly Dictionary<Guid,string> errors=new(); readonly HashSet<Guid> certificateBlocked=new();
    CoreWebView2Environment? environment; Task<CoreWebView2Environment>? environmentTask;
    readonly Grid content=new(), pageViews=new(), side=new(); readonly ColumnDefinition sideColumn=new(){Width=GridLength.Auto};
    readonly Border sideHost=new(){Width=0,ClipToBounds=true};
    readonly StackPanel tabList=new(), shortcuts=new(){Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center};
    readonly TextBlock tabCount=new(), pageTitle=new(), errorHeading=new(), errorText=new(); readonly ContentControl titleIcon=new();
    readonly TextBox address=new(); readonly TextBlock addressDisplay=new(); readonly ContentControl addressGlyph=new(); readonly Border newTab=new(), shelf=new(), error=new(); readonly Border toolbar=new(); readonly Border greetingSurface=new();
    readonly Button back, forward, reload, star, download, maximize, sideToggle;
    readonly Border downloadBadge=new(){Width=13,Height=13,CornerRadius=new CornerRadius(7),Background=B("#7766ed"),BorderThickness=new Thickness(1),BorderBrush=B("#24262c"),HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Top,Margin=new Thickness(0,-2,-3,0),IsHitTestVisible=false,Visibility=Visibility.Collapsed};
    readonly TextBlock downloadCount=Label("",8,Brushes.White,FontWeights.Bold,true);
    readonly DownloadTracker downloads;
    ContextMenu? openMenu; FrameworkElement? openMenuAnchor;
    ShortcutDockLayout? lastDockLayout;
    readonly ShortcutDrag shortcutDrag=new();
    bool closing; bool chromeReady;bool downloadConsentOpen;
    DispatcherTimer? tabRenderTimer;
    Workspace Work => state.Workspaces.First(w=>w.Id==activeWorkspace);
    BrowserTab Active => Work.Tabs.First(t=>t.Id==Work.ActiveTab);
    WebView2CompositionControl? ActiveView => views.GetValueOrDefault(Active.Id);
    CoreWebView2? Core => ActiveView?.CoreWebView2;

    internal MainWindow(BrowserSession session,Guid workspaceId,bool privateMode)
    {
        this.session=session;isPrivate=privateMode;directory=session.Directory;
        state=isPrivate?new BrowserState{Workspaces=[new Workspace{Name="Private"}],Shortcuts=[],Bookmarks=[],PasswordSavingEnabled=false,Appearance=session.State.Appearance.Copy()}:session.State;
        if(isPrivate)state.Normalize();
        downloads=isPrivate?new DownloadTracker(state):session.Downloads;
        activeWorkspace=isPrivate?state.ActiveWorkspace:workspaceId;sidebarOpen=state.SidebarOpen;
        lockedSpace=!isPrivate&&Work.Pin!=null; if(lockedSpace)sidebarOpen=true;
        webDataDirectory=isPrivate?Path.Combine(directory,"PrivateSessions",Guid.NewGuid().ToString("N")):Path.Combine(directory,"WebView2");
        siteIcons=new SiteIcons(directory,!isPrivate);
        siteIcons.SetTheme(state.Appearance.Theme);
        siteIcons.Changed+=origin=>{if(!closing&&!lockedSpace&&SiteIcons.SameOrigin(origin,Active.Url))RefreshTitle();};
        lockOverlay=new LockWall(()=>_ = UnlockCurrent(),()=>WindowState=WindowState.Minimized,ToggleMaximize,Close,ShowLockedSpaceChoices);


        Title=isPrivate?"Ash • Private":"Ash"; Background=Chrome; Foreground=Text; FontFamily=new FontFamily(new Uri("pack://application:,,,/"), "./assets/fonts/#Inter, Segoe UI"); FontSize=12;
        WindowPlacement.ConfigureRestoredBounds(this,1408,868,720,480);WindowStartupLocation=WindowStartupLocation.CenterScreen; WindowStyle=WindowStyle.None; ResizeMode=ResizeMode.CanResize;
        WindowChrome.SetWindowChrome(this,WindowPlacement.CreateChrome(6,WindowFramePolicy.MainWindowRadius));
        SourceInitialized+=(_,_)=>{var hwnd=new WindowInteropHelper(this).Handle; var source=HwndSource.FromHwnd(hwnd); source?.AddHook(WindowMessage); WindowPlacement.ApplyAppearance(hwnd,state.Appearance.Theme=="Light");};
        var outer=new Grid{UseLayoutRounding=true,SnapsToDevicePixels=true};
        var root=chromeRoot;root.RowDefinitions.Add(new RowDefinition{Height=new GridLength(36)});root.RowDefinitions.Add(new RowDefinition());
        outer.Children.Add(root);outer.Children.Add(lockOverlay);outer.Children.Add(recoveryBanner);Content=outer;
        Panel.SetZIndex(recoveryBanner,200);
        lockOverlay.MouseLeftButtonDown+=(_,e)=>{if(e.GetPosition(lockOverlay).Y>=36||e.OriginalSource is DependencyObject d&&AncestorButton(d))return;if(e.ClickCount==2)ToggleMaximize();else try{DragMove();}catch(InvalidOperationException){}};

        titleBar.Background=Chrome;titleBar.Margin=new Thickness(6,0,4,0);
        titleBar.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(122)});titleBar.ColumnDefinitions.Add(new ColumnDefinition());titleBar.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(122)});root.Children.Add(titleBar);
        var titleLeft=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};titleBar.Children.Add(titleLeft);
        titleLeft.Children.Add(new Image{Source=AshBrand.Icon,Width=22,Height=22,Margin=new Thickness(6,0,4,0)});
        sideToggle=IconButton("sidebar","Toggle sidebar (Ctrl+B)",()=>SetSidebar(!sidebarOpen),26,26);AshVisuals.CenterTooltip(sideToggle,"Toggle sidebar (Ctrl+B)",false);titleLeft.Children.Add(sideToggle);
        tabCount.Foreground=Dim;tabCount.FontSize=11.1;tabCount.VerticalAlignment=VerticalAlignment.Center;tabCount.Margin=new Thickness(7,0,0,0);titleLeft.Children.Add(tabCount);
        var titleCenter=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};Grid.SetColumn(titleCenter,1);titleBar.Children.Add(titleCenter);
        RenderOptions.SetBitmapScalingMode(titleIcon,BitmapScalingMode.HighQuality);titleIcon.Width=14;titleIcon.Height=14;titleIcon.Margin=new Thickness(0,0,7,0);titleCenter.Children.Add(titleIcon);pageTitle.TextTrimming=TextTrimming.CharacterEllipsis;pageTitle.MaxWidth=500;pageTitle.Foreground=B("#d5d6de");pageTitle.FontSize=11.4;titleCenter.Children.Add(pageTitle);
        titleBar.MouseLeftButtonDown+=(_,e)=>{if(e.ChangedButton!=MouseButton.Left||e.OriginalSource is DependencyObject d&&AncestorButton(d))return;if(e.ClickCount==2) ToggleMaximize();else try{DragMove();}catch(InvalidOperationException){}};
        var windowButtons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};Grid.SetColumn(windowButtons,2);titleBar.Children.Add(windowButtons);
        windowButtons.Children.Add(IconButton("min","Minimize",()=>WindowState=WindowState.Minimized,33,34));maximize=IconButton("max","Maximize",ToggleMaximize,33,34);windowButtons.Children.Add(maximize);windowButtons.Children.Add(IconButton("close","Close",Close,33,34));
        StateChanged+=(_,_)=>maximize.Content=Glyph(WindowState==WindowState.Maximized?"restore":"max",Text,14);
        body.Margin=new Thickness(WindowFramePolicy.PageInset,0,WindowFramePolicy.PageInset,WindowFramePolicy.PageInset);body.ColumnDefinitions.Add(sideColumn);body.ColumnDefinitions.Add(new ColumnDefinition());Grid.SetRow(body,1);root.Children.Add(body);
        side.Background=Chrome;side.Width=246;side.HorizontalAlignment=HorizontalAlignment.Left;sideHost.Child=side;body.Children.Add(sideHost);Grid.SetColumn(content,1);body.Children.Add(content);content.ClipToBounds=true;content.Background=Page;
        // Clip the actual webpage and every overlay to the available content surface.
        content.SizeChanged+=(_,_)=>UpdateContentClip();
        pageBackdrop.Background=Page;pageBackdrop.Children.Add(pageViews);pageBackdrop.Children.Add(newTab);pageBackdrop.Children.Add(error);
        content.Children.Add(pageBackdrop);
        shelfFrost=new FrostedBackdrop(pageBackdrop,shelf);toolbarFrost=new FrostedBackdrop(pageBackdrop,toolbar);
        content.Children.Add(shelfFrost);content.Children.Add(shelf);content.Children.Add(toolbarFrost);content.Children.Add(toolbar);
        // Render on top of the toolbar without affecting its layout, geometry, or input.
        loadTrace.HorizontalAlignment=HorizontalAlignment.Center;loadTrace.VerticalAlignment=VerticalAlignment.Bottom;
        loadTrace.SetBinding(FrameworkElement.WidthProperty,new System.Windows.Data.Binding(nameof(ActualWidth)){Source=toolbar});
        loadTrace.SetBinding(FrameworkElement.HeightProperty,new System.Windows.Data.Binding(nameof(ActualHeight)){Source=toolbar});
        loadTrace.SetBinding(FrameworkElement.MarginProperty,new System.Windows.Data.Binding(nameof(Margin)){Source=toolbar});
        content.Children.Add(loadTrace);fullscreenHint.Child=fullscreenHintText;content.Children.Add(fullscreenHint);

        frame.BorderBrush=B("#383b41");frame.BorderThickness=new Thickness(1);frame.CornerRadius=new CornerRadius(WindowFramePolicy.MainWindowRadius);frame.IsHitTestVisible=false;frame.Visibility=Visibility.Visible;
        // A single border above the chrome and lock wall, without affecting layout.
        Panel.SetZIndex(frame,200);outer.Children.Add(frame);
        StateChanged+=(_,_)=>{
            frame.Visibility=WindowFramePolicy.ShowBorder(WindowState==WindowState.Maximized,fullscreenTab!=null)?Visibility.Visible:Visibility.Collapsed;
            if(closing||changingFullscreen)return;
            if(fullscreenTab!=null&&WindowState!=WindowState.Maximized)
            {
                if(WindowState==WindowState.Minimized)restoreAfterFullscreenMinimize=beforeFullscreen;
                LeaveFullscreen(requestPageExit:true,restoreWindow:WindowState!=WindowState.Minimized);
            }
            else if(restoreAfterFullscreenMinimize is WindowState prior&&WindowState!=WindowState.Minimized)
            {
                restoreAfterFullscreenMinimize=null;
                if(WindowState!=prior)WindowState=prior;
                else if(prior==WindowState.Maximized)WindowPlacement.ApplyMonitorBounds(new WindowInteropHelper(this).Handle,false);
            }
        };
        newTab.Background=Page;
        greetingIcon.Source=AshBrand.Icon;greetingIcon.Width=64;greetingIcon.Height=64;greetingIcon.Margin=new Thickness(0,0,0,25);greeting.Children.Add(greetingIcon);
        greetingTitle.Text=isPrivate?"Private window":"Where to next?";greetingTitle.FontSize=36;greetingTitle.FontWeight=FontWeights.Medium;greetingTitle.TextAlignment=TextAlignment.Center;greeting.Children.Add(greetingTitle);
        greetingTagline.Text=isPrivate?"Pages from this window are not saved to Ash history.":"A little more room for what matters.";greetingTagline.FontSize=14;greetingTagline.TextAlignment=TextAlignment.Center;greetingTagline.Margin=new Thickness(0,8,0,0);greeting.Children.Add(greetingTagline);
        greetingSurface.Child=greeting;greetingSurface.HorizontalAlignment=HorizontalAlignment.Center;greetingSurface.VerticalAlignment=VerticalAlignment.Center;newTab.Child=greetingSurface;ApplyWallpaper();
        error.Background=Page;error.Visibility=Visibility.Collapsed;var errorStack=new StackPanel{VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center,MaxWidth=460,Margin=new Thickness(24)};errorHeading.FontSize=23;errorHeading.FontWeight=FontWeights.SemiBold;errorHeading.Foreground=Text;errorHeading.TextAlignment=TextAlignment.Center;errorHeading.TextWrapping=TextWrapping.Wrap;errorHeading.Margin=new Thickness(0,0,0,12);errorHeading.Visibility=Visibility.Collapsed;errorStack.Children.Add(errorHeading);errorText.FontSize=15;errorText.Foreground=Text;errorText.TextWrapping=TextWrapping.Wrap;errorText.TextAlignment=TextAlignment.Center;errorStack.Children.Add(errorText);errorStack.Children.Add(ActionButton("Try again",()=>_ = Retry(),new Thickness(0,18,0,0)));error.Child=errorStack;
        shelf.Background=Shelf;shelf.CornerRadius=new CornerRadius(12);shelf.Width=112;shelf.MaxWidth=656;shelf.Height=94;shelf.HorizontalAlignment=HorizontalAlignment.Center;shelf.VerticalAlignment=VerticalAlignment.Bottom;shelf.Margin=new Thickness(0,0,0,32);shelf.Padding=new Thickness(0,14,0,0);shelf.Child=shortcuts;shortcuts.VerticalAlignment=VerticalAlignment.Top;
        toolbar.Background=Bar;toolbar.CornerRadius=new CornerRadius(12);toolbar.Width=706;toolbar.MaxWidth=706;toolbar.Height=42;toolbar.HorizontalAlignment=HorizontalAlignment.Center;toolbar.VerticalAlignment=VerticalAlignment.Bottom;toolbar.Margin=new Thickness(12,0,12,16);toolbar.Padding=new Thickness(7,6,7,6);toolbar.Effect=new System.Windows.Media.Effects.DropShadowEffect{BlurRadius=15,ShadowDepth=3,Opacity=.28,Color=Colors.Black};
        content.SizeChanged+=(_,_)=>{toolbar.Width=Math.Min(706,Math.Max(0,content.ActualWidth-24));pageTitle.MaxWidth=Math.Max(40,Math.Min(500,ActualWidth-300));if(chromeReady)RenderShortcuts(false);};
        var controls=new DockPanel{LastChildFill=true};toolbar.Child=controls;
        back=IconButton("back","Back (Alt+Left)",()=>{if(!certificateBlocked.Contains(Active.Id)&&Core?.CanGoBack==true)Core.GoBack();},29,30);forward=IconButton("forward","Forward (Alt+Right)",()=>{if(!certificateBlocked.Contains(Active.Id)&&Core?.CanGoForward==true)Core.GoForward();},29,30);reload=IconButton("reload","Reload (Ctrl+R)",ReloadActive,29,30);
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
        PreviewKeyDown+=Keys;Closing+=(_,e)=>
        {
            // The pinned WPF SDK independently calls the containing Window.Close()
            // synchronously from its own WindowCloseRequested callback, *before*
            // our Core event handler runs. Cancel only that SDK-originated close;
            // keep user, OS, session shutdown and installer closes unchanged.
            if(PopupPolicy.IsEngineHostClose()){e.Cancel=true;return;}
            closing=true;fullscreenHintTimer?.Stop();tabRenderTimer?.Stop();Save();
        };Closed+=(_,_)=>{downloads.Changed-=DownloadsChanged;UnloadViews();if(isPrivate){downloads.Dispose();CleanupPrivate();}};
        downloads.Changed+=DownloadsChanged;RefreshDownloadBadge();
        BuildSidebar();SetSidebar(sidebarOpen);chromeReady=true;ApplyGlassTreatment();RenderShortcuts();RefreshChrome(true);
        Loaded+=async(_,_)=>{
            if(initialLoad)return;
            initialLoad=true;RefreshChrome(true);
            // Never open a modal from Loaded: Show() may not have returned yet.
            // Generic recovery information is safe even over the locked Space wall.
            if(session.RecoveryNotice.Take(isPrivate) is SessionRecoveryMessage notice)
            {
                ShowRecoveryNotice(notice);
                QueueSave(); // Commit a recovered snapshot even if the Space stays locked.
            }
            if(lockedSpace)lockOverlay.FocusPin();
            else await ActivateSpace();
        };
        Activated+=(_,_)=>{if(!isPrivate){state.ActiveWorkspace=activeWorkspace;if(chromeReady&&initialLoad){RefreshNavigation();RenderShortcuts();QueueSave();}}};

    }
    void ShowRecoveryNotice(SessionRecoveryMessage notice)
    {
        recoveryBanner.Background=Card;recoveryBanner.BorderBrush=B("#383b41");recoveryBanner.BorderThickness=new Thickness(1);
        recoveryBanner.CornerRadius=new CornerRadius(12);recoveryBanner.Padding=new Thickness(14,10,8,10);
        recoveryBanner.Margin=new Thickness(16,48,16,0);recoveryBanner.MaxWidth=560;
        recoveryBanner.HorizontalAlignment=HorizontalAlignment.Center;recoveryBanner.VerticalAlignment=VerticalAlignment.Top;
        var row=new DockPanel{LastChildFill=true};
        var dismiss=IconButton("close","Dismiss session recovery notice",()=>{
            recoveryNoticeVisible=false;recoveryBanner.Visibility=Visibility.Collapsed;
            if(lockedSpace)lockOverlay.FocusPin();
        },30,30);
        DockPanel.SetDock(dismiss,Dock.Right);row.Children.Add(dismiss);
        var icon=Glyph("info",Muted,20);icon.Margin=new Thickness(0,2,12,0);icon.VerticalAlignment=VerticalAlignment.Top;
        DockPanel.SetDock(icon,Dock.Left);row.Children.Add(icon);
        var copy=new StackPanel{Margin=new Thickness(0,0,12,0)};
        copy.Children.Add(new TextBlock{Text=notice.Title,Foreground=Text,FontWeight=FontWeights.SemiBold,FontSize=13,TextWrapping=TextWrapping.Wrap});
        copy.Children.Add(new TextBlock{Text=notice.Detail,Foreground=Muted,FontSize=12,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,4,0,0)});
        row.Children.Add(copy);recoveryBanner.Child=row;recoveryNoticeVisible=true;
        recoveryBanner.Visibility=fullscreenTab==null?Visibility.Visible:Visibility.Collapsed;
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
        if(fullscreenTab!=null||lockedSpace||!sidebarOpen||e.OriginalSource is not DependencyObject source||IsInside(source,sideHost)||IsInside(source,sideToggle))return;
        // Let the original mouse-up/click reach the page or toolbar first; resizing before
        // dispatch could shift a link or button out from under the pointer.
        Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(()=>{
            if(!closing&&!lockedSpace&&sidebarOpen)SetSidebar(false,false);
        }));
    }
    static bool AncestorButton(DependencyObject d){while(d!=null){if(d is ButtonBase)return true;d=d is Visual or System.Windows.Media.Media3D.Visual3D?VisualTreeHelper.GetParent(d):LogicalTreeHelper.GetParent(d);}return false;}
    static TextBlock Label(string s,double size,Brush color,FontWeight weight,bool centered=false)=>new(){Text=s,FontSize=size,Foreground=color,FontWeight=weight,TextAlignment=centered?TextAlignment.Center:TextAlignment.Left,VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis};
    static readonly Dictionary<string,Geometry> glyphGeometry=new(StringComparer.Ordinal);
    static Geometry GlyphGeometry(string name)
    {
        if(glyphGeometry.TryGetValue(name,out var saved))return saved;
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
        geometry.Freeze();glyphGeometry[name]=geometry;return geometry;
    }
    internal static FrameworkElement Glyph(string name,Brush color,double size=17)
    {
        var canvas=new Canvas{Width=24,Height=24};
        canvas.Children.Add(new ShapePath{Data=GlyphGeometry(name),Stroke=color,StrokeThickness=1.65,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round,Fill=name=="play"?color:Brushes.Transparent,Stretch=Stretch.None});
        return new Viewbox{Width=size,Height=size,Stretch=Stretch.Uniform,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center,Child=canvas};
    }
    IntPtr WindowMessage(IntPtr hwnd,int message,IntPtr wParam,IntPtr lParam,ref bool handled)
    {
        if(message==WindowPlacement.GetMinMaxInfo && WindowPlacement.ApplyWorkArea(hwnd,lParam,MinWidth,MinHeight,fullscreenTab!=null))handled=true;
        return IntPtr.Zero;
    }
    static readonly ControlTemplate ButtonSkin=AshVisuals.ButtonTemplate(8), TileSkin=AshVisuals.ButtonTemplate(10);
    static Button IconButton(string name,string help,Action action,double width=32,double height=32){var b=new Button{Content=Glyph(name,Text,16),Width=width,Height=height,HorizontalContentAlignment=HorizontalAlignment.Center,Background=Brushes.Transparent,Foreground=Text,Template=ButtonSkin,ToolTip=help,Cursor=Cursors.Hand};AshVisuals.CenterTooltip(b,help);System.Windows.Automation.AutomationProperties.SetName(b,help);b.Click+=(_,_)=>action();return b;}
    static Button ActionButton(string title,Action action,Thickness? margin=null){var b=new Button{Content=title,Foreground=Text,Background=Hover,Height=34,HorizontalContentAlignment=HorizontalAlignment.Center,Template=ButtonSkin,Margin=margin??new Thickness(0),Padding=new Thickness(10,0,10,0),Cursor=Cursors.Hand};b.Click+=(_,_)=>action();return b;}
    void UpdateContentClip()
    {
        // During fullscreen the rectangular parent already clips its content.
        // Avoid rebuilding a second geometry while the capture surface resizes.
        content.Clip=fullscreenTab!=null?null:new RectangleGeometry(new Rect(0,0,Math.Max(0,content.ActualWidth),Math.Max(0,content.ActualHeight)),WindowFramePolicy.PageRadius,WindowFramePolicy.PageRadius);
    }
    void SetFullscreenLayout(bool full)
    {
        titleBar.Visibility=sideHost.Visibility=toolbar.Visibility=full?Visibility.Collapsed:Visibility.Visible;
        recoveryBanner.Visibility=!full&&recoveryNoticeVisible?Visibility.Visible:Visibility.Collapsed;
        if(full)loadTrace.Reset();else{fullscreenHintTimer?.Stop();fullscreenHint.Visibility=Visibility.Collapsed;}
        chromeRoot.RowDefinitions[0].Height=new GridLength(full?0:36);
        body.Margin=full?new Thickness(0):new Thickness(WindowFramePolicy.PageInset,0,WindowFramePolicy.PageInset,WindowFramePolicy.PageInset);
        content.Background=full?Brushes.Black:Page;
        frame.Visibility=WindowFramePolicy.ShowBorder(WindowState==WindowState.Maximized,full)?Visibility.Visible:Visibility.Collapsed;
        UpdateContentClip();
    }
    void QueueFullscreenSurfaceRefresh(Guid id)
    {
        // WebView2CompositionControl presents a captured image. Let the native
        // resize and WPF layout finish before invalidating the selected live
        // presentation once. Never reload the page, change zoom, toggle
        // visibility, inject page code, or keep a rendering timer running.
        var generation=++fullscreenGeneration;var epoch=viewEpoch;
        if(!views.TryGetValue(id,out var current))return;
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded,new Action(()=>{
            bool live=views.TryGetValue(id,out var view)&&ReferenceEquals(view,current)&&epoch==viewEpoch;
            if(!FullscreenPolicy.CanRefresh(live,Work.ActiveTab==id,lockedSpace,closing,generation==fullscreenGeneration))return;
            current.InvalidateMeasure();current.InvalidateArrange();current.InvalidateVisual();
            pageViews.InvalidateVisual();
        }));
    }
    void EnterFullscreen(Guid id)
    {
        if(fullscreenTab!=null)return;
        var chrome=WindowChrome.GetWindowChrome(this);
        if(chrome==null)return;
        DismissMenu();Keyboard.ClearFocus();
        beforeFullscreen=WindowState;beforeFullscreenResize=chrome.ResizeBorderThickness;beforeFullscreenGlass=chrome.GlassFrameThickness;
        fullscreenTab=id;changingFullscreen=true;
        try
        {
            // Keep the original WindowChrome attached throughout. Repeatedly
            // detaching/recreating non-client chrome and Normal→Maximized
            // transitions can disrupt the WebView2 captured surface.
            chrome.ResizeBorderThickness=new Thickness(0);
            // Zero glass makes WindowChrome constrain its
            // maximized region to the work area. Retain a thin DWM frame in full mode.
            if(beforeFullscreenGlass==new Thickness(0))chrome.GlassFrameThickness=new Thickness(1);
            SetFullscreenLayout(true);
            var hwnd=new WindowInteropHelper(this).Handle;
            WindowPlacement.ApplyAppearance(hwnd,state.Appearance.Theme=="Light",true);
            if(FullscreenPolicy.NeedsMaximize(WindowState==WindowState.Maximized))WindowState=WindowState.Maximized;
            // Already maximized: enlarge to the monitor directly rather than
            // temporarily restoring the window. Also verify the final bounds
            // after a normal→maximized transition.
            if(!WindowPlacement.ApplyMonitorBounds(hwnd,true))
            {
                LeaveFullscreen(requestPageExit:true);
                return;
            }
            RefreshChrome(false);
            var origin=Uri.TryCreate(Core?.Source,UriKind.Absolute,out var address)?address.GetLeftPart(UriPartial.Authority):"";
            fullscreenHintText.Text="Press Esc to exit fullscreen"+(origin.Length>0?"  •  "+origin:"");
            fullscreenHint.Visibility=Visibility.Visible;
            fullscreenHintTimer??=new DispatcherTimer{Interval=TimeSpan.FromSeconds(3)};
            fullscreenHintTimer.Stop();
            fullscreenHintTimer.Tick-=HideFullscreenHint;fullscreenHintTimer.Tick+=HideFullscreenHint;fullscreenHintTimer.Start();
            QueueFullscreenSurfaceRefresh(id);
            ActiveView?.Focus();
        }
        finally{changingFullscreen=false;}
    }
    void HideFullscreenHint(object? sender,EventArgs e){fullscreenHintTimer?.Stop();fullscreenHint.Visibility=Visibility.Collapsed;}
    void LeaveFullscreen(bool requestPageExit=false,bool restoreWindow=true)
    {
        if(fullscreenTab is not Guid owner)return;
        fullscreenTab=null;changingFullscreen=true;++fullscreenGeneration;
        try
        {
            if(requestPageExit&&views.TryGetValue(owner,out var view)&&view.CoreWebView2 is CoreWebView2 core)
            {
                try{_ = core.ExecuteScriptAsync("if(document.fullscreenElement)document.exitFullscreen().catch(()=>{});");}catch(Exception ex){System.Diagnostics.Debug.WriteLine(ex);}
            }
            var hwnd=new WindowInteropHelper(this).Handle;
            if(WindowChrome.GetWindowChrome(this) is WindowChrome chrome)
            {
                chrome.ResizeBorderThickness=beforeFullscreenResize;
                if(chrome.GlassFrameThickness!=beforeFullscreenGlass)chrome.GlassFrameThickness=beforeFullscreenGlass;
            }
            WindowPlacement.ApplyAppearance(hwnd,state.Appearance.Theme=="Light");
            SetFullscreenLayout(false);
            if(restoreWindow)
            {
                if(beforeFullscreen==WindowState.Maximized)
                {
                    if(WindowState!=WindowState.Maximized)WindowState=WindowState.Maximized;
                    // Return to ordinary work-area bounds without a normal/max
                    // cycle. If native sizing fails, use WPF's standard restore.
                    if(!WindowPlacement.ApplyMonitorBounds(hwnd,false)){WindowState=WindowState.Normal;WindowState=WindowState.Maximized;}
                }
                else if(FullscreenPolicy.NeedsRestore(false,WindowState==WindowState.Maximized))WindowState=WindowState.Normal;
            }
            if(!closing){RefreshChrome(false);QueueFullscreenSurfaceRefresh(owner);}
        }
        finally{changingFullscreen=false;}
    }
    void ToggleMaximize()=>WindowState=WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;
    bool sidebarTabsDirty=true;
    void ReleaseClosedSidebarRows()
    {
        if(sidebarOpen||lockedSpace)return;
        tabList.Children.Clear();sidebarTabsDirty=true;
    }
    void SetSidebar(bool open,bool dismissMenu=true)
    {
        if(!open)HideTabPreview();if(dismissMenu||(openMenuAnchor!=null&&IsInside(openMenuAnchor,sideHost)))DismissMenu();sidebarOpen=open;if(!isPrivate)state.SidebarOpen=open;double target=open?246:0;double from=sideHost.Width;
        sideHost.BeginAnimation(WidthProperty,null);sideHost.Width=target;
        if(chromeReady&&AshVisuals.Motion&&from!=target)
        {
            var animation=new DoubleAnimation(from,target,TimeSpan.FromMilliseconds(190)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut},FillBehavior=FillBehavior.Stop};
            if(!open)animation.Completed+=(_,_)=>ReleaseClosedSidebarRows();
            sideHost.BeginAnimation(WidthProperty,animation);
        }
        else if(!open)ReleaseClosedSidebarRows();
        if(open&&sidebarTabsDirty)RenderTabs();
        side.IsEnabled=open;sideToggle.Background=open?B("#494355"):Brushes.Transparent;
        if(chromeReady){if(open)AshVisuals.Appear(side,0);QueueSave();}
    }
    void QueueSave(){if(!closing&&!isPrivate)session.QueueSave(this);}
    void Save(){if(!isPrivate)session.SaveNow(this);}
    // Browser callbacks can arrive dozens of times during redirects and title
    // changes. Keep direct user actions immediate and coalesce event-driven row
    // rebuilds into at most one short, non-resetting dispatcher tick.
    void QueueTabRender()
    {
        if(closing||lockedSpace)return;
        if(!sidebarOpen){sidebarTabsDirty=true;return;}
        if(tabRenderTimer==null)
        {
            tabRenderTimer=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(120)};
            tabRenderTimer.Tick+=(_,_)=>{tabRenderTimer.Stop();if(!closing&&!lockedSpace)RenderTabs();};
        }
        if(!tabRenderTimer.IsEnabled)tabRenderTimer.Start();
    }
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
        var more=IconButton("menu","Tab menu",()=>{},25,28);more.Click+=(_,_)=>{var m=Menu();if(!lockedSpace)m.Items.Add(Item("New tab",()=>_ = AddTab(),"Ctrl+T","plus"));if(!isPrivate)m.Items.Add(Item("Create space",()=>NextMenu(CreateWorkspace),null,"folder"));m.Items.Add(Item("Toggle sidebar",()=>SetSidebar(false),"Ctrl+B","sidebar"));OpenMenu(m,more,false);};
        DockPanel.SetDock(more,Dock.Right);header.Children.Add(more);header.Children.Add(Label("Open tabs",13.5,Text,FontWeights.SemiBold));side.Children.Add(header);
        var scroller=new ScrollViewer{Style=AshVisuals.FloatingScrollViewer(),VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Content=tabList,Margin=new Thickness(9,0,6,0)};Grid.SetRow(scroller,1);side.Children.Add(scroller);
        var bottom=new StackPanel{Margin=new Thickness(8,8,16,17)};
        bottom.Children.Add(new Border{Height=1,Background=B("#3b3d43"),Margin=new Thickness(0,0,0,8)});
        if(isPrivate){bottom.Children.Add(Label("PRIVATE SESSION",10,Dim,FontWeights.SemiBold));bottom.Children.Add(Label("Not saved to history",11,Muted,FontWeights.Normal));Grid.SetRow(bottom,2);side.Children.Add(bottom);RenderTabs();return;}
        bottom.Children.Add(Label("SPACES",10,Dim,FontWeights.SemiBold));
        var workspaceRow=new DockPanel();
        var caret=Glyph("chevron",Muted,13);DockPanel.SetDock(caret,Dock.Right);workspaceRow.Children.Add(caret);
        var badge=AppearanceBadge(Work.Icon,AppearanceCatalog.WorkspaceColor(Work.Color),24,14);badge.Margin=new Thickness(0,0,8,0);DockPanel.SetDock(badge,Dock.Left);workspaceRow.Children.Add(badge);
        var names=new StackPanel{VerticalAlignment=VerticalAlignment.Center};names.Children.Add(Label(Work.Name,12,Text,FontWeights.SemiBold));names.Children.Add(Label(state.Workspaces.Count==1?"1 space":$"{state.Workspaces.Count} spaces",10,B("#abb0bf"),FontWeights.Normal));workspaceRow.Children.Add(names);
        var workspaceButton=CardButton(workspaceRow,Card,42,()=>{});workspaceButton.Margin=new Thickness(0,8,0,7);
        AshVisuals.CenterTooltip(workspaceButton,"Switch or customize spaces");
        workspaceButton.Click+=(_,_)=>{
            var menu=Menu();MenuHeading(menu,"Spaces");
            foreach(var w in state.Workspaces)
            {
                var header=new DockPanel();var icon=AppearanceBadge(w.Icon,AppearanceCatalog.WorkspaceColor(w.Color),22,13);icon.Margin=new Thickness(0,0,10,0);DockPanel.SetDock(icon,Dock.Left);header.Children.Add(icon);
                if(w.Pin!=null){var lockIcon=Glyph("lock",Muted,13);DockPanel.SetDock(lockIcon,Dock.Right);header.Children.Add(lockIcon);}
                if(w.Id==Work.Id){var check=Label("✓",13,Accent,FontWeights.SemiBold);DockPanel.SetDock(check,Dock.Right);header.Children.Add(check);}
                header.Children.Add(Label(w.Name,12,Text,FontWeights.Medium));
                var entry=Item(w.Name,()=>NextMenu(()=>_ = SwitchSpace(w)));entry.Header=header;menu.Items.Add(entry);
            }
            menu.Items.Add(AshVisuals.Divider());
            if(!lockedSpace){menu.Items.Add(Item("Customize space",()=>NextMenu(()=>CustomizeWorkspace(Work)),null,"palette"));
                menu.Items.Add(Item(Work.Pin==null?"Set Space PIN":"Change Space PIN",()=>NextMenu(SetSpacePin),null,"lock"));
                if(Work.Pin!=null){menu.Items.Add(Item("Lock Space now",LockCurrent,null,"lock"));menu.Items.Add(Item("Remove Space PIN",()=>NextMenu(RemoveSpacePin),null,"lock"));}}
            else menu.Items.Add(Item("Unlock Space",()=>NextMenu(()=>_ = UnlockCurrent()),null,"lock"));
            if(state.Workspaces.Count>1)menu.Items.Add(Item("Open Space in new window",()=>NextMenu(()=>ShowSpaceWindows(workspaceButton)),null,"window"));
            menu.Items.Add(Item("Create space",()=>NextMenu(CreateWorkspace),null,"plus"));OpenMenu(menu,workspaceButton);
        };
        workspaceButton.ContextMenu=Menu(new MenuEntry(lockedSpace?"Unlock Space":"Customize space",()=>{if(lockedSpace)_ = UnlockCurrent();else CustomizeWorkspace(Work);}));bottom.Children.Add(workspaceButton);
        var addWorkspace=new DockPanel();var wp=Glyph("plus",Accent,15);wp.Margin=new Thickness(4,0,10,0);DockPanel.SetDock(wp,Dock.Left);addWorkspace.Children.Add(wp);addWorkspace.Children.Add(Label("Create space",11.5,Muted,FontWeights.Medium));bottom.Children.Add(CardButton(addWorkspace,Subtle,38,CreateWorkspace));Grid.SetRow(bottom,2);side.Children.Add(bottom);RenderTabs();
    }
    void ShowSpaceWindows(FrameworkElement anchor)
    {
        if(isPrivate)return;var menu=Menu();MenuHeading(menu,"Open Space in new window");
        foreach(var w in state.Workspaces.Where(w=>w.Id!=activeWorkspace))
            menu.Items.Add(Item(w.Name,()=>NextMenu(()=>session.OpenSpace(w.Id)),null,w.Pin!=null?"lock":"window"));
        OpenMenu(menu,anchor);
    }
    void RenderTabs()
    {
        tabRenderTimer?.Stop();
        var countText=lockedSpace?"•":Work.Tabs.Count.ToString();
        if(tabCount.Text!=countText)
        {
            tabCount.Text=countText;AshVisuals.CenterTooltip(tabCount,lockedSpace?"Space locked":$"{countText} open tabs in this Space",false);
        }
        // The closed sidebar has no visible tab rows. Defer expensive icon,
        // preview and menu construction until the user actually opens it.
        if(!sidebarOpen&&!lockedSpace){sidebarTabsDirty=true;return;}
        tabList.Children.Clear();sidebarTabsDirty=false;
        if(lockedSpace){tabList.Children.Add(ActionButton("Unlock Space",()=>lockOverlay.FocusPin(),new Thickness(0,6,0,0)));return;}
        if(Work.Tabs.Any(t=>t.Pinned))
        {
            RenderPinnedTabs();
            if(Work.Groups.Count>0||Work.Tabs.Any(t=>!t.Pinned))TabDivider();
        }
        int groupIndex=0;
        foreach(var group in Work.Groups)
        {
            var dock=new DockPanel();
            var count=Label(Work.Tabs.Count(t=>!t.Pinned&&t.GroupId==group.Id).ToString(),10,Dim,FontWeights.Normal);DockPanel.SetDock(count,Dock.Right);dock.Children.Add(count);
            var arrow=Glyph(group.Collapsed?"right":"chevron",Muted,12);DockPanel.SetDock(arrow,Dock.Left);dock.Children.Add(arrow);
            var groupColor=AppearanceCatalog.GroupColor(group.Color,groupIndex);
            var dot=new Grid{Width=15,Margin=new Thickness(2,0,4,0),VerticalAlignment=VerticalAlignment.Center};dot.Children.Add(AppearanceBadge(group.Icon,groupColor,group.Icon=="dot"?9:15,11));DockPanel.SetDock(dot,Dock.Left);dock.Children.Add(dot);
            dock.Children.Add(Label(group.Name,11.7,B("#dce0e9"),FontWeights.SemiBold));
            var head=CardButton(dock,Brushes.Transparent,25,()=>{group.Collapsed=!group.Collapsed;RenderTabs();QueueSave();});head.Margin=new Thickness(0,groupIndex++==0?4:6,0,0);head.Padding=new Thickness(2,0,5,0);AshVisuals.CenterTooltip(head,"Click to collapse or expand • Right-click to customize");
            head.ContextMenu=Menu(new("Customize group",()=>CustomizeGroup(group)),new("Ungroup tabs",()=>{foreach(var t in Work.Tabs.Where(t=>t.GroupId==group.Id))t.GroupId=null;Work.Groups.Remove(group);RenderTabs();QueueSave();}));tabList.Children.Add(head);AttachTabDrop(head,false,group.Id);
            if(!group.Collapsed)foreach(var t in Work.Tabs.Where(t=>!t.Pinned&&t.GroupId==group.Id))AddRow(t,true);
        }
        if(Work.Tabs.Any(t=>!t.Pinned&&t.GroupId==null))
        {
            if(Work.Groups.Count>0)TabDivider();
            foreach(var t in Work.Tabs.Where(t=>!t.Pinned&&t.GroupId==null))AddRow(t,false);
        }
        var addRow=new DockPanel();var shortcut=Label("CTRL+T",9,Dim,FontWeights.Medium);DockPanel.SetDock(shortcut,Dock.Right);addRow.Children.Add(shortcut);
        var plus=Glyph("plus",Muted,13);plus.Margin=new Thickness(2,0,10,0);DockPanel.SetDock(plus,Dock.Left);addRow.Children.Add(plus);addRow.Children.Add(Label("New tab",11.5,Muted,FontWeights.Normal));
        var newTabButton=CardButton(addRow,Subtle,32,()=>_ = AddTab());newTabButton.Margin=new Thickness(0,10,0,0);tabList.Children.Add(newTabButton);AttachTabDrop(newTabButton,false,null);
    }
    void AddRow(BrowserTab tab,bool grouped)
    {
        var row=new Border{Height=33,CornerRadius=new CornerRadius(8),Background=tab.Id==Active.Id?Selected:Brushes.Transparent,Margin=new Thickness(grouped?16:0,1,0,1)};
        var g=new Grid();g.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(32)});g.ColumnDefinitions.Add(new ColumnDefinition());g.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(28)});row.Child=g;
        var iconTile=new Border{Width=16,Height=16,UseLayoutRounding=true,SnapsToDevicePixels=true,CornerRadius=new CornerRadius(4),Background=B("#494b58"),VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center};
        if(string.IsNullOrEmpty(tab.Url)){iconTile.Background=Brushes.Transparent;iconTile.Child=Glyph("newtab",Muted,16);}
        else {iconTile.Background=Brushes.Transparent;iconTile.Child=SiteIcon(tab.Url,16,false,tab.Id);}
        g.Children.Add(iconTile);
        var label=Label(tab.Title,11.5,tab.Id==Active.Id?Text:Muted,FontWeights.Normal);var labelRow=new DockPanel();
        if(tab.Pinned){var pin=Glyph("pin",tab.AutoStart?Accent:Dim,12);DockPanel.SetDock(pin,Dock.Right);pin.Margin=new Thickness(4,0,1,0);labelRow.Children.Add(pin);}
        labelRow.Children.Add(label);Grid.SetColumn(labelRow,1);g.Children.Add(labelRow);
        var x=IconButton("close","Close tab",()=>CloseTab(tab),22,24);x.Content=Glyph("close",Dim,13);Grid.SetColumn(x,2);g.Children.Add(x);
        row.MouseEnter+=(_,_)=>{if(tab.Id!=Active.Id)AshVisuals.FadeBrush(row,Hover);};row.MouseLeave+=(_,_)=>AshVisuals.FadeBrush(row,tab.Id==Active.Id?Selected:Brushes.Transparent);
        AttachTabInteraction(row,tab);
        AttachTabDrop(row,false,tab.GroupId,tab);
        row.ContextMenu=TabMenu(tab);
        tabList.Children.Add(row);
    }
    void TabDivider()=>tabList.Children.Add(new Border{Height=1,Background=B("#3b3d43"),Margin=new Thickness(4,10,6,8),SnapsToDevicePixels=true});
    ContextMenu TabMenu(BrowserTab tab)
    {
        var cm=Menu(new("New tab",()=>_ = AddTab(),"Ctrl+T","plus"),new("New group",()=>CreateGroup(tab),null,"folder"));
        cm.Items.Add(Item(tab.Pinned?"Unpin tab":"Pin tab",()=>MoveTab(tab,!tab.Pinned,null),null,"pin"));
        if(tab.Pinned)
        {
            cm.Items.Add(Item(tab.AutoStart?"Disable auto-start":"Start when Space opens",()=>{tab.AutoStart=!tab.AutoStart;if(tab.AutoStart&&Address.IsWeb(tab.Url))_ = EnsureView(tab);RenderTabs();QueueSave();},null,"play"));
            cm.Items.Add(AshVisuals.Divider());
            foreach(var size in new[]{(1,1),(2,1),(1,2),(2,2),(2,3),(3,2)})
            {
                var (width,height)=size;
                var selected=tab.PinWidth==width&&tab.PinHeight==height;
                cm.Items.Add(Item($"{width} × {height}"+(selected?"  ✓":""),()=>{tab.PinWidth=width;tab.PinHeight=height;RenderTabs();QueueSave();}));
            }
            cm.Items.Add(AshVisuals.Divider());
        }
        foreach(var group in Work.Groups)cm.Items.Add(Item("Move to "+group.Name,()=>MoveTab(tab,false,group.Id)));
        if(tab.GroupId!=null)cm.Items.Add(Item("Remove from group",()=>MoveTab(tab,false,null)));
        cm.Items.Add(AshVisuals.Divider());cm.Items.Add(Item("Close tab",()=>CloseTab(tab)));return cm;
    }
    void RenderPinnedTabs()
    {
        foreach(var page in PinnedTabLayout.Pack(Work.Tabs).GroupBy(p=>p.Page))
        {
            const double cell=55;
            var grid=new Grid{Margin=new Thickness(0,0,0,5),HorizontalAlignment=HorizontalAlignment.Left,Width=cell*4,Background=Brushes.Transparent};
            for(int i=0;i<4;i++)grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(cell)});
            int rows=page.Max(p=>p.Row+p.Height);
            for(int i=0;i<rows;i++)grid.RowDefinitions.Add(new RowDefinition{Height=new GridLength(cell)});
            AttachTabDrop(grid,true,null);
            foreach(var p in page)
            {
                var tile=MakePinnedTile(p.Tab,p.Width,p.Height);
                Grid.SetColumn(tile,p.Column);Grid.SetRow(tile,p.Row);
                Grid.SetColumnSpan(tile,p.Width);Grid.SetRowSpan(tile,p.Height);grid.Children.Add(tile);
            }
            tabList.Children.Add(grid);
        }
    }
    Border MakePinnedTile(BrowserTab tab,int width,int height)
    {
        var selected=tab.Id==Active.Id;
        var tile=new Border{Margin=new Thickness(2.5),Padding=new Thickness(width==1?7:10),CornerRadius=new CornerRadius(10),Background=selected?Selected:Card,Cursor=Cursors.Hand,ClipToBounds=true};
        var body=new Grid();tile.Child=body;
        bool horizontal=height==1&&width>1;
        var inner=new StackPanel{VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center,Orientation=horizontal?Orientation.Horizontal:Orientation.Vertical};
        double iconSize=width==1||height==1?24:36;
        FrameworkElement icon=string.IsNullOrEmpty(tab.Url)?Glyph("newtab",Muted,iconSize):SiteIcon(tab.Url,iconSize,false,tab.Id,pinned:true);
        inner.Children.Add(icon);
        if(height>1||horizontal)
        {
            var label=Label(tab.Title,width==1||horizontal?9:11,selected?Text:Muted,FontWeights.Medium,true);
            label.Margin=horizontal?new Thickness(7,0,0,0):new Thickness(0,8,0,0);label.MaxWidth=horizontal?width*55-56:width*55-25;label.TextAlignment=TextAlignment.Center;label.TextWrapping=TextWrapping.NoWrap;label.TextTrimming=TextTrimming.CharacterEllipsis;inner.Children.Add(label);
        }
        body.Children.Add(inner);
        if(tab.AutoStart){var pin=Glyph("pin",Accent,10);pin.HorizontalAlignment=HorizontalAlignment.Right;pin.VerticalAlignment=VerticalAlignment.Top;body.Children.Add(pin);}
        tile.MouseEnter+=(_,_)=>{if(tab.Id!=Active.Id)AshVisuals.FadeBrush(tile,Hover);};
        tile.MouseLeave+=(_,_)=>AshVisuals.FadeBrush(tile,tab.Id==Active.Id?Selected:Card);
        AttachTabInteraction(tile,tab);AttachTabDrop(tile,true,null,tab,true);
        tile.ContextMenu=TabMenu(tab);
        return tile;
    }
    const string TabDragFormat="Ash.InternalTab";
    BrowserTab? draggingTab;
    void AttachTabInteraction(FrameworkElement element,BrowserTab tab)
    {
        System.Windows.Automation.AutomationProperties.SetName(element,tab.Title);
        element.Focusable=true;
        Point? press=null;
        element.PreviewMouseLeftButtonDown+=(_,e)=>{if(lockedSpace||e.OriginalSource is DependencyObject d&&AncestorButton(d))return;press=e.GetPosition(element);element.Focus();};
        element.PreviewMouseMove+=(_,e)=>{
            if(press is not Point start)return;
            if(e.LeftButton!=MouseButtonState.Pressed){press=null;return;}
            var now=e.GetPosition(element);
            if(Math.Abs(now.X-start.X)<SystemParameters.MinimumHorizontalDragDistance&&Math.Abs(now.Y-start.Y)<SystemParameters.MinimumVerticalDragDistance)return;
            press=null;draggingTab=tab;
            try{DragDrop.DoDragDrop(element,new DataObject(TabDragFormat,tab.Id.ToString("D")),DragDropEffects.Move);}
            finally{draggingTab=null;}
            e.Handled=true;
        };
        element.MouseLeftButtonUp+=(_,e)=>{if(press==null)return;press=null;if(e.OriginalSource is DependencyObject d&&AncestorButton(d))return;if(!lockedSpace){e.Handled=true;_ = SelectTab(tab);}};
        element.KeyDown+=(_,e)=>{if(e.Key is Key.Enter or Key.Space&&!lockedSpace&&!(e.OriginalSource is DependencyObject d&&AncestorButton(d))){e.Handled=true;_ = SelectTab(tab);}};
        AshVisuals.Interactive(element,tab.Pinned?10:8);
        AttachTabPreview(element,tab);
    }
    void AttachTabDrop(FrameworkElement target,bool pinned,Guid? groupId,BrowserTab? before=null,bool horizontal=false)
    {
        target.AllowDrop=true;
        bool Valid(DragEventArgs e)=>!lockedSpace&&draggingTab!=null&&!ReferenceEquals(draggingTab,before)&&e.Data.GetDataPresent(TabDragFormat,false)&&e.Data.GetData(TabDragFormat,false) is string id&&id==draggingTab.Id.ToString("D")&&Work.Tabs.Contains(draggingTab);
        var originalOpacity=target.Opacity;
        target.DragOver+=(_,e)=>{if(!e.Data.GetDataPresent(TabDragFormat,false))return;bool valid=Valid(e);target.Opacity=valid ? .8 : originalOpacity;e.Effects=valid?DragDropEffects.Move:DragDropEffects.None;e.Handled=true;};
        target.DragLeave+=(_,e)=>{if(e.Data.GetDataPresent(TabDragFormat,false))target.Opacity=originalOpacity;};
        target.Drop+=(_,e)=>{
            if(!e.Data.GetDataPresent(TabDragFormat,false))return;
            target.Opacity=originalOpacity;e.Handled=true;
            if(!Valid(e)){e.Effects=DragDropEffects.None;return;}
            var point=e.GetPosition(target);
            bool after=horizontal?point.X>=target.ActualWidth/2:point.Y>=target.ActualHeight/2;
            e.Effects=DragDropEffects.Move;MoveTab(draggingTab!,pinned,groupId,before,after);
        };
    }
    void MoveTab(BrowserTab tab,bool pinned,Guid? groupId,BrowserTab? target=null,bool after=false)
    {
        if(lockedSpace||!TabOrganization.Move(Work,tab,pinned,groupId,target,after))return;
        RefreshMemoryTargets();RenderTabs();QueueSave();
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
        var group=new TabGroup{Name=dialog.ResultName,Color=dialog.ResultColor,Icon=dialog.ResultIcon};Work.Groups.Add(group);MoveTab(tab,false,group.Id);
    }
    void CustomizeWorkspace(Workspace workspace)
    {
        var dialog=Appearance("Customize space",workspace.Name,workspace.Color,workspace.Icon,true,"#61538b");
        if(dialog.ShowDialog()!=true)return;
        workspace.Name=dialog.ResultName;workspace.Color=dialog.ResultColor;workspace.Icon=dialog.ResultIcon;BuildSidebar();QueueSave();
    }
    void CreateWorkspace()
    {
        if(isPrivate)return;var dialog=Appearance("Create space","Space","#61538b","briefcase",true,"#61538b");
        if(dialog.ShowDialog()!=true)return;
        var w=new Workspace{Name=dialog.ResultName,Color=dialog.ResultColor,Icon=dialog.ResultIcon};w.ActiveTab=w.Tabs[0].Id;state.Workspaces.Add(w);_ = SwitchSpace(w);
    }
    bool VerifyPin(Workspace space)
    {
        if(space.Pin==null)return true;
        return new SpacePinWindow(this,space.Name,space.Pin,session.Attempts(space.Id)).ShowDialog()==true;
    }
    async Task SwitchSpace(Workspace space)
    {
        if(isPrivate||closing)return;
        if(space.Id==activeWorkspace){if(lockedSpace)lockOverlay.FocusPin();return;}
        if(session.OwnerOf(space.Id,this) is MainWindow existing)
        {
            if(existing.WindowState==WindowState.Minimized)existing.WindowState=WindowState.Normal;existing.Activate();return;
        }
        if(closing||session.OwnerOf(space.Id,this)!=null)return;
        UnloadViews();lockOverlay.HideWall();activeWorkspace=space.Id;state.ActiveWorkspace=space.Id;
        lockedSpace=space.Pin!=null;BuildSidebar();RefreshDownloadBadge();
        if(lockedSpace){RefreshChrome(true);lockOverlay.FocusPin();Save();return;}
        chromeRoot.Visibility=Visibility.Visible;chromeRoot.IsEnabled=true;chromeRoot.IsHitTestVisible=true;
        RenderShortcuts();await ActivateSpace();QueueSave();
    }
    async Task ActivateSpace()
    {
        if(lockedSpace){RefreshChrome(true);return;}
        var epoch=viewEpoch;var selected=Active;
        await SelectTab(selected);
        if(epoch!=viewEpoch||lockedSpace||closing)return;
        foreach(var tab in SpaceLaunch.AutoTabs(Work,true).Where(t=>t.Id!=selected.Id).ToList())
        {
            if(epoch!=viewEpoch||lockedSpace||closing)break;
            await EnsureView(tab);
        }
    }
    void ShowLockedSpaceChoices(Button anchor)
    {
        if(!lockedSpace)return;
        var menu=Menu();MenuHeading(menu,"Choose a Space");
        foreach(var w in state.Workspaces.Where(x=>x.Id!=activeWorkspace))
            menu.Items.Add(Item(w.Name,()=>NextMenu(()=>_ = SwitchSpace(w)),null,w.Pin!=null?"lock":"folder"));
        menu.Items.Add(AshVisuals.Divider());menu.Items.Add(Item("Create space",()=>NextMenu(CreateWorkspace),null,"plus"));
        OpenMenu(menu,anchor,true);
    }
    async Task UnlockCurrent()
    {
        if(!lockedSpace||closing||Work.Pin==null)return;
        var entered=lockOverlay.EnteredPin;
        if(!SpacePin.Valid(entered)){lockOverlay.Error("Enter exactly four digits.");return;}
        var now=DateTimeOffset.UtcNow;var attempts=session.Attempts(Work.Id);
        if(!attempts.Try(Work.Pin,entered,now))
        {
            var left=attempts.Remaining(now);lockOverlay.Error(left>TimeSpan.Zero?$"Try again in {Math.Ceiling(left.TotalSeconds)} seconds.":"Incorrect PIN.");return;
        }
        lockedSpace=false;RestoreLockedViews();RefreshDownloadBadge();lockOverlay.HideWall();chromeRoot.Visibility=Visibility.Visible;chromeRoot.IsEnabled=true;chromeRoot.IsHitTestVisible=true;AshVisuals.Appear(chromeRoot,0);
        BuildSidebar();RenderShortcuts();await ActivateSpace();
    }
    void SetSpacePin()
    {
        if(isPrivate||lockedSpace)return;
        if(Work.Pin!=null&&!VerifyPin(Work))return;
        var dialog=new SpacePinWindow(this,Work.Name,null,session.Attempts(Work.Id));
        if(dialog.ShowDialog()==true&&dialog.Result!=null){Work.Pin=dialog.Result;Save();BuildSidebar();}
    }
    void RemoveSpacePin()
    {
        if(isPrivate||lockedSpace||Work.Pin==null||!VerifyPin(Work))return;
        Work.Pin=null;Save();BuildSidebar();
    }
    void LockCurrent()
    {
        if(isPrivate||Work.Pin==null||lockedSpace)return;
        // Keep the actual WebView instances, history, scroll, forms and media alive.
        // This Space still owns the current window. Its pages are hidden and cannot
        // receive interaction until PIN verification; switching/closing still disposes.
        LeaveFullscreen(requestPageExit:true);DismissMenu();lockOverlay.CaptureBackground(chromeRoot);lockedSpace=true;DiscardPopupSpare();
        chromeRoot.IsHitTestVisible=false;chromeRoot.IsEnabled=false;chromeRoot.Visibility=Visibility.Hidden;
        tabPreviews.Clear();HideTabPreview();ConcealLockedViews();RefreshDownloadBadge();
        BuildSidebar();RefreshChrome(true);RefreshMemoryTargets();Save();
    }
    void ConcealLockedViews()
    {
        foreach(var view in views.Values)
        {
            view.Visibility=Visibility.Collapsed;
            if(view.CoreWebView2 is CoreWebView2 core)
                try{core.Settings.AreDefaultScriptDialogsEnabled=false;core.Settings.AreDefaultContextMenusEnabled=false;}catch(Exception ex){System.Diagnostics.Debug.WriteLine(ex);}
        }
    }
    void RestoreLockedViews()
    {
        foreach(var (id,view) in views)
        {
            // Restore the existing control, never Navigate or reload it.
            SetViewVisibility(id,view);
        }
    }
    void SetViewVisibility(Guid id,WebView2CompositionControl view)
    {
        bool interactive=SpaceLaunch.CanInteract(Work.ActiveTab,id,lockedSpace,closing)&&!certificateBlocked.Contains(id);
        if(interactive&&view.CoreWebView2 is CoreWebView2 waking) WakeTab(id,waking);
        view.Visibility=interactive?Visibility.Visible:pendingPopups.Contains(id)&&!lockedSpace?Visibility.Hidden:Visibility.Collapsed;
        if(view.CoreWebView2 is CoreWebView2 core)
            try{
                core.Settings.AreDefaultScriptDialogsEnabled=interactive;
                core.Settings.AreDefaultContextMenusEnabled=interactive;
            }catch(Exception ex){System.Diagnostics.Debug.WriteLine(ex);}
    }
    void UnloadViews()
    {
        if(!closing)LeaveFullscreen(requestPageExit:true);else fullscreenTab=null;tabRenderTimer?.Stop();ResetMemoryTargets();viewEpoch++;DismissMenu();tabPreviews.Clear();initializing.Clear();popupSpare=null;popupSpareCore=null;popupSpareGeneration=null;popupWarmQueued=false;pendingPopups.Clear();popupParents.Clear();navigationActivity.Clear();loadTrace.Reset();
        foreach(var view in views.Values.ToArray())DisposeView(view);
        views.Clear();favicons.Clear();secureNavigations.Clear();errors.Clear();certificateBlocked.Clear();RefreshDownloadBadge();
    }
    void DisposeView(WebView2CompositionControl view)
    {
        try{pageViews.Children.Remove(view);}catch(Exception ex){System.Diagnostics.Debug.WriteLine(ex);}
        try{view.Dispose();}catch(Exception ex){System.Diagnostics.Debug.WriteLine(ex);}
    }
    void CleanupPrivate()
    {
        // InPrivate controller plus isolated temporary data directory.
        session.SchedulePrivateFolderCleanup(webDataDirectory);
    }
    async Task AddTab(string? url=null){if(lockedSpace||closing)return;var epoch=viewEpoch;var tab=new BrowserTab{Url=url??"",Title=url==null?"New tab":"Loading…"};Work.Tabs.Add(tab);await SelectTab(tab);if(url==null&&epoch==viewEpoch&&!lockedSpace&&!closing&&Active.Id==tab.Id){address.Focus();address.SelectAll();}}
    void CloseTab(BrowserTab tab,Guid? preferredTab=null){if(lockedSpace||closing)return;var w=Work;var idx=w.Tabs.IndexOf(tab);if(idx<0)return;bool wasActive=w.ActiveTab==tab.Id;if(fullscreenTab==tab.Id)LeaveFullscreen(requestPageExit:true);w.Tabs.RemoveAt(idx);popupParents.Remove(tab.Id);pendingPopups.Remove(tab.Id);tabPreviews.Remove(tab.Id);navigationActivity.Forget(tab.Id);ForgetMemoryTarget(tab.Id);if(views.Remove(tab.Id,out var v)){DisposeView(v);}favicons.Remove(tab.Id);secureNavigations.Remove(tab.Id);errors.Remove(tab.Id);certificateBlocked.Remove(tab.Id);if(w.Tabs.Count==0)w.Tabs.Add(new());if(wasActive){w.ActiveTab=(w.Tabs.FirstOrDefault(t=>t.Id==preferredTab)??w.Tabs[Math.Min(idx,w.Tabs.Count-1)]).Id;_ = SelectTab(Active);}else{RenderTabs();QueueSave();}RefreshMemoryTargets();}
    async Task SelectTab(BrowserTab tab){if(closing||lockedSpace||pendingPopups.Contains(tab.Id)||!Work.Tabs.Contains(tab))return;if(fullscreenTab!=null&&fullscreenTab!=tab.Id)LeaveFullscreen(requestPageExit:true);DismissMenu();if(Active.Id!=tab.Id)_ = CaptureTabPreview(Active);Work.ActiveTab=tab.Id;foreach(var pair in views)SetViewVisibility(pair.Key,pair.Value);RefreshMemoryTargets();RefreshChrome(true);QueueSave();if(Address.IsWeb(tab.Url))await EnsureView(tab);if(!closing&&!lockedSpace&&Work.ActiveTab==tab.Id&&views.TryGetValue(tab.Id,out var selected)&&selected.CoreWebView2 is CoreWebView2 ready)QueuePopupWarm(tab,ready);}
    async Task EnsureView(BrowserTab tab)
    {
        if(!Exists(tab))return;
        if(initializing.TryGetValue(tab.Id,out var ongoing)){await ongoing;return;}if(views.ContainsKey(tab.Id))return;
        var task=CreateView(tab,viewEpoch);initializing[tab.Id]=task;try{await task;}finally{if(initializing.TryGetValue(tab.Id,out var still)&&ReferenceEquals(still,task))initializing.Remove(tab.Id);}
    }
    // A provisional popup control is not a tab until WebView2 accepts it.
    bool OwnsLiveView(BrowserTab tab)=>!closing&&(pendingPopups.Contains(tab.Id)||SpaceLaunch.OwnsLiveView(Work,tab,false));
    bool Exists(BrowserTab tab)=>!lockedSpace&&OwnsLiveView(tab);
    async Task CreateView(BrowserTab tab,int epoch,CoreWebView2? popupOpener=null)
    {
        WebView2CompositionControl? view=null;
        try
        {
            CoreWebView2Environment targetEnvironment;
            if(popupOpener!=null)targetEnvironment=popupOpener.Environment;
            else
            {
                environmentTask??=CoreWebView2Environment.CreateAsync(userDataFolder:webDataDirectory,options:new CoreWebView2EnvironmentOptions{ScrollBarStyle=CoreWebView2ScrollbarStyle.FluentOverlay,AreBrowserExtensionsEnabled=!isPrivate});
                environment=targetEnvironment=await environmentTask;
            }
            if(!Exists(tab)||epoch!=viewEpoch)return;
            view=new WebView2CompositionControl{Visibility=popupOpener!=null?Visibility.Hidden:SpaceLaunch.IsViewVisible(Work.ActiveTab,tab.Id,lockedSpace)?Visibility.Visible:Visibility.Collapsed};views[tab.Id]=view;pageViews.Children.Add(view);
            var options=targetEnvironment.CreateCoreWebView2ControllerOptions();options.IsInPrivateModeEnabled=isPrivate;
            if(popupOpener!=null)options.ProfileName=popupOpener.Profile.ProfileName;
            await view.EnsureCoreWebView2Async(targetEnvironment,options);if(!OwnsLiveView(tab)||epoch!=viewEpoch||!views.TryGetValue(tab.Id,out var registered)||registered!=view)return;
            var core=view.CoreWebView2;
            // Never open a private page if the runtime failed to provide the designated isolated mode.
            if(core.Profile.IsInPrivateModeEnabled!=isPrivate||
                (popupOpener!=null&&!string.Equals(core.Profile.ProfileName,popupOpener.Profile.ProfileName,StringComparison.Ordinal)))
                throw new InvalidOperationException("The requested browsing mode or popup profile could not be initialized.");
            bool allowInitialBlank=popupOpener!=null;
            core.Settings.AreHostObjectsAllowed=false;core.Settings.IsWebMessageEnabled=false;
            SetViewVisibility(tab.Id,view);
            core.ScriptDialogOpening+=(_,_)=>{ /* Hidden pages cannot open script dialogs; no Accept call. */ };
            core.Profile.PreferredColorScheme=state.Appearance.Theme=="Light"?CoreWebView2PreferredColorScheme.Light:CoreWebView2PreferredColorScheme.Dark;
            core.Profile.IsPasswordAutosaveEnabled=!isPrivate&&state.PasswordSavingEnabled;
            if(isPrivate)core.Profile.IsGeneralAutofillEnabled=false;
            var space=activeWorkspace;var committed=new NavigationDocument();
            bool Current()=>!certificateBlocked.Contains(tab.Id)&&!pendingPopups.Contains(tab.Id)&&OwnsLiveView(tab)&&epoch==viewEpoch&&views.TryGetValue(tab.Id,out var still)&&ReferenceEquals(still,view);
            core.BasicAuthenticationRequested+=(_,e)=>{if(!Current()||!SpaceLaunch.CanInteract(Work.ActiveTab,tab.Id,lockedSpace,closing))e.Cancel=true;};
            core.DownloadStarting+=(_,e)=>{
                if(Current()&&navigationActivity.Progress(tab.Id,false) is NavigationProgress pending)
                    committed.Download(pending.Id,e.DownloadOperation.Uri);
                if(!Current()||!IsActive||downloadConsentOpen||!SpaceLaunch.CanInteract(Work.ActiveTab,tab.Id,lockedSpace,closing)){e.Cancel=true;return;}
                // Get deferral before leaving the engine callback; never nest a
                // WPF modal loop inside WebView2's event handler.
                e.Handled=true;downloadConsentOpen=true;
                var deferral=e.GetDeferral();
                Dispatcher.BeginInvoke(new Action(()=>{
                    bool accepted=false;
                    try
                    {
                        if(!Current()||!SpaceLaunch.CanInteract(Work.ActiveTab,tab.Id,lockedSpace,closing))return;
                        string name=Path.GetFileName(e.ResultFilePath??"");
                        name=new string(name.Where(c=>!char.IsControl(c)).Take(160).ToArray());
                        if(string.IsNullOrWhiteSpace(name))name="A website file";
                        string host=Uri.TryCreate(e.DownloadOperation.Uri,UriKind.Absolute,out var source)&&Address.IsWeb(source.AbsoluteUri)?source.IdnHost:"this website";
                        if(!ConfirmAshDialog.Ask(this,"Download file",name+"\n\nFrom "+host+". Only continue if you expected this download. Ash will not open the file automatically.","Download"))return;
                        if(!Current()||!SpaceLaunch.CanInteract(Work.ActiveTab,tab.Id,lockedSpace,closing))return;
                        downloads.Track(space,e.DownloadOperation);accepted=true;
                    }
                    catch(Exception ex){System.Diagnostics.Debug.WriteLine(ex);}
                    finally
                    {
                        downloadConsentOpen=false;
                        try{e.Cancel=!accepted;}finally{deferral.Complete();}
                    }
                }));
            };
            core.NavigationStarting+=(_,e)=>{if(!Current()||!PopupPolicy.CanNavigate(e.Uri,allowInitialBlank)){e.Cancel=true;return;}if(Address.IsWeb(e.Uri))allowInitialBlank=false;if(!navigationActivity.Start(tab.Id,e.NavigationId,e.IsRedirected))return;committed.Begin(e.NavigationId,e.Uri);if(fullscreenTab==tab.Id)LeaveFullscreen(requestPageExit:false);secureNavigations.Remove(tab.Id);favicons.Remove(tab.Id);tabPreviews.Remove(tab.Id);tab.Url=e.Uri;tab.Title="Loading…";if(!lockedSpace){if(Active.Id==tab.Id)RefreshChrome(false);else QueueTabRender();}QueueSave();};
            core.ContentLoading+=(_,e)=>{
                if(!Current()||!navigationActivity.Advance(tab.Id,e.NavigationId,NavigationMilestone.Content))return;
                committed.Invalidate();
                if(!lockedSpace&&Active.Id==tab.Id)RefreshNavigation();
            };
            core.DOMContentLoaded+=(_,e)=>{if(Current()&&navigationActivity.Advance(tab.Id,e.NavigationId,NavigationMilestone.Document)&&!lockedSpace&&Active.Id==tab.Id)RefreshNavigation();};
            core.SourceChanged+=(_,e)=>{if(Current()&&Address.IsWeb(core.Source)){tab.Url=core.Source;if(e.IsNewDocument){committed.Invalidate();secureNavigations.Remove(tab.Id);}else if(!navigationActivity.IsLoading(tab.Id,false))committed.SameDocument(tab.Url,BrowsingHistory.Title(core.DocumentTitle,tab.Url));if(!e.IsNewDocument)BrowsingHistory.Record(state.History,space,tab.Url,core.DocumentTitle,DateTimeOffset.UtcNow,isPrivate);if(!lockedSpace&&Active.Id==tab.Id)RefreshAddress();QueueSave();}};
            core.DocumentTitleChanged+=(_,_)=>{if(!Current())return;var title=BrowsingHistory.Title(core.DocumentTitle,tab.Url);if(!navigationActivity.IsLoading(tab.Id,false))committed.SameDocument(core.Source,title);if(tab.Title==title)return;tab.Title=title;if(!isPrivate)BrowsingHistory.UpdateTitle(state.History,space,tab.Url,tab.Title);if(!lockedSpace){QueueTabRender();if(Active.Id==tab.Id)RefreshTitle();}QueueSave();};
            core.HistoryChanged+=(_,_)=>{if(Current()&&!lockedSpace&&Active.Id==tab.Id)RefreshNavigation();};
            core.NavigationCompleted+=(_,e)=>{
                if(!Current()||!navigationActivity.Complete(tab.Id,e.NavigationId))return;
                if(!lockedSpace&&Active.Id==tab.Id)loadTrace.Finish(tab.Id,e.NavigationId,e.IsSuccess);
                var source=core.Source;
                bool interrupted=e.WebErrorStatus is CoreWebView2WebErrorStatus.OperationCanceled or CoreWebView2WebErrorStatus.ConnectionAborted;
                string blockedUrl="";
                bool certificateFailure=!e.IsSuccess&&committed.TryCertificateFailure(e.NavigationId,IsCertificateError(e.WebErrorStatus),out blockedUrl);
                var retained=committed.TryRetain(source,!certificateFailure&&!e.IsSuccess&&(interrupted||e.HttpStatusCode==0&&committed.IsAttachment(e.NavigationId)),out var oldTitle,out var oldHttps);
                if(!certificateFailure&&Address.IsWeb(source))tab.Url=source;
                if(e.IsSuccess)
                {
                    bool https=Uri.TryCreate(source,UriKind.Absolute,out var uri)&&uri.Scheme=="https";
                    if(https)secureNavigations.Add(tab.Id);else secureNavigations.Remove(tab.Id);
                    tab.Title=BrowsingHistory.Title(core.DocumentTitle,tab.Url);errors.Remove(tab.Id);
                    committed.Commit(source,tab.Title,https);
                    BrowsingHistory.Record(state.History,space,tab.Url,tab.Title,DateTimeOffset.UtcNow,isPrivate);
                }
                else if(certificateFailure)
                {
                    committed.Invalidate();secureNavigations.Remove(tab.Id);favicons.Remove(tab.Id);tabPreviews.Remove(tab.Id);
                    certificateBlocked.Add(tab.Id);tab.Url=blockedUrl;tab.Title="Certificate not trusted";
                    errors[tab.Id]="Ash blocked this HTTPS connection because the website's certificate could not be verified. No page from the blocked site was loaded. Check the address or try again later.";
                    // WebView2 can keep the previous document or about:blank on
                    // cancellation. Do not show or focus that stale document.
                    SetViewVisibility(tab.Id,view);
                    if(Active.Id==tab.Id&&!lockedSpace)Keyboard.ClearFocus();
                }
                else if(retained)
                {
                    tab.Title=oldTitle!;if(oldHttps)secureNavigations.Add(tab.Id);else secureNavigations.Remove(tab.Id);
                }
                else
                {
                    committed.Invalidate();secureNavigations.Remove(tab.Id);
                    if(interrupted&&PopupPolicy.IsBlank(source)){tab.Url="";tab.Title="New tab";}
                    else tab.Title="Page unavailable";
                }
                if(!lockedSpace){if(Active.Id==tab.Id)RefreshChrome(certificateFailure);else QueueTabRender();}QueueSave();
                if((e.IsSuccess||retained)&&!lockedSpace)
                {
                    _ = CaptureFavicon(tab,core,view,epoch);
                    if(Active.Id==tab.Id){if(sidebarOpen&&fullscreenTab==null)_ = CaptureTabPreview(tab);QueuePopupWarm(tab,core);}
                }
            };
            core.ContainsFullScreenElementChanged+=(_,_)=>{
                // Return to WebView2 before touching HWND/layout state, then
                // revalidate the actual selected live controller and its DOM mode.
                // A rapid exit, navigation, lock or tab switch cannot revive stale ownership.
                Dispatcher.BeginInvoke(DispatcherPriority.Normal,new Action(()=>{
                    if(!Current())return;
                    if(!core.ContainsFullScreenElement){if(fullscreenTab==tab.Id)LeaveFullscreen();return;}
                    if(FullscreenPolicy.CanEnter(true,Work.ActiveTab==tab.Id,lockedSpace,closing,IsActive,errors.ContainsKey(tab.Id)))
                        EnterFullscreen(tab.Id);
                }));
            };
            core.FaviconChanged+=(_,_)=>{if(Current())_ = CaptureFavicon(tab,core,view,epoch);};
            core.NewWindowRequested+=(_,e)=>RequestPopup(tab,core,e,Current);
            // MainWindow.Closing cancels the SDK's synchronous host close.
            // A page may close only an actual popup WebView, not the Ash
            // window or an ordinary/restored tab. Dispose outside this callback.
            core.WindowCloseRequested+=(_,_)=>Dispatcher.BeginInvoke(new Action(()=>
            {
                if(popupParents.TryGetValue(tab.Id,out var opener)&&PopupPolicy.CanClose(Current(),lockedSpace,closing,true))
                    CloseTab(tab,opener);
            }));
            // These subscriptions observe activity after the existing handlers
            // update navigation state. Never suspend or reload background pages.
            MonitorMemoryActivity(core,Current);
            // Deny privileged site requests by default; no blind host access, permissions or custom scheme handling.
            core.PermissionRequested+=(_,e)=>{e.SavesInProfile=false;e.State=CoreWebView2PermissionState.Deny;};
            core.ServerCertificateErrorDetected+=(_,e)=>{
                // Never grant a certificate exception, including for resources.
                e.Action=CoreWebView2ServerCertificateErrorAction.Cancel;
                committed.Invalidate();secureNavigations.Remove(tab.Id);
                if(Current()&&navigationActivity.Progress(tab.Id,false) is NavigationProgress pending)
                    committed.RejectCertificate(pending.Id,e.RequestUri);
            };
            core.LaunchingExternalUriScheme+=(_,e)=>e.Cancel=true;
            core.ProcessFailed+=(_,failure)=>{
                // A sandboxed subframe or helper failure does not invalidate the whole tab.
                var kind=failure.ProcessFailedKind;
                if(kind is not (CoreWebView2ProcessFailedKind.BrowserProcessExited or CoreWebView2ProcessFailedKind.RenderProcessExited or CoreWebView2ProcessFailedKind.RenderProcessUnresponsive))return;
                if(pendingPopups.Contains(tab.Id))
                {
                    Dispatcher.BeginInvoke(new Action(()=>{if(popupSpare==tab)DiscardPopupSpare();}));
                    return;
                }
                if(!Current())return;
                Dispatcher.BeginInvoke(new Action(()=>{
                    if(!Current())return;
                    if(fullscreenTab==tab.Id)LeaveFullscreen();committed.Invalidate();navigationActivity.Forget(tab.Id);ForgetMemoryTarget(tab.Id);secureNavigations.Remove(tab.Id);tabPreviews.Remove(tab.Id);
                    errors[tab.Id]="The webpage process stopped. Select Try again to reload it.";
                    if(kind==CoreWebView2ProcessFailedKind.BrowserProcessExited){DiscardPopupSpare();environmentTask=null;environment=null;}
                    if(!lockedSpace&&Active.Id==tab.Id)RefreshChrome(false);
                }));
            };
            // NewWindow must receive a fresh, never-navigated WebView. Navigation
            // is performed by the engine after native NewWindow assignment.
            if(popupOpener==null&&Address.IsWeb(tab.Url))core.Navigate(tab.Url);
            if(!lockedSpace&&Active.Id==tab.Id)RefreshChrome(false);
        }
        catch(Exception ex){if(!OwnsLiveView(tab)||epoch!=viewEpoch)return;if(view!=null&&views.TryGetValue(tab.Id,out var current)&&ReferenceEquals(current,view)){views.Remove(tab.Id);DisposeView(view);}if(popupOpener==null)environmentTask=null;navigationActivity.Forget(tab.Id);ForgetMemoryTarget(tab.Id);RefreshMemoryTargets();errors[tab.Id]="Unable to start the browser engine. Check that Microsoft Edge WebView2 Runtime is installed.\n\n"+ex.Message;if(!lockedSpace&&Active.Id==tab.Id)RefreshChrome(false);}
    }
    void DiscardPopupSpare()
    {
        var child=popupSpare;
        popupSpare=null;popupSpareCore=null;popupSpareGeneration=null;
        if(child==null)return;
        pendingPopups.Remove(child.Id);
        if(views.Remove(child.Id,out var abandoned))DisposeView(abandoned);
        navigationActivity.Forget(child.Id);ForgetMemoryTarget(child.Id);
        favicons.Remove(child.Id);secureNavigations.Remove(child.Id);errors.Remove(child.Id);certificateBlocked.Remove(child.Id);tabPreviews.Remove(child.Id);
    }

    void QueuePopupWarm(BrowserTab opener,CoreWebView2 core)
    {
        if(popupWarmQueued||closing||lockedSpace||environmentTask==null||
            (popupSpare!=null&&ReferenceEquals(popupSpareGeneration,environmentTask)))return;
        var epoch=viewEpoch;var workspace=Work;
        popupWarmQueued=true;
        Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(async ()=>
        {
            // Never clear a newer Space's queue flag after a switch.
            if(epoch!=viewEpoch||!ReferenceEquals(Work,workspace))return;
            popupWarmQueued=false;
            if(closing||lockedSpace||Work.ActiveTab!=opener.Id||!OwnsLiveView(opener)||
                !views.TryGetValue(opener.Id,out var parent)||!ReferenceEquals(parent.CoreWebView2,core)||
                errors.ContainsKey(opener.Id)||environmentTask==null)return;
            if(popupSpare!=null&&ReferenceEquals(popupSpareGeneration,environmentTask))return;
            DiscardPopupSpare();
            var generation=environmentTask;
            var child=new BrowserTab{Url="about:blank",Title="Loading…"};
            popupSpare=child;popupSpareGeneration=generation;pendingPopups.Add(child.Id);
            try
            {
                // Hidden, not Collapsed: the WPF composition control needs layout
                // before initialization. It has no Source, is never navigated and
                // cannot be focused, persisted, slept, downloaded from or used.
                await CreateView(child,epoch,core);
                if(popupSpare!=child)return;
                if(epoch!=viewEpoch||closing||lockedSpace||!ReferenceEquals(Work,workspace)||
                    !ReferenceEquals(environmentTask,generation)||errors.ContainsKey(child.Id)||
                    !views.TryGetValue(child.Id,out var view)||view.CoreWebView2 is not CoreWebView2 target)
                {DiscardPopupSpare();return;}
                popupSpareCore=target;
            }
            catch(Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);
                if(popupSpare==child)DiscardPopupSpare();
            }
        }));
    }

    void RequestPopup(BrowserTab opener,CoreWebView2 core,CoreWebView2NewWindowRequestedEventArgs request,Func<bool> current)
    {
        var uri=request.Uri;var epoch=viewEpoch;var workspace=Work;
        // All validation here is in-memory. In particular do not call
        // EnsureCoreWebView2Async, change profile settings, capture previews,
        // await a deferral, or navigate while the opener's script is blocked.
        var child=popupSpare;var target=popupSpareCore;
        bool ready=child!=null&&target!=null&&environmentTask!=null&&
            ReferenceEquals(popupSpareGeneration,environmentTask)&&pendingPopups.Contains(child.Id)&&
            views.ContainsKey(child.Id)&&!errors.ContainsKey(child.Id);
        var route=PopupPolicy.Route(uri,request.IsUserInitiated,current(),Work.ActiveTab==opener.Id,lockedSpace,closing,ready);
        if(route==PopupRoute.Native)
        {
            try{request.NewWindow=target!;}
            catch(Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);
                request.Handled=true;
                // Dispose a rejected target outside the event, never during it.
                popupSpareCore=null;
                Dispatcher.BeginInvoke(new Action(()=>{if(popupSpare==child)DiscardPopupSpare();}));
                route=PopupPolicy.Route(uri,true,current(),Work.ActiveTab==opener.Id,lockedSpace,closing,false);
            }
            if(route==PopupRoute.Native)
            {
                // Only the engine-assigned child can establish an opener.
                // Commit membership before returning, but defer UI/engine work.
                child!.Url=PopupPolicy.InitialUrl(uri);
                workspace.Tabs.Insert(workspace.Tabs.IndexOf(opener)+1,child);
                pendingPopups.Remove(child.Id);popupParents[child.Id]=opener.Id;
                popupSpare=null;popupSpareCore=null;popupSpareGeneration=null;
                Dispatcher.BeginInvoke(new Action(async ()=>
                {
                    if(epoch!=viewEpoch||closing||lockedSpace||!ReferenceEquals(Work,workspace)||!workspace.Tabs.Contains(child))return;
                    if(Work.ActiveTab==opener.Id)await SelectTab(child);
                    else {RenderTabs();QueueSave();RefreshMemoryTargets();}
                }));
                return;
            }
        }
        request.Handled=true;
        if(route!=PopupRoute.OrdinaryTab)return;
        // Immediate, bounded fallback for a cold or failed spare. This does
        // not claim a native opener relationship, but normal web links work.
        Dispatcher.BeginInvoke(new Action(async ()=>
        {
            if(epoch==viewEpoch&&!closing&&!lockedSpace&&ReferenceEquals(Work,workspace)&&
                current()&&Work.ActiveTab==opener.Id&&Address.IsWeb(uri))
            {
                await AddTab(uri);
                if(current())QueuePopupWarm(opener,core);
            }
        }));
    }
    static bool IsCertificateError(CoreWebView2WebErrorStatus status)=>status is
        CoreWebView2WebErrorStatus.CertificateCommonNameIsIncorrect or CoreWebView2WebErrorStatus.CertificateExpired or
        CoreWebView2WebErrorStatus.ClientCertificateContainsErrors or CoreWebView2WebErrorStatus.CertificateRevoked or
        CoreWebView2WebErrorStatus.CertificateIsInvalid;
    async Task CaptureFavicon(BrowserTab tab,CoreWebView2 core,WebView2CompositionControl view,int epoch)
    {
        bool Current()=>!certificateBlocked.Contains(tab.Id)&&Exists(tab)&&epoch==viewEpoch&&views.TryGetValue(tab.Id,out var registered)&&ReferenceEquals(registered,view);
        if(!Current())return;
        try
        {
            string source=core.Source,theme=siteIcons.Theme;
            if(!Address.IsWeb(source))return;
            using var stream=await core.GetFaviconAsync(CoreWebView2FaviconImageFormat.Png);
            if(!Current()||core.Source!=source||tab.Url!=source||siteIcons.Theme!=theme)return;
            var icon=stream!=null?siteIcons.Remember(source,stream,theme):null;
            if(icon!=null)
            {
                favicons[tab.Id]=icon;
                if(Active.Id==tab.Id)RefreshTitle();
            }
            // A tiny runtime PNG is useful immediately, but does not prevent a
            // higher-resolution, matching site-declared icon in ordinary browsing.
            if(!isPrivate&&(icon==null||SiteIcons.NeedsSharper(icon)))
            {
                var sharper=await siteIcons.Fetch(source);
                if(sharper==null||!Current()||core.Source!=source||tab.Url!=source||siteIcons.Theme!=theme)return;
                favicons[tab.Id]=sharper;
                if(Active.Id==tab.Id)RefreshTitle();
            }
        }catch(Exception ex){System.Diagnostics.Debug.WriteLine(ex);}
    }
    void ReloadActive()
    {
        if(lockedSpace)return;
        if(errors.ContainsKey(Active.Id)){_ = Retry();return;}
        if(Core!=null)Core.Reload();
    }
    async Task Retry()
    {
        if(lockedSpace)return;var tab=Active;var epoch=viewEpoch;
        if(!errors.Remove(tab.Id))return; // Repeated clicks must not dispose a new view.
        if(initializing.TryGetValue(tab.Id,out var ongoing))await ongoing;
        if(!Exists(tab)||epoch!=viewEpoch)return;
        popupParents.Remove(tab.Id);navigationActivity.Forget(tab.Id);ForgetMemoryTarget(tab.Id);if(views.Remove(tab.Id,out var v)){DisposeView(v);}
        certificateBlocked.Remove(tab.Id);
        DiscardPopupSpare();environmentTask=null;environment=null;
        favicons.Remove(tab.Id);
        if(Active.Id==tab.Id)RefreshChrome(false);
        await EnsureView(tab);
    }
    async Task NavigateInput(string input){if(lockedSpace||closing)return;var epoch=viewEpoch;var url=Address.Interpret(input);if(url==null){if(!string.IsNullOrWhiteSpace(input))MessageBox.Show(this,"Ash supports HTTP and HTTPS web addresses. Other URL schemes are blocked.","Ash");return;}var tab=Active;secureNavigations.Remove(tab.Id);tab.Url=url;tab.Title="Loading…";Keyboard.ClearFocus();if(certificateBlocked.Contains(tab.Id)){await Retry();QueueSave();return;}errors.Remove(tab.Id);RefreshChrome(true);var prior=views.TryGetValue(tab.Id,out var v)&&v.CoreWebView2!=null;await EnsureView(tab);if(epoch!=viewEpoch||!Exists(tab))return;if(prior&&views.TryGetValue(tab.Id,out var existing)&&existing.CoreWebView2!=null)existing.CoreWebView2.Navigate(url);if(Active.Id==tab.Id)ActiveView?.Focus();QueueSave();}
    void RefreshAddress(bool force=false)
    {
        address.IsEnabled=!lockedSpace;
        if(lockedSpace){address.Text="";addressDisplay.Inlines.Clear();addressDisplay.Inlines.Add(new System.Windows.Documents.Run("Space locked"){Foreground=Muted});addressDisplay.Visibility=Visibility.Visible;AshVisuals.CenterTooltip(address,"Space locked");addressGlyph.Content=Glyph("lock",Muted,14);return;}

        if(force||!address.IsKeyboardFocusWithin)address.Text=Active.Url;
        AshVisuals.CenterTooltip(address,Active.Url.Length>0?Active.Url:"Enter full web address or search");
        bool editing=address.IsKeyboardFocusWithin;
        address.Foreground=editing?Text:Brushes.Transparent;
        addressDisplay.Visibility=editing?Visibility.Collapsed:Visibility.Visible;
        addressDisplay.Inlines.Clear();
        if(Uri.TryCreate(Active.Url,UriKind.Absolute,out var uri)&&Address.IsWeb(Active.Url))
        {
            var blocked=certificateBlocked.Contains(Active.Id);
            var secure=uri.Scheme=="https"&&secureNavigations.Contains(Active.Id)&&!errors.ContainsKey(Active.Id);
            // A successful HTTPS navigation is not a comprehensive
            // certificate/mixed-content/phishing assessment. Do not imply safety.
            addressGlyph.Content=Glyph(blocked?"info":"globe",Dim,14);
            if(blocked)AshVisuals.CenterTooltip(address,"Certificate not trusted — connection blocked\n"+Active.Url);
            else if(secure)AshVisuals.CenterTooltip(address,"HTTPS connection (not a site safety guarantee)\n"+Active.Url);
            // Keep the full actual origin visible, including port and scheme for HTTP.
            string origin=(uri.Scheme=="https"&&!blocked?"":uri.Scheme+"://")+uri.Authority;
            addressDisplay.Inlines.Add(new System.Windows.Documents.Run(origin){Foreground=B("#e2e5ed"),FontWeight=FontWeights.Medium});
            var suffix=uri.PathAndQuery+uri.Fragment;
            if(suffix!="/")addressDisplay.Inlines.Add(new System.Windows.Documents.Run("   "+suffix){Foreground=B("#9296a4")});
        }
        else
        {
            addressGlyph.Content=Glyph("search",B("#a7aab6"),14);
            addressDisplay.Inlines.Add(new System.Windows.Documents.Run(PopupPolicy.IsBlank(Active.Url)?"about:blank":"Search or enter address"){Foreground=B("#b5b8c6")});
        }
    }
    void RefreshTitle()
    {
        if(lockedSpace){pageTitle.Text="Locked Space";AshVisuals.CenterTooltip(pageTitle,"Locked Space",false);titleIcon.Content=null;titleIcon.Visibility=Visibility.Collapsed;return;}
        pageTitle.Text=isPrivate?"Private · "+Active.Title:Active.Title;AshVisuals.CenterTooltip(pageTitle,Active.Title,false);
        var source=certificateBlocked.Contains(Active.Id)?null:favicons.GetValueOrDefault(Active.Id)??siteIcons.Find(Active.Url);
        titleIcon.Content=source==null?null:FaviconPresentation.Create(source,14,siteIcons.NeedsContrastPlate(source)?siteIcons.ContrastPlate:null);
        titleIcon.Visibility=source==null?Visibility.Collapsed:Visibility.Visible;
    }
    void RefreshNavigation(){loadTrace.SetProgress(Work.ActiveTab,lockedSpace,fullscreenTab!=null?null:navigationActivity.Progress(Work.ActiveTab,lockedSpace),BrowserPalette.Color("#b0a0ff",state.Appearance));if(lockedSpace){back.IsEnabled=forward.IsEnabled=reload.IsEnabled=star.IsEnabled=false;return;}back.IsEnabled=!certificateBlocked.Contains(Active.Id)&&Core?.CanGoBack==true;forward.IsEnabled=!certificateBlocked.Contains(Active.Id)&&Core?.CanGoForward==true;reload.IsEnabled=Core!=null||errors.ContainsKey(Active.Id);star.IsEnabled=!isPrivate&&!certificateBlocked.Contains(Active.Id)&&Address.IsWeb(Active.Url);star.Background=ShortcutTree.Sites(state.Bookmarks).Any(b=>b.Url==Active.Url)?Selected:Brushes.Transparent;}
    void RefreshChrome(bool force)
    {
        if(lockedSpace)
        {
            ConcealLockedViews();DismissMenu();shelf.Visibility=Visibility.Collapsed;newTab.Visibility=Visibility.Collapsed;error.Visibility=Visibility.Collapsed;
            RefreshAddress(true);RefreshTitle();RefreshNavigation();RenderTabs();chromeRoot.IsHitTestVisible=false;chromeRoot.IsEnabled=false;chromeRoot.Visibility=Visibility.Hidden;
            shelfFrost.SetEnabled(false);toolbarFrost.SetEnabled(false);
            lockOverlay.ShowSpace(Work.Name,state.Appearance);return;
        }
        chromeRoot.Visibility=Visibility.Visible;chromeRoot.IsEnabled=true;chromeRoot.IsHitTestVisible=true;lockOverlay.HideWall();
        shelfFrost.SetEnabled(state.Appearance.GlassEnabled&&fullscreenTab==null);toolbarFrost.SetEnabled(state.Appearance.GlassEnabled&&fullscreenTab==null);
        bool blank=string.IsNullOrEmpty(Active.Url)&&!certificateBlocked.Contains(Active.Id);bool enteringBlank=blank&&newTab.Visibility!=Visibility.Visible;
        newTab.Visibility=blank?Visibility.Visible:Visibility.Collapsed;shelf.Visibility=blank&&!isPrivate&&fullscreenTab==null?Visibility.Visible:Visibility.Collapsed;
        if(enteringBlank){RenderShortcuts();AshVisuals.Appear(newTab,0);AshVisuals.Appear(shelf,6);}
        error.Visibility=errors.TryGetValue(Active.Id,out var message)?Visibility.Visible:Visibility.Collapsed;errorText.Text=message??"";
        errorHeading.Text="Certificate not trusted";errorHeading.Visibility=certificateBlocked.Contains(Active.Id)&&message!=null?Visibility.Visible:Visibility.Collapsed;
        RefreshAddress(force);RefreshTitle();RefreshNavigation();RenderTabs();
    }
    void ToggleBookmark(){if(lockedSpace||isPrivate||!Address.IsWeb(Active.Url))return;var found=ShortcutTree.Sites(state.Bookmarks).FirstOrDefault(b=>b.Url==Active.Url);if(found==null)state.Bookmarks.Add(new(){Title=Active.Title,Url=Active.Url});else ShortcutTree.Remove(state.Bookmarks,found);RefreshNavigation();QueueSave();}
    record MenuEntry(string Label,Action Action,string? Shortcut=null,string? Icon=null);
    static MenuItem Item(string label,Action action,string? shortcut=null,string? icon=null){var item=new MenuItem{Header=Label(label,12,Text,FontWeights.Normal),Foreground=Text,InputGestureText=shortcut?.ToUpperInvariant()??""};if(icon!=null)item.Icon=Glyph(icon,Muted,16);System.Windows.Automation.AutomationProperties.SetName(item,label);item.Click+=(_,_)=>action();return item;}
    static ContextMenu Menu(params MenuEntry[] entries){var m=AshVisuals.Menu();foreach(var entry in entries)m.Items.Add(Item(entry.Label,entry.Action,entry.Shortcut,entry.Icon));return m;}
    void DismissMenu(){HideTabPreview();if(openMenu!=null)openMenu.IsOpen=false;openMenu=null;openMenuAnchor=null;}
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
        var m=Menu();
        if(!lockedSpace)m.Items.Add(Item("New tab",()=>_ = AddTab(),"Ctrl+T","plus"));
        m.Items.Add(Item("New window",()=>NextMenu(()=>session.NewWindow(false)),"Ctrl+N","window"));
        m.Items.Add(Item("New private window",()=>NextMenu(()=>session.NewWindow(true)),"Ctrl+Shift+N","private"));
        m.Items.Add(AshVisuals.Divider());
        m.Items.Add(Item("Toggle sidebar",()=>SetSidebar(!sidebarOpen),"Ctrl+B","sidebar"));
        if(!isPrivate)
        {
            m.Items.Add(Item("Create space",()=>NextMenu(CreateWorkspace),null,"folder"));
            if(!lockedSpace&&Address.IsWeb(Active.Url))m.Items.Add(Item("Add current page to shortcuts",()=>{state.Shortcuts.Add(new(){Title=Active.Title,Url=Active.Url});RenderShortcuts();QueueSave();},null,"star"));
            if(!lockedSpace)m.Items.Add(Item("Bookmarks",()=>NextMenu(()=>ShowBookmarks(anchor)),null,"star"));
            if(!lockedSpace)m.Items.Add(Item("History",()=>NextMenu(ShowHistory),"Ctrl+H","history"));
            if(!lockedSpace)m.Items.Add(Item("Password saver",()=>NextMenu(()=>_ = ShowPasswords()),null,"key"));
        }
        m.Items.Add(Item("Downloads",()=>NextMenu(()=>ShowDownloads(download)),"Ctrl+J","download"));
        m.Items.Add(AshVisuals.Divider());
        m.Items.Add(Item("Change appearance",()=>NextMenu(ShowAppearance),null,"palette"));
        if(!isPrivate&&!lockedSpace)m.Items.Add(Item("Performance",()=>NextMenu(ShowPerformance),null,"play"));
        if(!isPrivate&&!lockedSpace)m.Items.Add(Item("Set as default browser",()=>NextMenu(OpenDefaultSettings),null,"globe"));
        if(!isPrivate&&!lockedSpace)m.Items.Add(Item("Setup tour",()=>NextMenu(ShowSetupTour),null,"info"));
        m.Items.Add(Item("Check for updates",()=>NextMenu(ShowUpdates),null,"reload"));
        m.Items.Add(Item("About Ash Browser",()=>NextMenu(()=>new AboutWindow(this).ShowDialog()),"v"+typeof(MainWindow).Assembly.GetName().Version!.ToString(3),"info"));
        OpenMenu(m,anchor);
    }
    void OpenDefaultSettings()
    {
        DismissMenu();
        try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(DefaultBrowserContract.SettingsUri){UseShellExecute=true});}
        catch
        {
            try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("ms-settings:defaultapps"){UseShellExecute=true});}
            catch(Exception ex){MessageBox.Show(this,"Open Windows Settings > Apps > Default apps and choose Ash Browser.\n"+ex.Message,"Ash");}
        }
    }
    void ShowPerformance()
    {
        if(isPrivate||lockedSpace)return;
        DismissMenu();
        var dialog=new PerformanceWindow(this,state.SleepInactiveTabs);
        if(dialog.ShowDialog()!=true)return;
        state.SleepInactiveTabs=dialog.SleepInactiveTabs;Save();session.RefreshPerformance();
    }
    internal void RefreshPerformanceFromSession()=>RefreshMemoryTargets();
    void ShowHistory()
    {
        if(isPrivate||lockedSpace)return;
        var window=new HistoryWindow(this,state,activeWorkspace,!lockedSpace);
        bool open=window.ShowDialog()==true;if(window.Changed)Save();if(open&&window.SelectedUrl!=null)_ = AddTab(window.SelectedUrl);
    }
    async Task ShowPasswords()
    {
        if(isPrivate||lockedSpace||closing)return;
        var epoch=viewEpoch;await EnsureView(Active);
        if(epoch!=viewEpoch||closing||lockedSpace)return;
        var profile=Core?.Profile;
        if(profile==null){MessageBox.Show(this,"The browser engine is not ready. Try opening a page first.","Password saver");return;}
        var dialog=new PasswordWindow(this,profile,state.PasswordSavingEnabled);
        if(dialog.ShowDialog()==true)
        {
            try{profile.IsPasswordAutosaveEnabled=dialog.SavingEnabled;state.PasswordSavingEnabled=dialog.SavingEnabled;Save();}
            catch(Exception ex){MessageBox.Show(this,"The browser engine could not change password saving. Your previous preference has been retained.\n"+ex.Message,"Ash");}
        }
    }
    void ShowUpdates()
    {
        var current=typeof(MainWindow).Assembly.GetName().Version!;
        var dialog=new UpdateWindow(this,directory,new Version(current.Major,current.Minor,current.Build));
        if(dialog.ShowDialog()==true)session.CloseAllForUpdate();
    }
    void ApplyWallpaper()
    {
        wallpaper=WallpaperFiles.Load(directory,state.Appearance.Wallpaper);
        newTab.Background=wallpaper!=null?
            new ImageBrush(wallpaper){Stretch=Stretch.UniformToFill}:AshVisuals.NewTabBackground(state.Appearance);
        greetingSurface.Background=Brushes.Transparent;greetingSurface.Padding=new Thickness(0);
        bool darkText=wallpaper!=null?WallpaperContrast.UseDarkInk(wallpaper):state.Appearance.Theme=="Light";
        var ink=darkText?new SolidColorBrush(Color.FromRgb(26,28,35)):new SolidColorBrush(Color.FromRgb(247,246,251));
        greetingTitle.Foreground=ink;greetingTagline.Foreground=wallpaper==null?Muted:ink;
        // Recolor the approved flame silhouette, without the app icon's charcoal rounded square.
        if(wallpaper==null)greetingIcon.Source=AshBrand.Icon;
        else greetingIcon.Source=AshBrand.Flame(ink);
        foreach(var element in new FrameworkElement[]{greetingIcon,greetingTitle,greetingTagline})
            element.Effect=wallpaper!=null?new System.Windows.Media.Effects.DropShadowEffect{Color=darkText?Colors.White:Colors.Black,Opacity=.65,BlurRadius=8,ShadowDepth=1.2,Direction=270}:null;
    }
    void ApplyGlassTreatment()
    {
        bool glass=state.Appearance.GlassEnabled;
        shelfFrost.SetEnabled(glass&&!lockedSpace&&fullscreenTab==null);toolbarFrost.SetEnabled(glass&&!lockedSpace&&fullscreenTab==null);
        AshVisuals.ApplyGlassSurface(toolbar,state.Appearance,false);
        AshVisuals.ApplyGlassSurface(shelf,state.Appearance,true);
        toolbar.BorderThickness=glass?new Thickness(1):new Thickness(0);
        toolbar.Padding=glass?new Thickness(6,5,6,5):new Thickness(7,6,7,6);
        shelf.BorderThickness=glass?new Thickness(1):new Thickness(0);shelf.Padding=new Thickness(0,glass?13:14,0,0);
    }
    public void RefreshAppearanceFromSession()
    {
        if(closing)return;
        if(isPrivate)state.Appearance=session.State.Appearance.Copy();
        var hwnd=new WindowInteropHelper(this).Handle;if(hwnd!=IntPtr.Zero)WindowPlacement.ApplyAppearance(hwnd,state.Appearance.Theme=="Light",fullscreenTab!=null);
        bool schemeChanged=siteIcons.Theme!=state.Appearance.Theme;
        siteIcons.SetTheme(state.Appearance.Theme);
        if(schemeChanged)
        {
            favicons.Clear();
            foreach(var (_,view) in views.ToArray())if(view.CoreWebView2 is CoreWebView2 core)
                try{core.Profile.PreferredColorScheme=state.Appearance.Theme=="Light"?CoreWebView2PreferredColorScheme.Light:CoreWebView2PreferredColorScheme.Dark;}catch(Exception ex){System.Diagnostics.Debug.WriteLine(ex);}
            // WebView2 raises FaviconChanged when sites switch icons. Also ask once after the
            // runtime applies its preferred scheme, for sites whose favicon URI stays unchanged.
            var epoch=viewEpoch;
            var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(450)};
            timer.Tick+=(_,_)=>{
                timer.Stop();if(closing||lockedSpace||epoch!=viewEpoch)return;
                foreach(var tab in Work.Tabs.ToArray())if(views.TryGetValue(tab.Id,out var v)&&v.CoreWebView2 is CoreWebView2 core)_ = CaptureFavicon(tab,core,v,epoch);
            };timer.Start();
        }
        ApplyWallpaper();ApplyGlassTreatment();BuildSidebar();SetSidebar(sidebarOpen);RenderShortcuts();RefreshChrome(true);
    }
    void ShowSetupTour()
    {
        if(isPrivate||lockedSpace)return;
        var tour=new OnboardingWindow(session,true){Owner=this,WindowStartupLocation=WindowStartupLocation.CenterOwner};
        try{tour.ShowDialog();}
        finally{session.RefreshAppearance();}
    }
    void ShowAppearance()
    {
        var dialog=new BrowserAppearanceWindow(this,directory,session.State.Appearance);
        if(dialog.ShowDialog()!=true)return;
        session.State.Appearance=dialog.Result;session.RefreshAppearance();if(!isPrivate)Save();else session.SaveAppearance(this);
    }
    void ShowExtensions(Button anchor)
    {
        var m=Menu();MenuHeading(m,"Extensions",isPrivate?"Unavailable in private windows":"Manage locally installed extensions");
        if(!isPrivate&&!lockedSpace)
        {
            m.Items.Add(Item("Manage extensions",()=>NextMenu(()=>_ = ShowExtensionManager()),null,"extensions"));
            m.Items.Add(AshVisuals.Divider());
            m.Items.Add(Item("Browse Chrome Web Store",()=>_ = AddTab("https://chromewebstore.google.com/"),null,"globe"));
            m.Items.Add(Item("Browse Edge Add-ons",()=>_ = AddTab("https://microsoftedge.microsoft.com/addons/"),null,"globe"));
            m.Items.Add(new MenuItem{Header=new TextBlock{Text="Catalog browsing only; load unpacked folders in the manager.",TextWrapping=TextWrapping.Wrap,MaxWidth=248,Foreground=Muted},IsEnabled=false});
        }
        OpenMenu(m,anchor);
    }
    async Task ShowExtensionManager()
    {
        if(isPrivate||lockedSpace||closing)return;
        var epoch=viewEpoch;await EnsureView(Active);
        if(epoch!=viewEpoch||closing||lockedSpace)return;
        var profile=Core?.Profile;
        if(profile==null||profile.IsInPrivateModeEnabled){MessageBox.Show(this,"The browser engine is not ready. Try opening a page first.","Extensions");return;}
        new ExtensionsWindow(this,profile).ShowDialog();
    }
    void DownloadsChanged()
    {
        if(closing)return;
        RefreshMemoryTargets();RefreshDownloadBadge();QueueSave();
    }
    void RefreshDownloadBadge()
    {
        if(closing)return;
        int active=lockedSpace?0:downloads.Visible(activeWorkspace,true).Count(downloads.CanCancel);
        downloadBadge.Visibility=active==0?Visibility.Collapsed:Visibility.Visible;downloadCount.Text=active>9?"9+":active.ToString();
    }
    void ShowDownloads(Button anchor)
    {
        if(lockedSpace||closing)return;
        var m=Menu();MenuHeading(m,"Downloads",isPrivate?"Private session":"Latest downloads");
        var refresh=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(350)};
        var rows=new List<(DownloadRecord Record,TextBlock Status,MenuItem Cancel)>();
        void Build()
        {
            while(m.Items.Count>2)m.Items.RemoveAt(m.Items.Count-1);
            rows.Clear();
            foreach(var d in DownloadHistory.Recent(downloads.Visible(activeWorkspace,true)))
            {
                if(rows.Count>0)m.Items.Add(AshVisuals.Divider());
                var panel=new StackPanel();var name=Label(d.FileName,12,Text,FontWeights.Medium);name.TextTrimming=TextTrimming.CharacterEllipsis;name.MaxWidth=278;panel.Children.Add(name);
                var status=Label(downloads.Status(d),10,Muted,FontWeights.Normal);status.Margin=new Thickness(0,4,0,0);panel.Children.Add(status);
                m.Items.Add(new MenuItem{Header=panel,IsEnabled=false,ToolTip=d.FilePath});
                var cancel=Item("Cancel download",()=>downloads.Cancel(d));cancel.Visibility=downloads.CanCancel(d)?Visibility.Visible:Visibility.Collapsed;m.Items.Add(cancel);rows.Add((d,status,cancel));
            }
            if(rows.Count==0)m.Items.Add(new MenuItem{Header="No downloads yet",IsEnabled=false});
            m.Items.Add(AshVisuals.Divider());
            m.Items.Add(Item("See all downloads",()=>NextMenu(ShowAllDownloads),null,"right"));
        }
        void OnChanged()
        {
            if(!m.IsOpen)return;
            m.Dispatcher.BeginInvoke(new Action(()=>{if(m.IsOpen)Build();}));
        }
        refresh.Tick+=(_,_)=>{foreach(var r in rows){r.Status.Text=downloads.Status(r.Record);r.Cancel.Visibility=downloads.CanCancel(r.Record)?Visibility.Visible:Visibility.Collapsed;}};
        m.Closed+=(_,_)=>{refresh.Stop();downloads.Changed-=OnChanged;};
        m.Opened+=(_,_)=>{downloads.Changed+=OnChanged;refresh.Start();};
        Build();OpenMenu(m,anchor);
    }
    void ShowAllDownloads()
    {
        if(!lockedSpace&&!closing)new DownloadsWindow(this,downloads,activeWorkspace,isPrivate).ShowDialog();
    }
    void RenderShortcuts(bool force=true)
    {
        if(isPrivate||lockedSpace||closing){shortcuts.Children.Clear();lastDockLayout=null;shelf.Visibility=Visibility.Collapsed;return;}
        if(!string.IsNullOrEmpty(Active.Url))return;
        var layout=ShortcutDockLayout.Calculate(state.Shortcuts.Count,toolbar.Width);
        if(!force&&lastDockLayout==layout)return;
        if(openMenuAnchor!=null&&IsInside(openMenuAnchor,shortcuts))DismissMenu();lastDockLayout=layout;shelf.Width=layout.Width;shortcuts.Children.Clear();
        foreach(var s in state.Shortcuts.Take(layout.VisibleCount))shortcuts.Children.Add(ShortcutTile(s));
        var add=IconButton("plus","Add shortcut or folder",()=>{},46,42);add.Template=TileSkin;add.Background=B("#373a42");add.Content=Glyph("plus",B("#daddf0"),22);add.Click+=(_,_)=>OpenMenu(Menu(new("Add website",()=>NextMenu(()=>AddShortcut(null))),new("Create shortcut folder",()=>NextMenu(()=>{DismissMenu();var name=Prompt("Shortcut folder","Folder name");if(string.IsNullOrWhiteSpace(name))return;state.Shortcuts.Add(new(){Title=name.Trim(),Children=[]});RenderShortcuts();QueueSave();})),new("Manage shortcuts",()=>NextMenu(()=>ManageCollection(false)))),add);shortcutDrag.Bind(add,state.Shortcuts,null,true,OnShortcutsChanged,false);shortcuts.Children.Add(add);
        if(layout.Overflow)
        {
            var more=IconButton("menu","More shortcuts",()=>{},46,42);more.Template=TileSkin;more.Background=Hover;more.Content=Glyph("menu",Text,23);
            more.Click+=(_,_)=>{var menu=Menu();MenuHeading(menu,"More shortcuts");foreach(var s in state.Shortcuts.Skip(layout.VisibleCount)){menu.Items.Add(CollectionMenuRow(s,more,state.Shortcuts));}menu.Items.Add(AshVisuals.Divider());menu.Items.Add(Item("Manage shortcuts",()=>NextMenu(()=>ManageCollection(false)),null,"folder"));OpenMenu(menu,more);};shortcuts.Children.Add(more);
        }
        for(int i=0;i<shortcuts.Children.Count;i++)if(shortcuts.Children[i] is FrameworkElement tile)tile.Margin=new Thickness(i==0?0:ShortcutDockLayout.Gap,0,0,0);
    }
    void OnShortcutsChanged(){RenderShortcuts();RefreshNavigation();QueueSave();}
    void ManageCollection(bool bookmarks)
    {
        if(isPrivate||lockedSpace)return;DismissMenu();
        var dialog=new ShortcutManagerWindow(this,bookmarks?"Bookmarks":"Shortcuts",bookmarks?state.Bookmarks:state.Shortcuts,(url,size)=>SiteIcon(url,size),OnShortcutsChanged);
        if(dialog.ShowDialog()==true&&dialog.SelectedUrl!=null){if(bookmarks)_=AddTab(dialog.SelectedUrl);else _=NavigateInput(dialog.SelectedUrl);}
        OnShortcutsChanged();
    }
    MenuItem CollectionMenuRow(Shortcut site,FrameworkElement anchor,List<Shortcut> root)
    {
        var entry=Item(site.Title+(site.Children!=null?"   ›":""),()=>{
            if(site.Children!=null)NextMenu(()=>ShowCollectionFolder(site,anchor,root));
            else if(ReferenceEquals(root,state.Bookmarks))_=AddTab(site.Url);else _=NavigateInput(site.Url);
        });
        entry.Icon=site.Children!=null?Glyph("folder",Muted,16):SiteIcon(site.Url,16);
        shortcutDrag.Bind(entry,root,site,false,()=>{
            OnShortcutsChanged();DismissMenu();
            if(ReferenceEquals(root,state.Bookmarks))ShowBookmarks(anchor);
        });
        return entry;
    }
    void ShowBookmarks(FrameworkElement anchor)
    {
        var menu=Menu();MenuHeading(menu,"Bookmarks");
        foreach(var site in state.Bookmarks)menu.Items.Add(CollectionMenuRow(site,anchor,state.Bookmarks));
        if(state.Bookmarks.Count==0)menu.Items.Add(new MenuItem{Header="No bookmarks yet",IsEnabled=false});
        menu.Items.Add(AshVisuals.Divider());menu.Items.Add(Item("Manage bookmarks",()=>NextMenu(()=>ManageCollection(true)),null,"folder"));
        OpenMenu(menu,anchor);
    }
    void ShowCollectionFolder(Shortcut folder,FrameworkElement anchor,List<Shortcut> root)
    {
        var menu=Menu();MenuHeading(menu,folder.Title);
        foreach(var site in folder.Children!.ToList())menu.Items.Add(CollectionMenuRow(site,anchor,root));
        if(folder.Children!.Count==0)menu.Items.Add(new MenuItem{Header="No saved sites in this folder",IsEnabled=false});
        menu.Items.Add(AshVisuals.Divider());
        bool bookmarks=ReferenceEquals(root,state.Bookmarks);
        if(!bookmarks)menu.Items.Add(Item("Add site",()=>NextMenu(()=>AddShortcut(folder))));
        menu.Items.Add(Item(bookmarks?"Manage bookmarks":"Manage shortcuts",()=>NextMenu(()=>ManageCollection(bookmarks)),null,"folder"));
        OpenMenu(menu,anchor);
    }
    void ShowFolder(Shortcut folder,FrameworkElement anchor)=>ShowCollectionFolder(folder,anchor,state.Shortcuts);
    ContextMenu ShortcutMenu(Shortcut s)
    {
        var cm=Menu(new MenuEntry("Manage shortcuts",()=>NextMenu(()=>ManageCollection(false)),null,"folder"),new MenuEntry("Remove shortcut",()=>{
            if(s.Children?.Count>0&&!ConfirmAshDialog.Ask(this,"Remove folder","Remove the folder and the saved links inside it?","Remove"))return;
            if(ShortcutTree.Remove(state.Shortcuts,s))OnShortcutsChanged();
        }));
        if(s.Children==null)foreach(var folder in state.Shortcuts.Where(x=>x.Children!=null).ToList())cm.Items.Add(Item("Move to "+folder.Title,()=>{if(ShortcutTree.Move(state.Shortcuts,s,folder,ShortcutDrop.Inside))OnShortcutsChanged();}));
        return cm;
    }
    Button ShortcutTile(Shortcut s)
    {
        var button=new Button{Width=46,Height=42,HorizontalContentAlignment=HorizontalAlignment.Center,Background=Hover,Template=TileSkin,ToolTip=s.Title,Foreground=Text,Cursor=Cursors.Hand};
        AshVisuals.CenterTooltip(button,s.Title);System.Windows.Automation.AutomationProperties.SetName(button,s.Title);
        if(s.Children!=null)
        {
            var mini=new UniformGrid{Columns=2,Rows=2,Width=30,Height=30};
            for(int i=0;i<4;i++){var c=s.Children.ElementAtOrDefault(i);mini.Children.Add(new Border{Background=c==null?Subtle:Brushes.Transparent,CornerRadius=new CornerRadius(2.8),Margin=new Thickness(1),Child=c==null?null:SiteIcon(c.Url,12)});}
            button.Content=mini;button.Click+=(_,_)=>ShowFolder(s,button);
        }
        else
        {
            button.Content=SiteIcon(s.Url,24);button.Click+=(_,_)=>_ = NavigateInput(s.Url);
        }
        button.ContextMenuOpening+=(_,e)=>{e.Handled=true;OpenMenu(ShortcutMenu(s),button);};button.ContextMenu=ShortcutMenu(s);shortcutDrag.Bind(button,state.Shortcuts,s,true,OnShortcutsChanged);return button;
    }
    FrameworkElement SiteIcon(string url,double size,bool fetch=true,Guid? tabId=null,bool pinned=false)
    {
        var holder=new ContentControl{Width=size,Height=size,UseLayoutRounding=true,SnapsToDevicePixels=true,HorizontalContentAlignment=HorizontalAlignment.Center,VerticalContentAlignment=VerticalAlignment.Center};
        void Refresh()
        {
            var image=siteIcons.Find(url)??(tabId.HasValue?favicons.GetValueOrDefault(tabId.Value):null);
            if(pinned)image=siteIcons.FindPinned(url,image);
            var dpi=VisualTreeHelper.GetDpi(holder);
            holder.Content=image==null?Glyph("globe",Muted,size*.82):FaviconPresentation.Create(image,size,siteIcons.NeedsContrastPlate(image)?siteIcons.ContrastPlate:null,pinned?Math.Max(dpi.DpiScaleX,dpi.DpiScaleY):null);
        }
        void Updated(string origin)
        {
            if(!holder.IsLoaded||closing||lockedSpace||!SiteIcons.SameOrigin(origin,url))return;
            if(Dispatcher.CheckAccess())Refresh();else Dispatcher.BeginInvoke((Action)Refresh);
        }
        void MonitorDpiChanged(object sender,DpiChangedEventArgs e)
        {if(holder.IsLoaded&&!closing&&!lockedSpace)Dispatcher.BeginInvoke((Action)Refresh);}
        holder.Loaded+=async(_,_)=>{
            siteIcons.Changed-=Updated;siteIcons.Changed+=Updated;
            if(pinned){DpiChanged-=MonitorDpiChanged;DpiChanged+=MonitorDpiChanged;}
            Refresh();
            if((fetch||pinned)&&!isPrivate&&!lockedSpace)
            {
                var theme=siteIcons.Theme;
                if(pinned)await siteIcons.FetchPinned(url);else await siteIcons.Fetch(url);
                if(holder.IsLoaded&&!closing&&!lockedSpace&&theme==siteIcons.Theme)Refresh();
            }
        };
        holder.Unloaded+=(_,_)=>{siteIcons.Changed-=Updated;if(pinned)DpiChanged-=MonitorDpiChanged;};Refresh();return holder;
    }
    void AddShortcut(Shortcut? folder)
    {
        DismissMenu();
        if(lockedSpace||closing||isPrivate)return;
        var dialog=new ShortcutInputWindow(this,"Add shortcut");
        if(dialog.ShowDialog()!=true||dialog.Result is not Shortcut shortcut)return;
        (folder?.Children??state.Shortcuts).Add(shortcut);RenderShortcuts();QueueSave();
    }
    string? Prompt(string title,string label,string initial="")
    {
        var dialog=new TextPromptWindow(this,title,label,initial);
        return dialog.ShowDialog()==true?dialog.Result:null;
    }
    void Keys(object sender,KeyEventArgs e)
    {
        var k=e.Key==Key.System?e.SystemKey:e.Key;var ctrl=Keyboard.Modifiers.HasFlag(ModifierKeys.Control);var alt=Keyboard.Modifiers.HasFlag(ModifierKeys.Alt);var shift=Keyboard.Modifiers.HasFlag(ModifierKeys.Shift);
        if(lockedSpace)return;
        if(fullscreenTab!=null)
        {
            if(k==Key.Escape){LeaveFullscreen(requestPageExit:true);e.Handled=true;return;}
            if(ctrl&&(k is Key.L or Key.B or Key.J or Key.H or Key.T or Key.Tab or Key.W or Key.N))
                LeaveFullscreen(requestPageExit:true);
        }
        if(ctrl&&k==Key.N)session.NewWindow(shift);
        else if(ctrl&&k==Key.B)SetSidebar(!sidebarOpen);
        else if(ctrl&&k==Key.J)ShowDownloads(download);
        else if(ctrl&&k==Key.H&&!isPrivate)ShowHistory();
        else if(ctrl&&k==Key.L){address.Focus();address.SelectAll();}
        else if(ctrl&&k==Key.T)_ = AddTab();
        else if(ctrl&&k==Key.W)CloseTab(Active);
        else if((ctrl&&k==Key.R)||k==Key.F5)ReloadActive();
        else if(alt&&k==Key.Left){if(!certificateBlocked.Contains(Active.Id)&&Core?.CanGoBack==true)Core.GoBack();}
        else if(alt&&k==Key.Right){if(!certificateBlocked.Contains(Active.Id)&&Core?.CanGoForward==true)Core.GoForward();}
        else if(ctrl&&k==Key.Tab){var index=Work.Tabs.IndexOf(Active);var step=shift?-1:1;_ = SelectTab(Work.Tabs[(index+step+Work.Tabs.Count)%Work.Tabs.Count]);}
        else return;
        e.Handled=true;
    }
}
