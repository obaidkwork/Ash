using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using Microsoft.Web.WebView2.Core;

namespace Ash;

internal sealed class SpacePinWindow:AshDialog
{
    readonly PinEntry pin=new("PIN"),again=new("Confirm PIN");
    readonly TextBlock message=new(){TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,10,0,0),MinHeight=24};
    readonly bool create;
    public SpacePin? Result{get;private set;}
    public SpacePinWindow(Window owner,string name,SpacePin? existing,PinAttempts attempts):base(owner,existing==null?"Set Space PIN":"Verify Space PIN",name,408,existing==null?466:382)
    {
        create=existing==null;
        Body.Children.Add(Detail(create?"Choose four digits. This is a local UI lock, not encrypted browsing or a separate account.":"Enter the four-digit PIN to verify this Space."));
        Body.Children.Add(Caption("PIN"));Body.Children.Add(pin);
        if(create){Body.Children.Add(Caption("CONFIRM PIN"));Body.Children.Add(again);}
        message.Foreground=B("#bbbeca");Body.Children.Add(message);
        var cancel=Button("Cancel",()=>DialogResult=false);cancel.IsCancel=true;
        void Submit()
        {
            var entered=pin.Value;
            if(!SpacePin.Valid(entered)){message.Text="Enter exactly four digits.";pin.FocusFirst();return;}
            if(create)
            {
                if(entered!=again.Value){message.Text="The PINs do not match.";again.Clear();again.FocusFirst();return;}
                Result=SpacePin.Create(entered);pin.Clear();again.Clear();DialogResult=true;return;
            }
            var now=DateTimeOffset.UtcNow;
            if(attempts.Try(existing!,entered,now)){pin.Clear();DialogResult=true;return;}
            var left=attempts.Remaining(now);
            message.Text=left>TimeSpan.Zero?$"Too many attempts. Try again in {Math.Ceiling(left.TotalSeconds)} seconds.":"Incorrect PIN.";
            pin.Clear();pin.FocusFirst();
        }
        var submit=Button(create?"Set PIN":"Verify",Submit);submit.IsDefault=true;submit.Background=B("#393646");SetFooter(cancel,submit);
        pin.SubmitRequested+=(_,_)=>{if(create)again.FocusFirst();else Submit();};again.SubmitRequested+=(_,_)=>Submit();
        pin.Completed+=(_,_)=>{if(create)again.FocusFirst();else Submit();};
        Loaded+=(_,_)=>pin.FocusFirst();
    }
}

