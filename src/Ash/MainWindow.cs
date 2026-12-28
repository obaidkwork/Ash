using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shell;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using ShapePath=System.Windows.Shapes.Path;

namespace Ash;
public sealed class MainWindow : Window
{
    static Brush B(string hex) => (Brush)new BrushConverter().ConvertFromString(hex)!;
    static readonly Brush Chrome=B("#212328"), Page=B("#232730"), Bar=B("#27292e"), Shelf=B("#30333a"), Hover=B("#3b3e46"), Selected=B("#424149"), Text=B("#e4e0dc"), Muted=B("#aeb1be"), Dim=B("#898b95");
    static readonly Dictionary<string,string> Symbols = new(){
        ["sidebar"]="M3 4H21V20H3Z M9 4V20", ["back"]="M15 5L8 12L15 19 M8 12H21", ["forward"]="M9 5L16 12L9 19 M3 12H16", ["reload"]="M20 9A8 8 0 1 0 20 16 M20 3V9H14", ["star"]="M12 3L14.7 8.6L21 9.5L16.5 14L17.6 20.5L12 17.5L6.4 20.5L7.5 14L3 9.5L9.3 8.6Z", ["extensions"]="M4 7H8V5A2.5 2.5 0 0 1 13 5V7H17V11H19A2.5 2.5 0 0 1 19 16H17V20H13V18A2.5 2.5 0 0 0 8 18V20H4V15H6A2 2 0 1 0 6 11H4Z", ["download"]="M12 3V15 M7 10L12 15L17 10 M4 16V20H20V16", ["menu"]="M4 7H20 M4 12H20 M4 17H20", ["plus"]="M12 5V19 M5 12H19", ["close"]="M6 6L18 18 M18 6L6 18", ["min"]="M5 12H19", ["max"]="M5 5H19V19H5Z", ["restore"]="M8 5H19V16 M5 8H16V19H5Z", ["chevron"]="M7 9L12 14L17 9", ["right"]="M9 6L15 12L9 18", ["globe"]="M12 3A9 9 0 1 0 12 21A9 9 0 1 0 12 3 M3 12H21 M12 3C6 7 6 17 12 21 M12 3C18 7 18 17 12 21"};
    readonly string directory; readonly StateStore store; readonly BrowserState state; readonly DispatcherTimer saveTimer;
    readonly Dictionary<Guid,WebView2CompositionControl> views=new(); readonly Dictionary<Guid,Task> initializing=new();
    readonly Dictionary<Guid,ImageSource> favicons=new(); readonly Dictionary<Guid,string> errors=new();
    CoreWebView2Environment? environment; Task<CoreWebView2Environment>? environmentTask;
    readonly Grid content=new(), pageViews=new(), side=new(); readonly ColumnDefinition sideColumn=new(){Width=new GridLength(0)};
    readonly StackPanel tabList=new(), shortcuts=new(){Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center};
    readonly TextBlock tabCount=new(), pageTitle=new(), errorText=new(); readonly Image titleIcon=new();
    readonly TextBox address=new(); readonly Border newTab=new(), shelf=new(), error=new(); readonly Border toolbar=new();
    readonly Button back, forward, reload, star, download, maximize, sideToggle;
    bool closing, savingFailed; bool chromeReady;
    Workspace Work => state.Workspaces.First(w=>w.Id==state.ActiveWorkspace);
    BrowserTab Active => Work.Tabs.First(t=>t.Id==Work.ActiveTab);
    WebView2CompositionControl? ActiveView => views.GetValueOrDefault(Active.Id);
    CoreWebView2? Core => ActiveView?.CoreWebView2;
    ImageSource appIcon = new BitmapImage(new Uri("pack://application:,,,/assets/Ash.png"));

