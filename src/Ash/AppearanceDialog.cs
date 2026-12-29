using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Ash;

internal sealed class AppearanceDialog:AshDialog
{
    readonly TextBox field=new();
    string color,icon; readonly string fallbackColor;
    readonly Grid preview=new();
    readonly List<(Button Button,string Value)> colors=[],icons=[];
    readonly Func<string,Brush,double,FrameworkElement> glyph;
    public string ResultName=>this.field.Text.Trim();
    public string ResultColor=>color;public string ResultIcon=>icon;
    public AppearanceDialog(Window owner,string title,string name,string color,string icon,bool workspace,string fallbackColor,Func<string,Brush,double,FrameworkElement> glyph,
        Func<string,string?>? validateName=null,int maxNameLength=80)
        :base(owner,title,workspace?"Personalize this Space's name and badge.":"Personalize this tab group's name and badge.",438,447)
    {
        this.glyph=glyph;this.fallbackColor=fallbackColor;this.color=AppearanceCatalog.NormalizeColor(color,workspace);this.icon=AppearanceCatalog.NormalizeIcon(icon,workspace);
        var nameLabel=Caption("NAME");nameLabel.Margin=new Thickness(0,0,0,8);Body.Children.Add(nameLabel);
        var previewRow=new DockPanel{Margin=new Thickness(0,0,0,5)};
        preview.Width=38;preview.Height=38;preview.Margin=new Thickness(0,0,10,0);DockPanel.SetDock(preview,Dock.Left);previewRow.Children.Add(preview);
        field.Text=name;field.MaxLength=maxNameLength;field.Style=AshVisuals.TextFieldStyle();field.CaretBrush=Foreground;field.Height=38;field.VerticalContentAlignment=VerticalAlignment.Center;field.Padding=new Thickness(10,5,10,5);field.Background=B("#17191f");field.Foreground=Foreground;field.BorderBrush=B("#42454e");field.BorderThickness=new Thickness(1);field.FontSize=13;
        System.Windows.Automation.AutomationProperties.SetName(field,workspace?"Space name":"Group name");
        previewRow.Children.Add(field);Body.Children.Add(previewRow);
        Body.Children.Add(Caption("COLOR"));
        var swatches=new WrapPanel{Margin=new Thickness(0,0,0,5)};Body.Children.Add(swatches);
        var options=workspace?AppearanceCatalog.Colors:new[]{("Automatic","")}.Concat(AppearanceCatalog.Colors).ToArray();
        foreach(var (label,value) in options)
        {
            var tile=new Border{Width=20,Height=20,CornerRadius=new CornerRadius(6),Background=(Brush)new BrushConverter().ConvertFromString(value.Length==0?fallbackColor:value)!};
            var button=BadgeButton(tile,36,36,()=>{this.color=value;Refresh();});button.Margin=new Thickness(0,0,5,4);AshVisuals.CenterTooltip(button,label);System.Windows.Automation.AutomationProperties.SetName(button,label);colors.Add((button,value));swatches.Children.Add(button);
        }
        Body.Children.Add(Caption("ICON"));
        var grid=new WrapPanel{Margin=new Thickness(0,0,0,1)};Body.Children.Add(grid);
        foreach(var (label,key) in AppearanceCatalog.Icons)
        {
            FrameworkElement art=key=="dot"?new Border{Width=13,Height=13,CornerRadius=new CornerRadius(4),Background=B("#bbbeca")}:glyph(key,B("#d5d6de"),20);
            var button=BadgeButton(art,37,36,()=>{this.icon=key;Refresh();});button.Margin=new Thickness(0,0,5,4);AshVisuals.CenterTooltip(button,label);System.Windows.Automation.AutomationProperties.SetName(button,label);icons.Add((button,key));grid.Children.Add(button);
        }
        var error=Detail("");error.Foreground=B("#ff7779");error.Visibility=Visibility.Collapsed;
        if(validateName!=null)Body.Children.Add(error);
        var cancel=Button("Cancel",()=>DialogResult=false);cancel.IsCancel=true;
        var save=Button("Save",()=>{
            if(string.IsNullOrWhiteSpace(field.Text))return;
            var message=validateName?.Invoke(ResultName);
            if(message!=null){error.Text=message;error.Visibility=Visibility.Visible;field.Focus();return;}
            DialogResult=true;
        });save.IsDefault=true;save.Background=B("#393646");save.IsEnabled=!string.IsNullOrWhiteSpace(field.Text);
        SetFooter(cancel,save);
        field.TextChanged+=(_,_)=>{save.IsEnabled=!string.IsNullOrWhiteSpace(field.Text);error.Visibility=Visibility.Collapsed;};
        Loaded+=(_,_)=>{field.Focus();field.SelectAll();};Refresh();
    }
    Button BadgeButton(object content,double w,double h,Action click)
    {
        var b=Button("",click,w);b.Content=content;b.Height=h;b.Padding=new Thickness(0);return b;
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