internal sealed class HistoryWindow:AshDialog
{
    readonly BrowserState state;
    readonly Guid current;readonly bool unlocked;
    readonly ListBox list=new(){BorderThickness=new Thickness(0),Background=Brushes.Transparent,Height=275};
    readonly TextBox search=new(){Height=34,Margin=new Thickness(0,0,0,10),Padding=new Thickness(10,5,10,5)};
    readonly TextBlock empty=new(){TextAlignment=TextAlignment.Left,FontSize=11,Margin=new Thickness(1,0,0,9)};
    readonly Button open;
    public string? SelectedUrl {get;private set;}
    public bool Changed {get;private set;}
    public HistoryWindow(Window owner,BrowserState state,Guid current,bool unlocked):base(owner,"History","Recently visited pages • saved on this device",520,546)
    {
        this.state=state;this.current=current;this.unlocked=unlocked;
        search.Background=B("#17191f");search.Foreground=B("#efeff5");search.BorderBrush=B("#42454e");search.VerticalContentAlignment=VerticalAlignment.Center;System.Windows.Automation.AutomationProperties.SetName(search,"Search history");
        Body.Children.Add(Caption("SEARCH HISTORY"));Body.Children.Add(search);
        empty.Foreground=B("#9396a5");Body.Children.Add(empty);Body.Children.Add(Card(list,4));
        StyleHistoryList();
        list.MouseDoubleClick+=(_,_)=>Open();
        search.TextChanged+=(_,_)=>Refresh();
        var clear=Button("Clear history",()=>{
            var visible=BrowsingHistory.Visible(state,current,unlocked).ToHashSet();
            if(visible.Count==0)return;
            if(!ConfirmAshDialog.Ask(this,"Clear history","Clear all history currently available to you? Records from other locked Spaces will be retained.","Clear history"))return;
            state.History.RemoveAll(v=>visible.Contains(v));Changed=true;Refresh();
        },115);
        var close=Button("Close",()=>DialogResult=false,85);close.IsCancel=true;
        open=Button("Open",Open,90);open.Background=B("#393646");open.IsDefault=true;open.IsEnabled=false;
        list.SelectionChanged+=(_,_)=>open.IsEnabled=list.SelectedItem!=null;
        SetFooter(clear,close,open);Refresh();
    }
    void StyleHistoryList()
    {
        // Build a real ListBox scroll host and item template, avoiding OS blue
        // selection, inset frame, and stock scrollbar. Keep normal list selection.
        var template=new ControlTemplate(typeof(ListBox));
        var scroll=new FrameworkElementFactory(typeof(ScrollViewer));
        scroll.SetValue(FrameworkElement.StyleProperty,AshVisuals.FloatingScrollViewer());
        scroll.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty,ScrollBarVisibility.Disabled);
        scroll.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty,ScrollBarVisibility.Auto);
        scroll.SetValue(ScrollViewer.CanContentScrollProperty,false);
        scroll.AppendChild(new FrameworkElementFactory(typeof(ItemsPresenter)));template.VisualTree=scroll;list.Template=template;
        var rows=new Style(typeof(ListBoxItem));
        rows.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty,AshVisuals.KeyboardCue));
        rows.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty,HorizontalAlignment.Stretch));
        rows.Setters.Add(new Setter(FrameworkElement.MarginProperty,new Thickness(0,0,0,3)));
        var row=new ControlTemplate(typeof(ListBoxItem));
        var border=new FrameworkElementFactory(typeof(Border));border.Name="Row";
        border.SetValue(Border.BackgroundProperty,Brushes.Transparent);border.SetValue(Border.CornerRadiusProperty,new CornerRadius(8));
        var content=new FrameworkElementFactory(typeof(ContentPresenter));content.SetValue(ContentPresenter.HorizontalAlignmentProperty,HorizontalAlignment.Stretch);var rowHost=new FrameworkElementFactory(typeof(Grid));rowHost.AppendChild(AshVisuals.Interaction());rowHost.AppendChild(content);border.AppendChild(rowHost);row.VisualTree=border;
        var hover=new Trigger{Property=UIElement.IsMouseOverProperty,Value=true};hover.Setters.Add(new Setter(Border.BackgroundProperty,new DynamicResourceExtension(AshTheme.Resource("#3b3e46")),"Row"));row.Triggers.Add(hover);
        var selected=new Trigger{Property=ListBoxItem.IsSelectedProperty,Value=true};selected.Setters.Add(new Setter(Border.BackgroundProperty,new DynamicResourceExtension(AshTheme.Resource("#393646")),"Row"));row.Triggers.Add(selected);
        rows.Setters.Add(new Setter(Control.TemplateProperty,row));list.ItemContainerStyle=rows;
    }
    void Open(){if(list.SelectedItem is ListBoxItem item&&item.Tag is Visit visit){SelectedUrl=visit.Url;DialogResult=true;}}
    void Refresh()
    {
        list.Items.Clear();var q=search.Text.Trim();
        var visits=BrowsingHistory.Visible(state,current,unlocked).Where(v=>string.IsNullOrWhiteSpace(q)||v.Title.Contains(q,StringComparison.OrdinalIgnoreCase)||v.Url.Contains(q,StringComparison.OrdinalIgnoreCase)).Take(500).ToList();
        foreach(var v in visits)
        {
            var content=new StackPanel{Margin=new Thickness(8,5,8,5)};
            content.Children.Add(new TextBlock{Text=v.Title,Foreground=B("#efeff5"),FontWeight=FontWeights.Medium,TextTrimming=TextTrimming.CharacterEllipsis,MaxWidth=430});
            content.Children.Add(new TextBlock{Text=new Uri(v.Url).Host+"  •  "+v.Time.ToLocalTime().ToString("MMM d, h:mm tt"),Foreground=B("#9396a5"),FontSize=10,TextTrimming=TextTrimming.CharacterEllipsis});
            list.Items.Add(new ListBoxItem{Content=content,Tag=v,HorizontalContentAlignment=HorizontalAlignment.Stretch,Padding=new Thickness(0)});
        }
        empty.Text=visits.Count==0?"No matching pages.":$"{visits.Count} recent pages";empty.Visibility=Visibility.Visible;
    }
}