    public MainWindow(string directory)
    {
        this.directory=directory; store=new StateStore(directory); state=store.Load();
        saveTimer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(350)}; saveTimer.Tick+=(_,_)=>{saveTimer.Stop();Save();};
        Title="Ash"; Icon=appIcon; Background=Chrome; Foreground=Text; FontFamily=new FontFamily("Segoe UI"); FontSize=12;
        Width=1408;Height=868;MinWidth=720;MinHeight=480;WindowStartupLocation=WindowStartupLocation.CenterScreen; WindowStyle=WindowStyle.None; ResizeMode=ResizeMode.CanResize;
        WindowChrome.SetWindowChrome(this,new WindowChrome{CaptionHeight=0,ResizeBorderThickness=new Thickness(6),GlassFrameThickness=new Thickness(0),CornerRadius=new CornerRadius(0),UseAeroCaptionButtons=false});
        var root=new Grid(); root.RowDefinitions.Add(new RowDefinition{Height=new GridLength(36)});root.RowDefinitions.Add(new RowDefinition()); Content=root;
        var titleBar=new Grid{Background=Chrome,Margin=new Thickness(6,0,4,0)};
        titleBar.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(122)});titleBar.ColumnDefinitions.Add(new ColumnDefinition());titleBar.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(126)});root.Children.Add(titleBar);
        var titleLeft=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};titleBar.Children.Add(titleLeft);
        titleLeft.Children.Add(new Image{Source=appIcon,Width=22,Height=22,Margin=new Thickness(6,0,4,0)});
        sideToggle=IconButton("sidebar","Toggle sidebar (Ctrl+B)",()=>SetSidebar(!state.SidebarOpen),30,28);titleLeft.Children.Add(sideToggle);
        tabCount.Foreground=Dim;tabCount.VerticalAlignment=VerticalAlignment.Center;tabCount.Margin=new Thickness(7,0,0,0);titleLeft.Children.Add(tabCount);
        var titleCenter=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};Grid.SetColumn(titleCenter,1);titleBar.Children.Add(titleCenter);
        titleIcon.Width=14;titleIcon.Height=14;titleIcon.Margin=new Thickness(0,0,7,0);titleCenter.Children.Add(titleIcon);pageTitle.TextTrimming=TextTrimming.CharacterEllipsis;pageTitle.MaxWidth=500;pageTitle.Foreground=Text;titleCenter.Children.Add(pageTitle);
        titleBar.MouseLeftButtonDown+=(_,e)=>{if(e.ChangedButton!=MouseButton.Left||e.OriginalSource is DependencyObject d&&AncestorButton(d))return;if(e.ClickCount==2) ToggleMaximize();else try{DragMove();}catch(InvalidOperationException){}};
        var windowButtons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};Grid.SetColumn(windowButtons,2);titleBar.Children.Add(windowButtons);
        windowButtons.Children.Add(IconButton("min","Minimize",()=>WindowState=WindowState.Minimized,42,34));maximize=IconButton("max","Maximize",ToggleMaximize,42,34);windowButtons.Children.Add(maximize);windowButtons.Children.Add(IconButton("close","Close",Close,42,34));
        StateChanged+=(_,_)=>maximize.Content=Glyph(WindowState==WindowState.Maximized?"restore":"max",Text,14);
        var body=new Grid{Margin=new Thickness(6,0,6,6)};body.ColumnDefinitions.Add(sideColumn);body.ColumnDefinitions.Add(new ColumnDefinition());Grid.SetRow(body,1);root.Children.Add(body);
        side.Background=Chrome;body.Children.Add(side);Grid.SetColumn(content,1);body.Children.Add(content);content.ClipToBounds=true;content.Background=Page;
        // Clip the actual webpage and every overlay to the available content surface.
        content.SizeChanged+=(_,_)=>{content.Clip=new RectangleGeometry(new Rect(0,0,Math.Max(0,content.ActualWidth),Math.Max(0,content.ActualHeight)),10,10);};
        content.Children.Add(pageViews);content.Children.Add(newTab);content.Children.Add(error);content.Children.Add(shelf);content.Children.Add(toolbar);
        newTab.Background=Page; var greeting=new StackPanel{VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center};
        greeting.Children.Add(new Image{Source=appIcon,Width=64,Height=64,Margin=new Thickness(0,0,0,32)});
        greeting.Children.Add(Label("Where to next?",36,Text,FontWeights.Medium,true));var tagline=Label("A little more room for what matters.",14,Muted,FontWeights.Normal,true);tagline.Margin=new Thickness(0,10,0,0);greeting.Children.Add(tagline);newTab.Child=greeting;
        error.Background=Page;error.Visibility=Visibility.Collapsed;var errorStack=new StackPanel{VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center,MaxWidth=460};errorText.FontSize=15;errorText.Foreground=Text;errorText.TextWrapping=TextWrapping.Wrap;errorText.TextAlignment=TextAlignment.Center;errorStack.Children.Add(errorText);errorStack.Children.Add(ActionButton("Try again",()=>_ = Retry(),new Thickness(0,18,0,0)));error.Child=errorStack;
        shelf.Background=Shelf;shelf.CornerRadius=new CornerRadius(14);shelf.Width=656;shelf.MaxWidth=656;shelf.Height=94;shelf.HorizontalAlignment=HorizontalAlignment.Center;shelf.VerticalAlignment=VerticalAlignment.Bottom;shelf.Margin=new Thickness(12,0,12,32);shelf.Padding=new Thickness(14,11,14,27);var scroll=new ScrollViewer{HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,VerticalScrollBarVisibility=ScrollBarVisibility.Disabled,Content=shortcuts};shelf.Child=scroll;
        toolbar.Background=Bar;toolbar.CornerRadius=new CornerRadius(12);toolbar.Width=706;toolbar.MaxWidth=706;toolbar.Height=42;toolbar.HorizontalAlignment=HorizontalAlignment.Center;toolbar.VerticalAlignment=VerticalAlignment.Bottom;toolbar.Margin=new Thickness(12,0,12,16);toolbar.Padding=new Thickness(8,5,8,5);toolbar.Effect=new System.Windows.Media.Effects.DropShadowEffect{BlurRadius=15,ShadowDepth=3,Opacity=.28,Color=Colors.Black};
        content.SizeChanged+=(_,_)=>{toolbar.Width=Math.Min(706,Math.Max(0,content.ActualWidth-24));shelf.Width=Math.Min(656,Math.Max(0,toolbar.Width-50));pageTitle.MaxWidth=Math.Max(40,Math.Min(500,ActualWidth-300));};
        var controls=new DockPanel{LastChildFill=true};toolbar.Child=controls;
        back=IconButton("back","Back (Alt+Left)",()=>{if(Core?.CanGoBack==true)Core.GoBack();},32,32);forward=IconButton("forward","Forward (Alt+Right)",()=>{if(Core?.CanGoForward==true)Core.GoForward();},32,32);reload=IconButton("reload","Reload (Ctrl+R)",ReloadActive,32,32);
        foreach(var b in new[]{back,forward,reload}){DockPanel.SetDock(b,Dock.Left);controls.Children.Add(b);}
        var menu=IconButton("menu","Browser menu",()=>{},34,32);menu.Click+=(_,_)=>ShowMainMenu(menu);
        download=IconButton("download","Downloads",()=>{if(Core!=null)Core.OpenDefaultDownloadDialog();else MessageBox.Show(this,"Open a website to view downloads.","Ash");},34,32);
        var extensions=IconButton("extensions","Extensions (not available in prototype)",()=>MessageBox.Show(this,"Extension management is planned for a later build. Chrome Web Store installations are not supported in this prototype.","Ash"),34,32);
        star=IconButton("star","Bookmark this page",ToggleBookmark,34,32);
        foreach(var b in new[]{menu,download,extensions,star}){DockPanel.SetDock(b,Dock.Right);controls.Children.Add(b);}
        var urlBorder=new Border{CornerRadius=new CornerRadius(7),Background=Hover,Margin=new Thickness(4,0,4,0),Padding=new Thickness(9,0,8,0)};controls.Children.Add(urlBorder);
        var urlDock=new DockPanel();urlBorder.Child=urlDock;var globe=Glyph("globe",Dim,14);globe.Margin=new Thickness(0,0,7,0);DockPanel.SetDock(globe,Dock.Left);urlDock.Children.Add(globe);
        address.Background=Brushes.Transparent;address.Foreground=Text;address.BorderThickness=new Thickness(0);address.VerticalContentAlignment=VerticalAlignment.Center;address.FontSize=12;address.Padding=new Thickness(0);address.CaretBrush=Text;address.ToolTip="Enter full web address or search";
        var addressHost=new Grid();addressHost.Children.Add(address);var placeholder=Label("Search or enter a web address",12,Dim,FontWeights.Normal);placeholder.IsHitTestVisible=false;addressHost.Children.Add(placeholder);address.TextChanged+=(_,_)=>placeholder.Visibility=string.IsNullOrEmpty(address.Text)?Visibility.Visible:Visibility.Collapsed;urlDock.Children.Add(addressHost);
        address.GotKeyboardFocus+=(_,_)=>address.SelectAll();address.LostKeyboardFocus+=(_,_)=>RefreshAddress();address.PreviewKeyDown+=async(_,e)=>{if(e.Key==Key.Enter){e.Handled=true;await NavigateInput(address.Text);}else if(e.Key==Key.Escape){e.Handled=true;RefreshAddress(true);Keyboard.ClearFocus();}};
        PreviewKeyDown+=Keys;Closing+=(_,_)=>{closing=true;saveTimer.Stop();Save();};Closed+=(_,_)=>{foreach(var v in views.Values)v.Dispose();};
        BuildSidebar();SetSidebar(state.SidebarOpen);RenderShortcuts();chromeReady=true;
        Loaded+=async(_,_)=>{
            if(store.RecoveredFromBackup)MessageBox.Show(this,"Ash recovered your previous session from its local backup.","Ash");
            else if(store.LoadFailed)MessageBox.Show(this,"Your session file couldn't be read. Ash will preserve it before saving a new session.","Ash");
            await SelectTab(Active);
        };
    }
    static bool AncestorButton(DependencyObject d){while(d!=null){if(d is ButtonBase)return true;d=d is Visual or System.Windows.Media.Media3D.Visual3D?VisualTreeHelper.GetParent(d):LogicalTreeHelper.GetParent(d);}return false;}
    static TextBlock Label(string s,double size,Brush color,FontWeight weight,bool centered=false)=>new(){Text=s,FontSize=size,Foreground=color,FontWeight=weight,TextAlignment=centered?TextAlignment.Center:TextAlignment.Left,VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis};
    static FrameworkElement Glyph(string name,Brush color,double size=17)=>new Viewbox{Width=size,Height=size,Stretch=Stretch.Uniform,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center,Child=new ShapePath{Data=Geometry.Parse(Symbols[name]),Stroke=color,StrokeThickness=1.65,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round,Fill=Brushes.Transparent,Stretch=Stretch.None}};
    static ControlTemplate ButtonTemplate(){var t=new ControlTemplate(typeof(Button));var b=new FrameworkElementFactory(typeof(Border));b.Name="Surface";b.SetValue(Border.CornerRadiusProperty,new CornerRadius(6));b.SetBinding(Border.BackgroundProperty,new System.Windows.Data.Binding("Background"){RelativeSource=new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent)});var cp=new FrameworkElementFactory(typeof(ContentPresenter));cp.SetBinding(ContentPresenter.HorizontalAlignmentProperty,new System.Windows.Data.Binding("HorizontalContentAlignment"){RelativeSource=new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent)});cp.SetValue(ContentPresenter.VerticalAlignmentProperty,VerticalAlignment.Center);b.AppendChild(cp);t.VisualTree=b;var h=new Trigger{Property=UIElement.IsMouseOverProperty,Value=true};h.Setters.Add(new Setter(Border.BackgroundProperty,Hover,"Surface"));t.Triggers.Add(h);var dis=new Trigger{Property=UIElement.IsEnabledProperty,Value=false};dis.Setters.Add(new Setter(UIElement.OpacityProperty,.35));t.Triggers.Add(dis);return t;}
    static readonly ControlTemplate ButtonSkin=ButtonTemplate();
    static Button IconButton(string name,string help,Action action,double width=32,double height=32){var b=new Button{Content=Glyph(name,Text,16),Width=width,Height=height,HorizontalContentAlignment=HorizontalAlignment.Center,Background=Brushes.Transparent,Foreground=Text,Template=ButtonSkin,ToolTip=help,Cursor=Cursors.Hand};System.Windows.Automation.AutomationProperties.SetName(b,help);b.Click+=(_,_)=>action();return b;}
    static Button ActionButton(string title,Action action,Thickness? margin=null){var b=new Button{Content=title,Foreground=Text,Background=Hover,Height=34,HorizontalContentAlignment=HorizontalAlignment.Center,Template=ButtonSkin,Margin=margin??new Thickness(0),Padding=new Thickness(10,0,10,0),Cursor=Cursors.Hand};b.Click+=(_,_)=>action();return b;}
    void ToggleMaximize()=>WindowState=WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;
    void SetSidebar(bool open){state.SidebarOpen=open;sideColumn.Width=new GridLength(open?244:0);side.Visibility=open?Visibility.Visible:Visibility.Collapsed;sideToggle.Background=open?Selected:Brushes.Transparent;if(chromeReady)QueueSave();}
    void QueueSave(){if(closing)return;saveTimer.Stop();saveTimer.Start();}
    void Save(){try{store.Save(state);savingFailed=false;}catch(Exception ex){if(!savingFailed){savingFailed=true;MessageBox.Show(this,"Ash couldn't save your session.\n"+ex.Message,"Ash");}}}
    void BuildSidebar()
    {
        side.Children.Clear();side.RowDefinitions.Clear();side.RowDefinitions.Add(new RowDefinition{Height=new GridLength(38)});side.RowDefinitions.Add(new RowDefinition());side.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        var header=new DockPanel{Margin=new Thickness(10,0,12,0)};var add=IconButton("plus","New tab (Ctrl+T)",()=>_ = AddTab(),28,28);DockPanel.SetDock(add,Dock.Right);header.Children.Add(add);header.Children.Add(Label("OPEN TABS",11,Dim,FontWeights.SemiBold));side.Children.Add(header);
        var scroller=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Content=tabList,Margin=new Thickness(7,0,9,0)};Grid.SetRow(scroller,1);side.Children.Add(scroller);
        var bottom=new StackPanel{Margin=new Thickness(12,8,15,12)};bottom.Children.Add(new Border{Height=1,Background=B("#3b3d43"),Margin=new Thickness(0,0,0,12)});bottom.Children.Add(Label("WORKSPACES",10,Dim,FontWeights.SemiBold));
        var workspaceButton=ActionButton(Work.Name+"    ▾",()=>{},new Thickness(0,9,0,6));workspaceButton.Height=33;
        workspaceButton.Click+=(_,_)=>{var menu=Menu();foreach(var w in state.Workspaces)menu.Items.Add(Item((w.Id==Work.Id?"✓  ":"   ")+w.Name,()=>{if(w.Id==Work.Id)return;state.ActiveWorkspace=w.Id;BuildSidebar();_ = SelectTab(Active);QueueSave();}));OpenMenu(menu,workspaceButton);};bottom.Children.Add(workspaceButton);
        bottom.Children.Add(ActionButton("+  Create workspace",CreateWorkspace));Grid.SetRow(bottom,2);side.Children.Add(bottom);RenderTabs();
    }
    void RenderTabs(){tabList.Children.Clear();foreach(var group in Work.Groups){var head=new Button{Background=Brushes.Transparent,Foreground=Muted,Template=ButtonSkin,Height=30,Margin=new Thickness(0,4,0,0),HorizontalContentAlignment=HorizontalAlignment.Left};var panel=new StackPanel{Orientation=Orientation.Horizontal};panel.Children.Add(Glyph(group.Collapsed?"right":"chevron",Dim,12));panel.Children.Add(new Border{Width=8,Height=8,Background=B("#a89a91"),CornerRadius=new CornerRadius(4),Margin=new Thickness(8,0,7,0)});panel.Children.Add(Label(group.Name,12,Muted,FontWeights.SemiBold));head.Content=panel;head.Click+=(_,_)=>{group.Collapsed=!group.Collapsed;RenderTabs();QueueSave();};head.ContextMenu=Menu(new("Rename group",()=>{var n=Prompt("Rename group","Group name",group.Name);if(!string.IsNullOrWhiteSpace(n)){group.Name=n.Trim();RenderTabs();QueueSave();}}),new("Ungroup tabs",()=>{foreach(var t in Work.Tabs.Where(t=>t.GroupId==group.Id))t.GroupId=null;Work.Groups.Remove(group);RenderTabs();QueueSave();}));tabList.Children.Add(head);if(!group.Collapsed)foreach(var t in Work.Tabs.Where(t=>t.GroupId==group.Id))AddRow(t,true);}
        foreach(var t in Work.Tabs.Where(t=>t.GroupId==null))AddRow(t,false);tabCount.Text=state.Workspaces.Sum(w=>w.Tabs.Count).ToString();tabCount.ToolTip=$"{state.Workspaces.Sum(w=>w.Tabs.Count)} open tabs across workspaces";
    }
    void AddRow(BrowserTab tab,bool grouped)
    {
        var row=new Border{Height=34,CornerRadius=new CornerRadius(7),Background=tab.Id==Active.Id?Selected:Brushes.Transparent,Margin=new Thickness(grouped?12:2,1,2,1)};
        var g=new Grid();g.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(31)});g.ColumnDefinitions.Add(new ColumnDefinition());g.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(28)});row.Child=g;
        var icon=favicons.TryGetValue(tab.Id,out var fav)?(FrameworkElement)new Image{Source=fav,Width=16,Height=16}:Glyph(string.IsNullOrEmpty(tab.Url)?"plus":"globe",Muted,14);g.Children.Add(icon);var label=Label(tab.Title,12,tab.Id==Active.Id?Text:Muted,FontWeights.Normal);Grid.SetColumn(label,1);g.Children.Add(label);var x=IconButton("close","Close tab",()=>CloseTab(tab),26,26);Grid.SetColumn(x,2);g.Children.Add(x);
        row.MouseEnter+=(_,_)=>{if(tab.Id!=Active.Id)row.Background=Hover;};row.MouseLeave+=(_,_)=>{row.Background=tab.Id==Active.Id?Selected:Brushes.Transparent;};row.MouseLeftButtonDown+=(_,e)=>{if(e.OriginalSource is DependencyObject d&&AncestorButton(d))return;e.Handled=true;_ = SelectTab(tab);};row.ToolTip=tab.Url.Length>0?tab.Url:tab.Title;
        var cm=Menu(new("New tab",()=>_ = AddTab()),new("New group",()=>{var name=Prompt("Create tab group","Group name");if(string.IsNullOrWhiteSpace(name))return;var group=new TabGroup{Name=name.Trim()};Work.Groups.Add(group);tab.GroupId=group.Id;RenderTabs();QueueSave();}));
        foreach(var group in Work.Groups)cm.Items.Add(Item("Move to "+group.Name,()=>{tab.GroupId=group.Id;group.Collapsed=false;RenderTabs();QueueSave();}));if(tab.GroupId!=null)cm.Items.Add(Item("Remove from group",()=>{tab.GroupId=null;RenderTabs();QueueSave();}));cm.Items.Add(new Separator());cm.Items.Add(Item("Close tab",()=>CloseTab(tab)));row.ContextMenu=cm;tabList.Children.Add(row);
    }
    void CreateWorkspace(){var name=Prompt("Create workspace","Workspace name");if(string.IsNullOrWhiteSpace(name))return;var w=new Workspace{Name=name.Trim()};w.ActiveTab=w.Tabs[0].Id;state.Workspaces.Add(w);state.ActiveWorkspace=w.Id;BuildSidebar();_ = SelectTab(Active);QueueSave();}
    async Task AddTab(string? url=null){var tab=new BrowserTab{Url=url??"",Title=url==null?"New tab":"Loading…"};Work.Tabs.Add(tab);await SelectTab(tab);if(url==null){address.Focus();address.SelectAll();}}
    void CloseTab(BrowserTab tab){var w=Work;var idx=w.Tabs.IndexOf(tab);if(idx<0)return;bool wasActive=w.ActiveTab==tab.Id;w.Tabs.RemoveAt(idx);if(views.Remove(tab.Id,out var v)){pageViews.Children.Remove(v);v.Dispose();}favicons.Remove(tab.Id);errors.Remove(tab.Id);if(w.Tabs.Count==0)w.Tabs.Add(new());if(wasActive){w.ActiveTab=w.Tabs[Math.Min(idx,w.Tabs.Count-1)].Id;_ = SelectTab(Active);}else{RenderTabs();QueueSave();}}
    async Task SelectTab(BrowserTab tab){if(closing||!Work.Tabs.Contains(tab))return;Work.ActiveTab=tab.Id;foreach(var pair in views)pair.Value.Visibility=pair.Key==tab.Id?Visibility.Visible:Visibility.Collapsed;RefreshChrome(true);QueueSave();if(Address.IsWeb(tab.Url))await EnsureView(tab);}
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
            core.NavigationStarting+=(_,e)=>{if(!Address.IsWeb(e.Uri)){e.Cancel=true;return;}tab.Url=e.Uri;tab.Title="Loading…";if(Active.Id==tab.Id)RefreshChrome(false);QueueSave();};
            core.SourceChanged+=(_,_)=>{if(Address.IsWeb(core.Source)){tab.Url=core.Source;if(Active.Id==tab.Id)RefreshAddress();QueueSave();}};
            core.DocumentTitleChanged+=(_,_)=>{tab.Title=string.IsNullOrWhiteSpace(core.DocumentTitle)?tab.Url:core.DocumentTitle;RenderTabs();if(Active.Id==tab.Id)RefreshTitle();QueueSave();};
            core.HistoryChanged+=(_,_)=>{if(Active.Id==tab.Id)RefreshNavigation();};
            core.NavigationCompleted+=(_,e)=>{if(Address.IsWeb(core.Source))tab.Url=core.Source;if(!e.IsSuccess&&e.WebErrorStatus!=CoreWebView2WebErrorStatus.OperationCanceled){tab.Title="Page unavailable";}else if(e.IsSuccess){tab.Title=string.IsNullOrWhiteSpace(core.DocumentTitle)?tab.Url:core.DocumentTitle;errors.Remove(tab.Id);}if(Active.Id==tab.Id)RefreshChrome(false);else RenderTabs();QueueSave();};
            core.FaviconChanged+=async(_,_)=>{try{using var stream=await core.GetFaviconAsync(CoreWebView2FaviconImageFormat.Png);if(stream==null||!Exists(tab))return;var bitmap=new BitmapImage();bitmap.BeginInit();bitmap.CacheOption=BitmapCacheOption.OnLoad;bitmap.StreamSource=stream;bitmap.EndInit();bitmap.Freeze();favicons[tab.Id]=bitmap;RenderTabs();if(Active.Id==tab.Id)RefreshTitle();}catch{}};
            core.NewWindowRequested+=(_,e)=>{e.Handled=true;if(e.IsUserInitiated&&Address.IsWeb(e.Uri)){var target=e.Uri;Dispatcher.BeginInvoke(new Action(()=>{if(!closing&&Active.Id==tab.Id)_ = AddTab(target);}));}};
            // Deny privileged site requests by default; no blind host access, permissions or custom scheme handling.
            core.PermissionRequested+=(_,e)=>{e.SavesInProfile=false;e.State=CoreWebView2PermissionState.Deny;};
            core.LaunchingExternalUriScheme+=(_,e)=>e.Cancel=true;
            core.ProcessFailed+=(_,_)=>{
                if(!Exists(tab))return;
                Dispatcher.BeginInvoke(new Action(()=>{
                    if(!Exists(tab)||!views.TryGetValue(tab.Id,out var current)||current!=view)return;
                    errors[tab.Id]="The webpage process stopped. Select Try again to reload it.";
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
    async Task NavigateInput(string input){var url=Address.Interpret(input);if(url==null){if(!string.IsNullOrWhiteSpace(input))MessageBox.Show(this,"Ash supports HTTP and HTTPS web addresses. Other URL schemes are blocked.","Ash");return;}var tab=Active;tab.Url=url;tab.Title="Loading…";errors.Remove(tab.Id);Keyboard.ClearFocus();RefreshChrome(true);var prior=views.TryGetValue(tab.Id,out var v)&&v.CoreWebView2!=null;await EnsureView(tab);if(prior&&views.TryGetValue(tab.Id,out var existing)&&existing.CoreWebView2!=null)existing.CoreWebView2.Navigate(url);if(Active.Id==tab.Id)ActiveView?.Focus();QueueSave();}
    void RefreshAddress(bool force=false){if(force||!address.IsKeyboardFocusWithin){address.Text=Active.Url;address.ToolTip=Active.Url.Length>0?Active.Url:"Enter full web address or search";}}
    void RefreshTitle(){pageTitle.Text=Active.Title;pageTitle.ToolTip=Active.Title;titleIcon.Source=favicons.GetValueOrDefault(Active.Id)??appIcon;}
    void RefreshNavigation(){back.IsEnabled=Core?.CanGoBack==true;forward.IsEnabled=Core?.CanGoForward==true;reload.IsEnabled=Core!=null||errors.ContainsKey(Active.Id);star.IsEnabled=Address.IsWeb(Active.Url);star.Background=state.Bookmarks.Any(b=>b.Url==Active.Url)?Selected:Brushes.Transparent;}
    void RefreshChrome(bool force){bool blank=string.IsNullOrEmpty(Active.Url);newTab.Visibility=blank?Visibility.Visible:Visibility.Collapsed;shelf.Visibility=blank?Visibility.Visible:Visibility.Collapsed;error.Visibility=errors.TryGetValue(Active.Id,out var message)?Visibility.Visible:Visibility.Collapsed;errorText.Text=message??"";RefreshAddress(force);RefreshTitle();RefreshNavigation();RenderTabs();}
    void ToggleBookmark(){if(!Address.IsWeb(Active.Url))return;var found=state.Bookmarks.FirstOrDefault(b=>b.Url==Active.Url);if(found==null)state.Bookmarks.Add(new(){Title=Active.Title,Url=Active.Url});else state.Bookmarks.Remove(found);RefreshNavigation();QueueSave();}
    record MenuEntry(string Label,Action Action);
    static MenuItem Item(string label,Action action){var item=new MenuItem{Header=label,Foreground=Text};item.Click+=(_,_)=>action();return item;}
    static ContextMenu Menu(params MenuEntry[] entries){var m=new ContextMenu{Background=Bar,Foreground=Text,BorderBrush=Hover,Padding=new Thickness(5)};foreach(var entry in entries)m.Items.Add(Item(entry.Label,entry.Action));return m;}
    static void OpenMenu(ContextMenu m,FrameworkElement anchor){m.PlacementTarget=anchor;m.Placement=PlacementMode.Top;m.IsOpen=true;}
    void ShowMainMenu(Button anchor){var m=Menu(new("New tab     Ctrl+T",()=>_ = AddTab()),new("Toggle sidebar     Ctrl+B",()=>SetSidebar(!state.SidebarOpen)),new("Create workspace",CreateWorkspace),new("Add current page to shortcuts",()=>{if(Address.IsWeb(Active.Url)){state.Shortcuts.Add(new(){Title=Active.Title,Url=Active.Url});RenderShortcuts();QueueSave();}}));var book=new MenuItem{Header="Bookmarks",Foreground=Text};foreach(var s in state.Bookmarks)book.Items.Add(Item(s.Title,()=>_ = AddTab(s.Url)));if(book.Items.Count==0)book.Items.Add(new MenuItem{Header="No bookmarks yet",IsEnabled=false,Foreground=Muted});m.Items.Add(book);m.Items.Add(new Separator());m.Items.Add(Item("About Ash",()=>MessageBox.Show(this,"Ash 0.1.1 • Developer preview\nChromium-based Microsoft Edge WebView2\nWorkspaces organize tabs; they share browsing data.\nSite permissions and extension installation are disabled in this preview.","Ash")));OpenMenu(m,anchor);}
    void RenderShortcuts(){shortcuts.Children.Clear();foreach(var s in state.Shortcuts){var button=new Button{Width=59,Height=46,HorizontalContentAlignment=HorizontalAlignment.Center,Margin=new Thickness(4,0,4,0),Background=Hover,Template=ButtonSkin,ToolTip=s.Title,Foreground=Text};if(s.Children!=null){var mini=new UniformGrid{Columns=2,Rows=2,Width=28,Height=28};foreach(var c in s.Children.Take(4))mini.Children.Add(new Border{Background=B("#777681"),CornerRadius=new CornerRadius(3),Margin=new Thickness(1),Child=Label(c.Title.Length>0?c.Title[..1].ToUpperInvariant():"?",10,Text,FontWeights.Bold,true)});button.Content=mini;button.Click+=(_,_)=>{var menu=Menu();foreach(var c in s.Children)menu.Items.Add(Item(c.Title,()=>_ = NavigateInput(c.Url)));menu.Items.Add(Item("Add site",()=>AddShortcut(s)));OpenMenu(menu,button);};}else{button.Content=Label(s.Title.Length>0?s.Title[..1].ToUpperInvariant():"?",20,s.Title switch{"Google"=>B("#e7c579"),"YouTube"=>B("#ff7779"),"Gmail"=>B("#8cb9ef"),"GitHub"=>B("#d4c7fc"),_=>Text},FontWeights.SemiBold,true);button.Click+=(_,_)=>_ = NavigateInput(s.Url);}var cm=Menu(new MenuEntry("Remove shortcut",()=>{state.Shortcuts.Remove(s);RenderShortcuts();QueueSave();}));if(s.Children==null)foreach(var folder in state.Shortcuts.Where(x=>x.Children!=null).ToList())cm.Items.Add(Item("Move to "+folder.Title,()=>{folder.Children!.Add(s);state.Shortcuts.Remove(s);RenderShortcuts();QueueSave();}));button.ContextMenu=cm;shortcuts.Children.Add(button);}var add=IconButton("plus","Add shortcut or folder",()=>{},46,46);add.Margin=new Thickness(4,0,4,0);add.Background=Hover;add.Click+=(_,_)=>OpenMenu(Menu(new("Add website",()=>AddShortcut(null)),new("Create shortcut folder",()=>{var name=Prompt("Shortcut folder","Folder name");if(string.IsNullOrWhiteSpace(name))return;state.Shortcuts.Add(new(){Title=name.Trim(),Children=[]});RenderShortcuts();QueueSave();})),add);shortcuts.Children.Add(add);}
    void AddShortcut(Shortcut? folder){var name=Prompt("Add shortcut","Name");if(string.IsNullOrWhiteSpace(name))return;var url=Prompt("Add shortcut","Web address","https://");if(url==null)return;if(!Address.IsWeb(url)){MessageBox.Show(this,"Enter a complete HTTP or HTTPS address.","Ash");return;}(folder?.Children??state.Shortcuts).Add(new(){Title=name.Trim(),Url=new Uri(url).AbsoluteUri});RenderShortcuts();QueueSave();}
    string? Prompt(string title,string label,string initial="") {var w=new Window{Title=title,Owner=this,WindowStartupLocation=WindowStartupLocation.CenterOwner,Width=350,Height=170,ResizeMode=ResizeMode.NoResize,Background=Chrome,Foreground=Text,Icon=appIcon,ShowInTaskbar=false};var stack=new StackPanel{Margin=new Thickness(20)};stack.Children.Add(Label(label,12,Muted,FontWeights.Medium));var field=new TextBox{Text=initial,Background=Hover,Foreground=Text,BorderThickness=new Thickness(0),Margin=new Thickness(0,10,0,13),Padding=new Thickness(8),Height=32};stack.Children.Add(field);var buttons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};var cancel=ActionButton("Cancel",()=>w.DialogResult=false);cancel.Width=95;cancel.IsCancel=true;var ok=ActionButton("Save",()=>w.DialogResult=true,new Thickness(8,0,0,0));ok.Width=95;ok.IsDefault=true;buttons.Children.Add(cancel);buttons.Children.Add(ok);stack.Children.Add(buttons);w.Content=stack;w.Loaded+=(_,_)=>{field.Focus();field.SelectAll();};return w.ShowDialog()==true?field.Text:null;}
    void Keys(object sender,KeyEventArgs e){var k=e.Key==Key.System?e.SystemKey:e.Key;var ctrl=Keyboard.Modifiers.HasFlag(ModifierKeys.Control);var alt=Keyboard.Modifiers.HasFlag(ModifierKeys.Alt);if(ctrl&&k==Key.L){address.Focus();address.SelectAll();}else if(ctrl&&k==Key.T)_ = AddTab();else if(ctrl&&k==Key.W)CloseTab(Active);else if(ctrl&&k==Key.B)SetSidebar(!state.SidebarOpen);else if((ctrl&&k==Key.R)||k==Key.F5)ReloadActive();else if(alt&&k==Key.Left){if(Core?.CanGoBack==true)Core.GoBack();}else if(alt&&k==Key.Right){if(Core?.CanGoForward==true)Core.GoForward();}else if(ctrl&&k==Key.Tab){var index=Work.Tabs.IndexOf(Active);var step=Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)?-1:1;_ = SelectTab(Work.Tabs[(index+step+Work.Tabs.Count)%Work.Tabs.Count]);}else return;e.Handled=true;}
}
