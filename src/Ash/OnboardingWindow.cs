using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Shell;
using Microsoft.Win32;

namespace Ash;

internal sealed class OnboardingWindow : Window
{
    readonly BrowserSession session;
    readonly bool replay;
    readonly BrowserAppearance draft;
    readonly List<Workspace> chosen=[];
    readonly Grid root=new(), body=new();
    readonly TextBlock stepLabel=new();
    readonly DockPanel footer=new();
    readonly Border surface=new();
    BitmapSource? wallpaper;
    bool pendingWallpaper;
    int step;
    static Brush B(string hex)=>AshTheme.Paint(hex);
    static Brush Raw(string hex)=>new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
    Brush Ink=>B("#efeff5"); Brush Muted=>B("#bbbeca"); Brush Accent=>B("#b0a0ff");
    public OnboardingWindow(BrowserSession session,bool replay=false)
    {
        this.session=session;this.replay=replay;draft=session.State.Appearance.Copy();
        wallpaper=WallpaperFiles.Load(session.Directory,draft.Wallpaper);
        Title="Ash — Welcome";Icon=AshBrand.Icon;WindowStartupLocation=WindowStartupLocation.CenterScreen;
        var work=SystemParameters.WorkArea;
        Width=Math.Min(1080,work.Width-32);Height=Math.Min(660,work.Height-32);
        MinWidth=Math.Min(640,Width);MinHeight=Math.Min(425,Height);
        WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.CanResize;
        WindowChrome.SetWindowChrome(this,WindowPlacement.CreateChrome(5));
        FontFamily=new FontFamily(new Uri("pack://application:,,,/"),"./assets/fonts/#Inter, Segoe UI");
        FontSize=14;Foreground=Ink;Background=B("#212328");UseLayoutRounding=true;SnapsToDevicePixels=true;
        surface.BorderBrush=B("#42454e");surface.Background=B("#212328");surface.Child=root;Content=surface;
        UpdateFrame();StateChanged+=(_,_)=>UpdateFrame();
        root.RowDefinitions.Add(new RowDefinition{Height=new GridLength(43)});
        root.RowDefinitions.Add(new RowDefinition{Height=new GridLength(1,GridUnitType.Star)});
        root.RowDefinitions.Add(new RowDefinition{Height=new GridLength(68)});
        var title=new Grid{Margin=new Thickness(15,0,9,0)};
        var brand=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Left};
        brand.Children.Add(new Image{Source=AshBrand.Flame(Ink),Width=25,Height=25});brand.Children.Add(Txt("ash.",14,FontWeights.SemiBold));title.Children.Add(brand);
        stepLabel.HorizontalAlignment=HorizontalAlignment.Center;stepLabel.VerticalAlignment=VerticalAlignment.Center;stepLabel.Foreground=Muted;stepLabel.FontSize=12;title.Children.Add(stepLabel);
        var winControls=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Center};
        foreach(var (glyph,help,action) in new (string,string,Action)[]{("min","Minimize",()=>WindowState=WindowState.Minimized),("max","Maximize or restore",()=>WindowState=WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized),("close","Close onboarding",Close)})
        {
            var button=Btn("",action);button.MinWidth=0;button.Width=30;button.Height=28;button.Margin=new Thickness(0);button.Padding=new Thickness(0);button.Background=Brushes.Transparent;button.Content=MainWindow.Glyph(glyph,Ink,14);AutomationProperties.SetName(button,help);AshVisuals.CenterTooltip(button,help,false);winControls.Children.Add(button);if(glyph=="max")StateChanged+=(_,_)=>button.Content=MainWindow.Glyph(WindowState==WindowState.Maximized?"restore":"max",Ink,14);
        }
        title.Children.Add(winControls);title.MouseLeftButtonDown+=(_,e)=>{if(e.OriginalSource is DependencyObject src && !IsButton(src)){if(e.ClickCount==2)WindowState=WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;else try{DragMove();}catch(InvalidOperationException){}}};
        root.Children.Add(title);
        var separator=new Border{Height=1,Background=B("#393b43"),VerticalAlignment=VerticalAlignment.Bottom,IsHitTestVisible=false};root.Children.Add(separator);
        Grid.SetRow(body,1);root.Children.Add(body);
        footer.Margin=new Thickness(0);var foot=new Border{BorderBrush=B("#393b43"),BorderThickness=new Thickness(0,1,0,0),Margin=new Thickness(25,0,25,0),Child=footer};Grid.SetRow(foot,2);root.Children.Add(foot);
        SourceInitialized+=(_,_)=>{WindowPlacement.ApplyAppearance(new WindowInteropHelper(this).Handle,draft.Theme=="Light");if(PresentationSource.FromVisual(this) is HwndSource hwnd)hwnd.AddHook((IntPtr h,int m,IntPtr w,IntPtr l,ref bool handled)=>{if(m==WindowPlacement.GetMinMaxInfo&&WindowPlacement.ApplyWorkArea(h,l,MinWidth,MinHeight))handled=true;return IntPtr.Zero;});};
        PreviewKeyDown+=(_,e)=>{if(e.Key==Key.Escape){Close();e.Handled=true;}};
        Render();
    }
    void UpdateFrame()
    {
        // Use one native outer edge on Windows 11, not stacked WPF and DWM
        // outlines. No independent corner radius or border while maximized.
        bool fallback=!WindowPlacement.UsesNativeCorners&&WindowState!=WindowState.Maximized;
        surface.BorderThickness=new Thickness(fallback?1:0);
        surface.CornerRadius=new CornerRadius(fallback?12:0);
    }
    static bool IsButton(DependencyObject source){for(DependencyObject? x=source;x!=null;x=x is Visual?VisualTreeHelper.GetParent(x):LogicalTreeHelper.GetParent(x))if(x is ButtonBase)return true;return false;}
    TextBlock Txt(string s,double size=14,FontWeight? weight=null,Brush? color=null)=>new(){Text=s,FontSize=size,FontWeight=weight??FontWeights.Normal,Foreground=color??Ink,TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center};
    Button Btn(string label,Action click,bool primary=false)
    {
        var b=new Button{Content=label,Height=38,MinWidth=66,Padding=new Thickness(16,0,16,0),Margin=new Thickness(5,0,5,0),Background=primary?Raw(draft.Tint):B("#30323a"),Foreground=primary?(BrowserPalette.Contrast(draft.Tint,"#202020")>=BrowserPalette.Contrast(draft.Tint,"#ffffff")?Raw("#202020"):Raw("#ffffff")):Ink,Style=AshVisuals.ButtonStyle(),Template=AshVisuals.ButtonTemplate(8),FontSize=13,HorizontalContentAlignment=HorizontalAlignment.Center,FontWeight=FontWeights.Medium,Cursor=Cursors.Hand};
        b.Click+=(_,_)=>click();return b;
    }
    Border Card(UIElement content,bool selected=false,double padding=15)=>new(){Background=B("#292c33"),BorderBrush=selected?Accent:B("#42454e"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(10),Padding=new Thickness(padding),Margin=new Thickness(5),Child=content};
    void Go(int destination){step=Math.Clamp(destination,0,OnboardingFlow.StepCount-1);Render();}
    void Render()
    {
        AshTheme.Apply(draft);var hwnd=new WindowInteropHelper(this).Handle;if(hwnd!=IntPtr.Zero)WindowPlacement.ApplyAppearance(hwnd,draft.Theme=="Light");stepLabel.Text=$"{step+1:00} / 06";
        body.Children.Clear();footer.Children.Clear();
        // Content scales down as a coherent grid on smaller Windows work areas.
        // The header, keyboard-accessible controls and footer remain native.
        var page=new Grid{Width=950,Height=470,Margin=new Thickness(12,8,12,8)};
        page.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(365)});
        page.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
        var view=new Viewbox{Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly,Child=page,Margin=new Thickness(20,4,20,4)};
        body.Children.Add(view);
        if(step==5)Ready(page);else
        {
            var left=new StackPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(4,0,30,0)};
            var right=new Grid{VerticalAlignment=VerticalAlignment.Center};Grid.SetColumn(right,1);page.Children.Add(left);page.Children.Add(right);
            switch(step)
            {
                case 0:
                    Heading(left,"Less noise.\nMore web.","Welcome to Ash.");
                    var start=Btn("Get started   →",()=>Go(1),true);start.HorizontalAlignment=HorizontalAlignment.Left;start.Margin=new Thickness(0,25,0,0);left.Children.Add(start);
                    var hero=new Grid{Width=250,Height=250,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
                    var gradient=BrowserPalette.NewTabGradient(draft);
                    var glass=new Border{CornerRadius=new CornerRadius(48),Background=new LinearGradientBrush((Color)ColorConverter.ConvertFromString(BrowserPalette.Mix(gradient.End,draft.Tint,.20)),(Color)ColorConverter.ConvertFromString(gradient.Start),55),BorderBrush=Raw(BrowserPalette.Mix(gradient.End,"#ffffff",.35)),BorderThickness=new Thickness(1.2)};
                    hero.Children.Add(glass);hero.Children.Add(new Image{Source=AshBrand.Flame(Ink),Width=165,Height=165,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center});right.Children.Add(hero);break;
                case 1:Heading(left,"Make it\nyours.","Adjust Ash to the way you browse.");Appearance(right);break;
                case 2:Heading(left,"Make room for\neverything.","Create Spaces for the different parts of your day.");Spaces(right);break;
                case 3:
                    Heading(left,"All within\nreach.","Your tabs, shortcuts and search.");
                    foreach(var (n,label) in new[]{("1","Sidebar"),("2","Shortcut dock"),("3","Floating bar")})
                    {
                        var row=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,10,0,0)};row.Children.Add(Number(n));row.Children.Add(Txt(label,15,FontWeights.Medium,Accent));left.Children.Add(row);
                    }
                    right.Children.Add(Preview(draft,true));break;
                case 4:
                    Heading(left,"Your default,\nyour choice.","Open web links in Ash.");
                    var box=new StackPanel{Margin=new Thickness(6)};var design=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,20,0,22)};
                    design.Children.Add(Card(MainWindow.Glyph("globe",Accent,38),false,22));design.Children.Add(Txt("  →  ",33,FontWeights.Light,Muted));design.Children.Add(Card(new Image{Source=AshBrand.Icon,Width=76,Height=76},false,15));box.Children.Add(design);
                    var actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center};actions.Children.Add(Btn("Open Windows settings",DefaultSettings,true));actions.Children.Add(Btn("Not now",()=>Go(5)));box.Children.Add(actions);right.Children.Add(Card(box,false,22));break;
            }
        }
        var nav=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Center};
        if(step!=5){nav.Children.Add(Btn("Skip setup",()=>Finish(true)));if(step>0)nav.Children.Add(Btn("Next   →",()=>Go(OnboardingFlow.NextStep(step)),true));}
        DockPanel.SetDock(nav,Dock.Right);footer.Children.Add(nav);
        if(step>0){var back=Btn("←   Back",()=>Go(OnboardingFlow.PreviousStep(step)));back.Background=Brushes.Transparent;back.VerticalAlignment=VerticalAlignment.Center;DockPanel.SetDock(back,Dock.Left);footer.Children.Add(back);}
        footer.Children.Add(new Border());
        if(AshVisuals.Motion){page.BeginAnimation(OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(160)));}
    }
    void Heading(StackPanel left,string title,string subtitle)
    {
        left.Children.Add(Txt(title,43,FontWeights.Light));var info=Txt(subtitle,18,FontWeights.Normal,Muted);info.Margin=new Thickness(0,16,0,0);left.Children.Add(info);
    }
    Border Number(string n)=>new(){Width=22,Height=22,CornerRadius=new CornerRadius(11),Background=Raw(draft.Tint),Margin=new Thickness(0,0,9,0),Child=new TextBlock{Text=n,FontSize=12,Foreground=Raw(BrowserPalette.Contrast(draft.Tint,"#202020")>=BrowserPalette.Contrast(draft.Tint,"#ffffff")?"#202020":"#ffffff"),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center}};
    void Appearance(Grid right)
    {
        var stack=new StackPanel();
        var themes=new UniformGrid{Columns=2};foreach(var theme in new[]{"Dark","Light"})
        {
            var sample=draft.Copy();sample.Theme=theme;
            var tile=new StackPanel();var miniature=Preview(sample,false);miniature.Height=119;tile.Children.Add(miniature);var name=Txt(theme+(draft.Theme==theme?"  ✓":""),14,FontWeights.Medium);name.HorizontalAlignment=HorizontalAlignment.Center;name.Margin=new Thickness(0,7,0,0);tile.Children.Add(name);
            var button=Btn("",()=>{draft.Theme=theme;Render();});button.Height=166;button.Padding=new Thickness(10);button.Content=tile;button.HorizontalContentAlignment=HorizontalAlignment.Stretch;button.Background=B("#292c33");button.BorderBrush=draft.Theme==theme?Accent:B("#42454e");
            AutomationProperties.SetName(button,theme);themes.Children.Add(Card(button,draft.Theme==theme,0));
        }
        stack.Children.Add(themes);
        var material=new DockPanel();var toggle=new CheckBox{IsChecked=draft.GlassEnabled,Content=draft.GlassEnabled?"On":"Off",Template=BrowserAppearanceWindow.GlassSwitchTemplate(),FocusVisualStyle=AshVisuals.KeyboardCue,Cursor=Cursors.Hand,Width=85,Height=35,Foreground=Ink,VerticalAlignment=VerticalAlignment.Center};AutomationProperties.SetName(toggle,"Glass material");toggle.Checked+=(_,_)=>{draft.GlassEnabled=true;Render();};toggle.Unchecked+=(_,_)=>{draft.GlassEnabled=false;Render();};DockPanel.SetDock(toggle,Dock.Right);material.Children.Add(toggle);
        var materialText=new StackPanel{VerticalAlignment=VerticalAlignment.Center};materialText.Children.Add(Txt("Glass material",15,FontWeights.Medium));
        materialText.Children.Add(Txt(draft.GlassEnabled?"Frosted controls • live blur":"Matte controls • opaque surface",11,FontWeights.Normal,Muted));
        material.Children.Add(materialText);stack.Children.Add(Card(material,false,10));
        var tint=new StackPanel();tint.Children.Add(Txt("Tint",14,FontWeights.Medium));var colors=new WrapPanel{Margin=new Thickness(0,8,0,0)};
        foreach(var (name,hex) in AppearanceCatalog.Colors)
        {
            var b=Btn("",()=>{draft.Tint=hex;Render();});b.MinWidth=30;b.Width=32;b.Height=32;b.Padding=new Thickness(4);b.Margin=new Thickness(2);b.Content=new Border{Background=Raw(hex),CornerRadius=new CornerRadius(12),Width=22,Height=22,BorderBrush=draft.Tint==hex?Ink:Brushes.Transparent,BorderThickness=new Thickness(draft.Tint==hex?2:0)};AutomationProperties.SetName(b,name);AshVisuals.CenterTooltip(b,name,false);colors.Children.Add(b);
        }
        tint.Children.Add(colors);stack.Children.Add(Card(tint,false,10));
        var wall=new DockPanel();var choose=Btn("Choose wallpaper",ChooseWallpaper);DockPanel.SetDock(choose,Dock.Right);wall.Children.Add(choose);
        if(wallpaper!=null){var reset=Btn("Reset",()=>{wallpaper=null;pendingWallpaper=false;draft.Wallpaper="";Render();});DockPanel.SetDock(reset,Dock.Right);wall.Children.Add(reset);}
        var thumb=new Border{Width=80,Height=42,CornerRadius=new CornerRadius(6),Background=wallpaper==null?AshVisuals.NewTabBackground(draft):new ImageBrush(wallpaper){Stretch=Stretch.UniformToFill},Margin=new Thickness(0,0,12,0)};DockPanel.SetDock(thumb,Dock.Left);wall.Children.Add(thumb);wall.Children.Add(Txt("Wallpaper",14,FontWeights.Medium));stack.Children.Add(Card(wall,false,10));right.Children.Add(stack);
    }
    void ChooseWallpaper()
    {
        var dialog=new OpenFileDialog{Title="Choose new tab wallpaper",Filter="Images (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp",CheckFileExists=true,Multiselect=false};
        if(dialog.ShowDialog(this)!=true)return;
        try{wallpaper=WallpaperFiles.Preview(dialog.FileName);pendingWallpaper=true;Render();}
        catch(Exception ex){ShowNotice("Could not use this image",ex.Message);}
    }
    void Spaces(Grid right)
    {
        var stack=new StackPanel();var grid=new UniformGrid{Columns=2};
        foreach(var (name,icon,color) in new[]{("Personal","home","#b0a0ff"),("Work","briefcase","#d495a0"),("Study","folder","#8eafd2")})
        {
            bool exists=OnboardingFlow.HasSpace(session.State,name);bool selected=exists||chosen.Any(s=>s.Name.Equals(name,StringComparison.OrdinalIgnoreCase));
            var content=new StackPanel();var row=new StackPanel{Orientation=Orientation.Horizontal};row.Children.Add(MainWindow.Glyph(icon,Raw(color),21));var label=Txt("  "+name+(selected?"   ✓":""),16,FontWeights.Medium);row.Children.Add(label);content.Children.Add(row);
            var tiny=new Border{Height=34,Background=B("#30323a"),CornerRadius=new CornerRadius(5),Margin=new Thickness(0,16,0,0),Child=Txt("  New tab",11,FontWeights.Normal,Muted)};content.Children.Add(tiny);
            var button=Btn("",()=>{if(!exists){var old=chosen.Find(s=>s.Name.Equals(name,StringComparison.OrdinalIgnoreCase));if(old!=null)chosen.Remove(old);else chosen.Add(new Workspace{Name=name,Icon=icon,Color=color});Render();}});button.Height=113;if(!exists)button.Content=content;button.Padding=new Thickness(10);button.HorizontalContentAlignment=HorizontalAlignment.Stretch;AutomationProperties.SetName(button,name+(selected?", selected":", optional"));grid.Children.Add(exists?Card(new Border{Height=113,Padding=new Thickness(15),Child=content},selected,3):Card(button,selected,3));
        }
        var create=Btn("+   Create space",CreateSpace);create.Height=113;grid.Children.Add(Card(create,false,3));stack.Children.Add(grid);
        var custom=chosen.Where(s=>s.Name!="Work"&&s.Name!="Study").ToArray();
        if(custom.Length>0){var list=new WrapPanel();foreach(var x in custom){list.Children.Add(Btn(x.Name+"  ×",()=>{chosen.Remove(x);Render();}));}stack.Children.Add(Card(new ScrollViewer{Style=AshVisuals.FloatingScrollViewer(),Content=list,MaxHeight=110,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled},false,5));}
        right.Children.Add(stack);
    }
    void CreateSpace()
    {
        // The exact same Ash dialog used by Create space in the browser. Keep
        // onboarding additions in the draft until Start browsing is selected.
        if(chosen.Count>=12){ShowNotice("Space limit","You can add more Spaces after setup.");return;}
        string? Validate(string input)
        {
            var name=OnboardingFlow.ValidSpaceName(input);
            if(name==null)return "Enter a Space name of up to 40 characters.";
            if(OnboardingFlow.HasSpace(session.State,name)||chosen.Any(s=>s.Name.Equals(name,StringComparison.OrdinalIgnoreCase)))return "A Space with that name already exists.";
            return null;
        }
        var dialog=new AppearanceDialog(this,"Create space","Space","#61538b","briefcase",true,"#61538b",MainWindow.Glyph,Validate,40);
        if(dialog.ShowDialog()==true)
        {
            chosen.Add(new Workspace{Name=dialog.ResultName,Color=dialog.ResultColor,Icon=dialog.ResultIcon});
            Render();
        }
    }
    void ShowNotice(string title,string detail)=>new OnboardingNotice(this,title,detail).ShowDialog();
    sealed class OnboardingNotice:AshDialog
    {
        internal OnboardingNotice(Window owner,string heading,string detail):base(owner,heading,"Ash setup",430,288)
        {
            Body.Children.Add(Card(Detail(detail),14));
            var ok=Button("OK",()=>DialogResult=true);ok.IsDefault=true;
            ok.Background=B("#393646");SetFooter(ok);
        }
    }
    // In the material tiles, keep the same sample with or without Glass so the
    // tint, edge, transparency and blur changes are immediately comparable.
    // The abstract sample is used only in the compact teaching preview (never
    // stored or applied as the user's wallpaper).
    void AddMaterialSample(Grid page,BrowserAppearance appearance)
    {
        if(wallpaper!=null)return;
        var light=appearance.Theme=="Light";
        var basis=light?"#f5f5f5":"#202020";
        var art=new Grid{Height=66,VerticalAlignment=VerticalAlignment.Bottom,ClipToBounds=true};
        var colors=new[]{appearance.Tint,"#d3a39a","#86b7cb"};
        for(int i=0;i<colors.Length;i++)
        {
            var swatch=new Ellipse{Width=115,Height=115,HorizontalAlignment=i==0?HorizontalAlignment.Left:i==2?HorizontalAlignment.Right:HorizontalAlignment.Center,
                VerticalAlignment=VerticalAlignment.Bottom,Margin=new Thickness(0,0,0,-45),
                Fill=Raw(BrowserPalette.Mix(basis,colors[i],light?.66:.58))};
            art.Children.Add(swatch);
        }
        page.Children.Add(art);
    }
    FrameworkElement Preview(BrowserAppearance appearance,bool teaching)
    {
        Brush P(string hex)=>Raw(BrowserPalette.Color(hex,appearance));
        var window=new Grid{Background=P("#212328"),ClipToBounds=true};
        window.RowDefinitions.Add(new RowDefinition{Height=new GridLength(teaching?26:14)});window.RowDefinitions.Add(new RowDefinition());
        var header=Txt("  ash.   "+(teaching?"(1)":"·"),teaching?11:8,FontWeights.Medium,P("#efeff5"));window.Children.Add(header);
        var frame=new Grid();frame.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(teaching?113:0)});frame.ColumnDefinitions.Add(new ColumnDefinition());Grid.SetRow(frame,1);window.Children.Add(frame);
        if(teaching)
        {
            var side=new Grid{Margin=new Thickness(5),Background=P("#212328")};var tabs=new StackPanel();tabs.Children.Add(Txt("Open tabs",11,FontWeights.SemiBold,P("#efeff5")));var row=new Border{Background=P("#393646"),CornerRadius=new CornerRadius(5),Margin=new Thickness(0,8,0,5),Padding=new Thickness(5),Child=Txt("◉  New tab    ×",10,FontWeights.Normal,P("#efeff5"))};tabs.Children.Add(row);tabs.Children.Add(Txt("+   New tab",10,FontWeights.Normal,P("#bbbeca")));side.Children.Add(tabs);
            var spaces=new Border{VerticalAlignment=VerticalAlignment.Bottom,Background=P("#30323a"),CornerRadius=new CornerRadius(5),Padding=new Thickness(6),Child=Txt("Spaces\nPersonal   ⌄",10,FontWeights.Medium,P("#efeff5"))};side.Children.Add(spaces);frame.Children.Add(side);
            var n=Number("1");n.HorizontalAlignment=HorizontalAlignment.Right;n.VerticalAlignment=VerticalAlignment.Top;side.Children.Add(n);
        }
        // A separate source holds the webpage and optional local wallpaper.
        // Both control surfaces are outside this source (no recursive brush).
        var page=new Grid{ClipToBounds=true};var samplePage=new Grid{ClipToBounds=true,Background=wallpaper!=null?new ImageBrush(wallpaper){Stretch=Stretch.UniformToFill}:AshVisuals.NewTabBackground(appearance)};page.Children.Add(samplePage);
        if(!teaching)AddMaterialSample(samplePage,appearance);
        Grid.SetColumn(page,1);frame.Children.Add(page);
        var greeting=new StackPanel{HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,0,teaching?69:50)};
        var ink=wallpaper!=null?(WallpaperContrast.UseDarkInk(wallpaper)?Brushes.Black:Brushes.White):P("#efeff5");
        greeting.Children.Add(new Image{Source=AshBrand.Flame(ink),Width=teaching?39:23,Height=teaching?39:23});
        if(teaching){greeting.Children.Add(Txt("Where to next?",18,FontWeights.Medium,ink));}samplePage.Children.Add(greeting);
        var bar=new Border{Height=teaching?33:23,Width=teaching?340:170,CornerRadius=new CornerRadius(teaching?9:6),BorderThickness=new Thickness(appearance.GlassEnabled?1:0),VerticalAlignment=VerticalAlignment.Bottom,HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(3,0,3,teaching?10:6)};
        var content=new DockPanel{LastChildFill=true,Margin=new Thickness(teaching?5:3,0,teaching?5:3,0)};
        double glyphSize=teaching?12:10;
        foreach(var key in teaching?new[]{"back","forward","reload"}:new[]{"back","reload"}){var icon=MainWindow.Glyph(key,P("#bbbeca"),glyphSize);icon.Margin=new Thickness(3,0,3,0);DockPanel.SetDock(icon,Dock.Left);content.Children.Add(icon);}
        foreach(var key in teaching?new[]{"menu","download","extensions","star"}:new[]{"menu","star"}){var icon=MainWindow.Glyph(key,P("#bbbeca"),glyphSize);icon.Margin=new Thickness(3,0,3,0);DockPanel.SetDock(icon,Dock.Right);content.Children.Add(icon);}
        content.Children.Add(new Border{Background=P("#17191f"),CornerRadius=new CornerRadius(5),Margin=new Thickness(3,4,3,4),Padding=new Thickness(4,0,4,0),Child=Txt(teaching?"Search or enter address":"Search",teaching?10:8,FontWeights.Normal,P("#bbbeca"))});bar.Child=content;
        var shelf=new Border{Height=teaching?41:23,CornerRadius=new CornerRadius(teaching?9:6),BorderThickness=new Thickness(appearance.GlassEnabled?1:0),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Bottom,Margin=new Thickness(0,0,0,teaching?38:26),Padding=teaching?new Thickness(8,5,8,5):new Thickness(3,2,3,2)};
        var icons=new StackPanel{Orientation=Orientation.Horizontal};
        foreach(var (i,c) in new[]{("globe","#8eafd2"),("play","#d495a0"),("mail","#d7ac6b"),("code","#9098af"),("plus","#b0a0ff")})
        {
            var tile=new Border{Background=appearance.GlassEnabled?P("#17191f"):P("#3b3e46"),CornerRadius=new CornerRadius(teaching?7:4),Width=teaching?30:17,Margin=teaching?new Thickness(3):new Thickness(1),Child=MainWindow.Glyph(i,Raw(c),teaching?17:10)};icons.Children.Add(tile);
        }
        shelf.Child=icons;
        // Share the real material coating and independent Gaussian backdrop
        // sampling for BOTH floating controls. A visible one-pixel glass rim
        // is intentional; with Glass off the same controls stay opaque.
        AshVisuals.ApplyGlassSurface(shelf,appearance,true);AshVisuals.ApplyGlassSurface(bar,appearance,false);
        if(appearance.GlassEnabled){var frost=new FrostedBackdrop(samplePage,shelf);page.Children.Add(frost);frost.SetEnabled(true);}
        page.Children.Add(shelf);
        if(appearance.GlassEnabled){var frost=new FrostedBackdrop(samplePage,bar);page.Children.Add(frost);frost.SetEnabled(true);}
        page.Children.Add(bar);
        if(teaching)
        {
            var n2=Number("2");n2.HorizontalAlignment=HorizontalAlignment.Left;n2.VerticalAlignment=VerticalAlignment.Bottom;n2.Margin=new Thickness(38,0,0,48);page.Children.Add(n2);
            var n3=Number("3");n3.HorizontalAlignment=HorizontalAlignment.Left;n3.VerticalAlignment=VerticalAlignment.Bottom;n3.Margin=new Thickness(8,0,0,15);page.Children.Add(n3);
        }
        return new Border{Height=teaching?340:119,CornerRadius=new CornerRadius(9),BorderBrush=P("#42454e"),BorderThickness=new Thickness(1),ClipToBounds=true,Child=window,IsHitTestVisible=false};
    }
    void DefaultSettings()
    {
        try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(DefaultBrowserContract.SettingsUri){UseShellExecute=true});}
        catch{try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("ms-settings:defaultapps"){UseShellExecute=true});}catch(Exception ex){ShowNotice("Open Windows Settings","Go to Apps > Default apps and choose Ash Browser.\n"+ex.Message);}}
    }
    void Ready(Grid page)
    {
        var center=new StackPanel{HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};Grid.SetColumnSpan(center,2);
        center.Children.Add(new Image{Source=AshBrand.Icon,Width=76,Height=76,Margin=new Thickness(0,0,0,15)});var ready=Txt("You're ready.",19,FontWeights.Normal,Muted);ready.HorizontalAlignment=HorizontalAlignment.Center;center.Children.Add(ready);
        center.Children.Add(Txt("Make the web yours.",46,FontWeights.Light));var start=Btn("Start browsing   →",()=>Finish(false),true);start.HorizontalAlignment=HorizontalAlignment.Center;start.Margin=new Thickness(0,24,0,0);center.Children.Add(start);page.Children.Add(center);
    }
    void Finish(bool skip)
    {
        try
        {
            if(!skip&&pendingWallpaper&&wallpaper!=null)draft.Wallpaper=WallpaperFiles.Import(session.Directory,wallpaper);
            OnboardingFlow.Complete(session.State,skip?null:draft,skip?null:chosen,replay);
            session.SaveNow(this);Close();
        }
        catch(Exception ex){ShowNotice("Could not finish setup",ex.Message);}
    }
}