internal sealed class PasswordWindow:AshDialog
{
    public bool SavingEnabled{get;private set;}
    public PasswordWindow(Window owner,CoreWebView2Profile profile,bool enabled):base(owner,"Password saver","Powered by the Chromium profile",440,385)
    {
        SavingEnabled=enabled;
        Body.Children.Add(new TextBlock{Text="Ash uses WebView2's built-in password saving and autofill. After a supported website sign-in, Chromium offers to save or update the password. Choose Save or Never on that prompt. Private windows never offer to save passwords. Ash does not read or keep plaintext passwords.",Foreground=B("#bbbeca"),TextWrapping=TextWrapping.Wrap,LineHeight=18,Margin=new Thickness(0,0,0,14)});
        var toggle=new CheckBox{Content="Offer to save passwords",IsChecked=enabled,Foreground=B("#efeff5"),Template=ToggleTemplate(),FocusVisualStyle=AshVisuals.KeyboardCue,Cursor=Cursors.Hand};
        toggle.Checked+=(_,_)=>SavingEnabled=true;toggle.Unchecked+=(_,_)=>SavingEnabled=false;Body.Children.Add(Card(toggle,12));
        var status=new TextBlock{Foreground=B("#9396a5"),TextWrapping=TextWrapping.Wrap,MinHeight=28,Margin=new Thickness(0,10,0,0)};Body.Children.Add(status);
        var clear=Button("Clear saved passwords",()=>{},166);
        var save=Button("Save",()=>DialogResult=true,100);save.IsDefault=true;save.Background=B("#393646");
        clear.Click+=async(_,_)=>{
            if(!ConfirmAshDialog.Ask(this,"Clear saved passwords","Remove all saved passwords from Ash's normal profile? This cannot be undone.","Clear passwords"))return;
            clear.IsEnabled=false;save.IsEnabled=false;
            try{await profile.ClearBrowsingDataAsync(CoreWebView2BrowsingDataKinds.PasswordAutosave);status.Text="Saved passwords cleared.";}catch(Exception ex){status.Text="Could not clear passwords: "+ex.Message;}
            finally{clear.IsEnabled=true;save.IsEnabled=true;}
        };SetFooter(clear,save);
    }
    internal static ControlTemplate ToggleTemplate()
    {
        var template=new ControlTemplate(typeof(CheckBox));
        var switchHost=new FrameworkElementFactory(typeof(Grid));switchHost.AppendChild(AshVisuals.Interaction());
        var row=new FrameworkElementFactory(typeof(DockPanel));row.SetValue(Panel.BackgroundProperty,Brushes.Transparent);
        var track=new FrameworkElementFactory(typeof(Border));track.Name="Track";track.SetValue(DockPanel.DockProperty,Dock.Right);track.SetValue(FrameworkElement.WidthProperty,36d);track.SetValue(FrameworkElement.HeightProperty,20d);track.SetValue(Border.CornerRadiusProperty,new CornerRadius(10));track.SetResourceReference(Border.BackgroundProperty,AshTheme.Resource("#3b3e46"));track.SetResourceReference(Border.BorderBrushProperty,AshTheme.Resource("#42454e"));track.SetValue(Border.BorderThicknessProperty,new Thickness(1));
        var thumb=new FrameworkElementFactory(typeof(Border));thumb.Name="Thumb";thumb.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Left);thumb.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);thumb.SetValue(FrameworkElement.WidthProperty,12d);thumb.SetValue(FrameworkElement.HeightProperty,12d);thumb.SetValue(FrameworkElement.MarginProperty,new Thickness(3,0,3,0));thumb.SetResourceReference(Border.BackgroundProperty,AshTheme.Resource("#bbbeca"));thumb.SetValue(Border.CornerRadiusProperty,new CornerRadius(6));track.AppendChild(thumb);row.AppendChild(track);
        var label=new FrameworkElementFactory(typeof(ContentPresenter));label.SetValue(ContentPresenter.RecognizesAccessKeyProperty,true);label.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);row.AppendChild(label);switchHost.AppendChild(row);template.VisualTree=switchHost;
        var active=new Trigger{Property=ToggleButton.IsCheckedProperty,Value=true};active.Setters.Add(new Setter(Border.BackgroundProperty,new DynamicResourceExtension(AshTheme.Resource("#393646")),"Track"));active.Setters.Add(new Setter(Border.BorderBrushProperty,new DynamicResourceExtension(AshTheme.Resource("#b0a0ff")),"Track"));active.Setters.Add(new Setter(Border.BackgroundProperty,new DynamicResourceExtension(AshTheme.Resource("#b0a0ff")),"Thumb"));active.Setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Right,"Thumb"));template.Triggers.Add(active);
        return template;
    }

}

