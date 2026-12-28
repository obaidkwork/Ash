using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace Ash;

internal sealed class DownloadsWindow:AshDialog
{
    readonly DownloadTracker tracker;
    readonly Guid space;
    readonly TextBox search=new(){Height=34,Margin=new Thickness(0,0,0,10),Padding=new Thickness(10,5,10,5),VerticalContentAlignment=VerticalAlignment.Center};
    readonly TextBlock empty=new(){FontSize=11,Margin=new Thickness(1,0,0,9)};
    readonly StackPanel list=new();
    readonly DispatcherTimer refresh=new(){Interval=TimeSpan.FromMilliseconds(350)};
    readonly List<(DownloadRecord Record,TextBlock Status,Button Cancel)> rows=[];
    public DownloadsWindow(Window owner,DownloadTracker tracker,Guid space,bool privateMode):base(owner,"Downloads",privateMode?"Downloads in this private window":"Full download history • saved on this device",540,560)
    {
        this.tracker=tracker;this.space=space;
        search.Background=B("#17191f");search.Foreground=B("#efeff5");search.BorderBrush=B("#42454e");
        System.Windows.Automation.AutomationProperties.SetName(search,"Search downloads");
        Body.Children.Add(Caption("SEARCH DOWNLOADS"));Body.Children.Add(search);empty.Foreground=B("#9396a5");Body.Children.Add(empty);
        Body.Children.Add(list);
        search.TextChanged+=(_,_)=>Build();
        var close=Button("Done",Close,85);close.IsDefault=true;SetFooter(close);
        refresh.Tick+=(_,_)=>{foreach(var row in rows){row.Status.Text=Summary(row.Record);row.Cancel.Visibility=tracker.CanCancel(row.Record)?Visibility.Visible:Visibility.Collapsed;}};
        Loaded+=(_,_)=>{tracker.Changed+=Changed;refresh.Start();};
        Closed+=(_,_)=>{refresh.Stop();tracker.Changed-=Changed;};
        Build();
    }
    void Changed()=>Dispatcher.BeginInvoke(new Action(()=>{if(IsLoaded)Build();}));
    string Summary(DownloadRecord d)=>tracker.Status(d)+"  •  "+d.Started.ToLocalTime().ToString("MMM d, h:mm tt");
    void Build()
    {
        var q=search.Text.Trim();rows.Clear();list.Children.Clear();
        var visible=tracker.Visible(space,true).Where(d=>q.Length==0||d.FileName.Contains(q,StringComparison.OrdinalIgnoreCase)).ToList();
        empty.Text=visible.Count==0?"No matching downloads.":$"{visible.Count} download"+(visible.Count==1?"":"s");
        foreach(var d in visible)
        {
            var row=new DockPanel{LastChildFill=true};
            var cancel=Button("Cancel",()=>tracker.Cancel(d),72);cancel.Height=30;cancel.VerticalAlignment=VerticalAlignment.Center;cancel.Visibility=tracker.CanCancel(d)?Visibility.Visible:Visibility.Collapsed;
            DockPanel.SetDock(cancel,Dock.Right);row.Children.Add(cancel);
            var labels=new StackPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,1,4,1)};
            labels.Children.Add(new TextBlock{Text=d.FileName,Foreground=B("#efeff5"),FontWeight=FontWeights.Medium,TextTrimming=TextTrimming.CharacterEllipsis,ToolTip=d.FilePath});
            var status=new TextBlock{Text=Summary(d),Foreground=B("#9396a5"),FontSize=10,Margin=new Thickness(0,5,0,0),TextTrimming=TextTrimming.CharacterEllipsis};labels.Children.Add(status);
            row.Children.Add(labels);var card=Card(row,10);card.Margin=new Thickness(0,0,0,7);list.Children.Add(card);
            rows.Add((d,status,cancel));
        }
    }
}
