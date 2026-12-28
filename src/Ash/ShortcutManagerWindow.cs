using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Ash;

internal sealed class ShortcutManagerWindow : AshDialog
{
    readonly List<Shortcut> items;
    readonly ShortcutDrag drag = new();
    readonly StackPanel rows = new();
    readonly Func<string, double, FrameworkElement> icon;
    readonly Action changed;
    public string? SelectedUrl { get; private set; }

    public ShortcutManagerWindow(Window owner, string title, List<Shortcut> items,
        Func<string,double,FrameworkElement> icon, Action changed)
        : base(owner,title,"Drag edges to reorder • Drop on a folder to move into it", 560, 590)
    {
        this.items = items; this.icon = icon; this.changed = changed;
        var actions=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(-6,0,0,12)};
        actions.Children.Add(Button("Add website",()=>AddSite(null),112));
        actions.Children.Add(Button("New folder",AddFolder,112));
        Body.Children.Add(actions);Body.Children.Add(Card(rows,7));
        Body.Children.Add(new TextBlock{Text="Drag a website out of its folder onto another row or the bottom drop zone. Folders stay at the collection's top level.",TextWrapping=TextWrapping.Wrap,Foreground=B("#9396a5"),Margin=new Thickness(0,10,0,0),FontSize=11});
        var close=Button("Done",Close);close.IsDefault=true;SetFooter(close);Refresh();
    }

    string? Ask(string title,string field,string initial="")
    {
        var input=new TextPromptWindow(this,title,field,initial);
        return input.ShowDialog()==true&&!string.IsNullOrWhiteSpace(input.Result)?input.Result.Trim():null;
    }
    void AddSite(Shortcut? folder)
    {
        var title=Ask("Add website","Name");if(title==null)return;
        var url=Ask("Add website","Web address","https://");if(url==null)return;
        if(!Address.IsWeb(url)){MessageBox.Show(this,"Enter a complete HTTP or HTTPS address.","Ash");return;}
        (folder?.Children??items).Add(new(){Title=title,Url=new Uri(url).AbsoluteUri});Changed();
    }
    void AddFolder()
    {
        var title=Ask("New folder","Folder name");
        if(title==null)return;items.Add(new(){Title=title,Children=[]});Changed();
    }
    void Changed(){changed();Refresh();}
    void Refresh()
    {
        rows.Children.Clear();
        foreach(var item in items)
        {
            AddRow(item,false);
            if(item.Children!=null)foreach(var child in item.Children)AddRow(child,true);
        }
        var end=new Border{Background=B("#2b2d35"),CornerRadius=new CornerRadius(7),Padding=new Thickness(10,8,10,8),Margin=new Thickness(0,8,0,0),MinHeight=34,Child=new TextBlock{Text="Drop here to move to the end",Foreground=B("#9396a5"),HorizontalAlignment=HorizontalAlignment.Center,FontSize=11}};
        drag.Bind(end,items,null,false,Changed,false);rows.Children.Add(end);
    }
    void AddRow(Shortcut item,bool nested)
    {
        var row=new DockPanel{Margin=new Thickness(nested?24:0,0,0,4),LastChildFill=true};
        var remove=Button("×",()=>{
            if(item.Children?.Count>0&&!ConfirmAshDialog.Ask(this,"Remove folder","Remove the folder and the saved links inside it?","Remove"))return;
            if(ShortcutTree.Remove(items,item))Changed();
        },32);remove.FontSize=17;System.Windows.Automation.AutomationProperties.SetName(remove,"Remove "+item.Title);AshVisuals.CenterTooltip(remove,"Remove "+item.Title);DockPanel.SetDock(remove,Dock.Right);rows.Children.Add(row);row.Children.Add(remove);
        if(item.Children!=null)
        {
            var add=Button("+",()=>AddSite(item),32);add.FontSize=17;System.Windows.Automation.AutomationProperties.SetName(add,"Add website to "+item.Title);AshVisuals.CenterTooltip(add,"Add website to "+item.Title);DockPanel.SetDock(add,Dock.Right);row.Children.Add(add);
        }
        var tile=Button("",()=>{
            if(item.Children!=null)return;
            SelectedUrl=item.Url;DialogResult=true;
        });tile.ClearValue(WidthProperty);tile.Height=42;tile.Margin=new Thickness(0);tile.HorizontalContentAlignment=HorizontalAlignment.Stretch;
        var content=new DockPanel{LastChildFill=true};
        FrameworkElement mark=item.Children==null?icon(item.Url,18):new System.Windows.Shapes.Path{Data=Geometry.Parse("M3 6a2 2 0 0 1 2-2h5l2 3h7a2 2 0 0 1 2 2v9a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2Z"),Stroke=B("#b0a0ff"),StrokeThickness=1.5,Stretch=Stretch.Uniform,Height=19};
        mark.Width=22;mark.Margin=new Thickness(0,0,8,0);mark.VerticalAlignment=VerticalAlignment.Center;DockPanel.SetDock(mark,Dock.Left);content.Children.Add(mark);
        var labels=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
        labels.Children.Add(new TextBlock{Text=item.Title,FontWeight=FontWeights.Medium,Foreground=B("#efeff5"),TextTrimming=TextTrimming.CharacterEllipsis});
        labels.Children.Add(new TextBlock{Text=item.Children==null?new Uri(item.Url).Host:$"{item.Children.Count} saved links",Foreground=B("#9396a5"),FontSize=10,TextTrimming=TextTrimming.CharacterEllipsis});
        content.Children.Add(labels);tile.Content=content;System.Windows.Automation.AutomationProperties.SetName(tile,item.Title);row.Children.Add(tile);
        drag.Bind(tile,items,item,false,Changed);
        AshVisuals.CenterTooltip(tile,item.Children==null?item.Title:"Drop onto folder or drag its edges to reorder");
    }
}