internal sealed class ConfirmAshDialog:AshDialog
{
    ConfirmAshDialog(Window owner,string heading,string detail,string action):base(owner,heading,"Confirm this action",430,288)
    {
        Body.Children.Add(Card(Detail(detail),14));
        var cancel=Button("Cancel",()=>DialogResult=false);cancel.IsCancel=true;cancel.IsDefault=true;
        var yes=Button(action,()=>DialogResult=true,140);yes.Background=new SolidColorBrush(Color.FromRgb(140,54,65));yes.Foreground=Brushes.White;SetFooter(cancel,yes);
    }
    public static bool Ask(Window owner,string heading,string detail,string action)=>new ConfirmAshDialog(owner,heading,detail,action).ShowDialog()==true;
}


internal sealed class PerformanceWindow:AshDialog
{
    public bool SleepInactiveTabs{get;private set;}
    public PerformanceWindow(Window owner,bool enabled):base(owner,"Performance","Manage inactive tabs",440,360)
    {
        SleepInactiveTabs=enabled;
        Body.Children.Add(Detail("Ash automatically reduces memory targets for quiet background tabs without closing or reloading them."));
        Body.Children.Add(Caption("TAB SLEEP"));
        var toggle=new CheckBox{Content="Sleep inactive tabs",IsChecked=enabled,Foreground=B("#efeff5"),Template=PasswordWindow.ToggleTemplate(),FocusVisualStyle=AshVisuals.KeyboardCue,Cursor=Cursors.Hand};
        toggle.Checked+=(_,_)=>SleepInactiveTabs=true;toggle.Unchecked+=(_,_)=>SleepInactiveTabs=false;
        Body.Children.Add(Card(toggle,12));
        Body.Children.Add(Detail("Optional: after five idle minutes, eligible background pages may pause their scripts. Selecting the tab resumes it without a reload. Pinned tabs, navigation, audio and active downloads are protected. Off by default."));
        var cancel=Button("Cancel",()=>DialogResult=false);cancel.IsCancel=true;
        var save=Button("Apply",()=>DialogResult=true);save.IsDefault=true;save.Background=B("#393646");SetFooter(cancel,save);
    }
}
