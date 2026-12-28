using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shell;

namespace Ash;

internal sealed class AppearanceDialog:Window
{
    readonly TextBox field=new();
    string color,icon; readonly bool workspace; readonly string fallbackColor;
    readonly Grid preview=new();
    readonly List<(Button Button,string Value)> colors=[],icons=[];
    readonly Func<string,Brush,double,FrameworkElement> glyph;
    static Brush B(string hex)=>AshTheme.Paint(hex);
    public string ResultName=>this.field.Text.Trim();
    public string ResultColor=>color;public string ResultIcon=>icon;
    public AppearanceDialog(Window owner,string title,string name,string color,string icon,bool workspace,string fallbackColor,Func<string,Brush,double,FrameworkElement> glyph)
    {
        this.workspace=workspace;this.glyph=glyph;this.fallbackColor=fallbackColor;this.color=AppearanceCatalog.NormalizeColor(color,workspace);this.icon=AppearanceCatalog.NormalizeIcon(icon,workspace);
        Title=title;Owner=owner;Width=418;Height=405;WindowStartupLocation=WindowStartupLocation.CenterOwner;WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;ShowInTaskbar=false;Background=B("#212328");Foreground=B("#efeff5");FontFamily=owner.FontFamily;
        WindowChrome.SetWindowChrome(this,new WindowChrome{CaptionHeight=0,ResizeBorderThickness=new Thickness(0),GlassFrameThickness=new Thickness(0),CornerRadius=new CornerRadius(12),UseAeroCaptionButtons=false});
        var frame=new Border{BorderBrush=B("#454852"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(12),Padding=new Thickness(20)};Content=frame;
        var panel=new StackPanel();frame.Child=panel;
        var head=new DockPanel{Margin=new Thickness(0,0,0,16)};var close=Button("×",34,30,()=>DialogResult=false);DockPanel.SetDock(close,Dock.Right);head.Children.Add(close);head.Children.Add(new TextBlock{Text=title,FontSize=19,FontWeight=FontWeights.SemiBold,VerticalAlignment=VerticalAlignment.Center});panel.Children.Add(head);
        var previewRow=new DockPanel{Margin=new Thickness(0,0,0,17)};preview.Width=38;preview.Height=38;preview.Margin=new Thickness(0,0,12,0);DockPanel.SetDock(preview,Dock.Left);previewRow.Children.Add(preview);
        field.Text=name;field.MaxLength=80;field.Height=38;field.VerticalContentAlignment=VerticalAlignment.Center;field.Padding=new Thickness(10,0,10,0);field.Background=B("#17191f");field.Foreground=Foreground;field.BorderThickness=new Thickness(0);field.FontSize=13;previewRow.Children.Add(field);panel.Children.Add(previewRow);
        panel.Children.Add(Heading("COLOR"));
        var swatches=new WrapPanel{Margin=new Thickness(0,8,0,13)};panel.Children.Add(swatches);
        var options=workspace?AppearanceCatalog.Colors:new[]{("Automatic","")}.Concat(AppearanceCatalog.Colors).ToArray();
        foreach(var (label,value) in options)
        {
            var tile=new Border{Width=20,Height=20,CornerRadius=new CornerRadius(6),Background=(Brush)new BrushConverter().ConvertFromString(value.Length==0?fallbackColor:value)!};
            var button=Button(tile,34,34,()=>{this.color=value;Refresh();});button.Margin=new Thickness(0,0,5,4);button.ToolTip=label;System.Windows.Automation.AutomationProperties.SetName(button,label);colors.Add((button,value));swatches.Children.Add(button);
        }
        panel.Children.Add(Heading("ICON"));
        var grid=new WrapPanel{Margin=new Thickness(0,8,0,14)};panel.Children.Add(grid);
        foreach(var (label,key) in AppearanceCatalog.Icons)
        {
            FrameworkElement art=key=="dot"?new Border{Width=13,Height=13,CornerRadius=new CornerRadius(4),Background=B("#bbbeca")}:glyph(key,B("#d5d6de"),20);
            var button=Button(art,35,35,()=>{this.icon=key;Refresh();});button.Margin=new Thickness(0,0,5,4);button.ToolTip=label;System.Windows.Automation.AutomationProperties.SetName(button,label);icons.Add((button,key));grid.Children.Add(button);
        }
        var footer=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
        var cancel=Button("Cancel",100,33,()=>DialogResult=false);cancel.IsCancel=true;cancel.Margin=new Thickness(0,0,8,0);footer.Children.Add(cancel);
        var save=Button("Save",100,33,()=>{if(!string.IsNullOrWhiteSpace(field.Text))DialogResult=true;});save.IsDefault=true;footer.Children.Add(save);panel.Children.Add(footer);
        field.TextChanged+=(_,_)=>save.IsEnabled=!string.IsNullOrWhiteSpace(field.Text);
        Loaded+=(_,_)=>{field.Focus();field.SelectAll();};Refresh();
    }
    TextBlock Heading(string text)=>new(){Text=text,FontWeight=FontWeights.SemiBold,Foreground=B("#9396a5"),FontSize=10};
    Button Button(object content,double w,double h,Action click)
    {
        var b=new Button{Content=content,Width=w,Height=h,Background=B("#30323a"),Foreground=Foreground,Template=AshVisuals.ButtonTemplate(8),FocusVisualStyle=AshVisuals.KeyboardCue,Cursor=System.Windows.Input.Cursors.Hand,HorizontalContentAlignment=HorizontalAlignment.Center};b.Click+=(_,_)=>click();return b;
    }
    void Refresh()
    {
        foreach(var (button,value) in colors)button.Background=B(value==color?"#555169":"#30323a");
        foreach(var (button,value) in icons)button.Background=B(value==icon?"#555169":"#30323a");
        preview.Children.Clear();var brush=(Brush)new BrushConverter().ConvertFromString(color.Length==0?fallbackColor:color)!;var badge=new Border{Background=brush,CornerRadius=new CornerRadius(10)};
        if(icon!="dot"){var c=(Color)ColorConverter.ConvertFromString(color.Length==0?fallbackColor:color);badge.Child=glyph(icon,(.2126*c.R+.7152*c.G+.0722*c.B)>150?(Brush)new BrushConverter().ConvertFromString("#25252b")!:(Brush)new BrushConverter().ConvertFromString("#eae8f5")!,23);}
        preview.Children.Add(badge);
    }
}
